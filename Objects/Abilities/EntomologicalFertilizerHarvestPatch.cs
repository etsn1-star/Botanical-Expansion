namespace BotanicalExpansion.Objects.Abilities;

using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.TerrainFeatures;

/// <summary>Observa uma colheita concluída e aplica os efeitos do adubo persistido no solo.</summary>
internal static class EntomologicalFertilizerHarvestPatch
{
    private static bool hooksRegistered;

    public static void Apply(IMonitor monitor, string modId)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        if (hooksRegistered)
            return;

        var harvestMethod = AccessTools.Method(typeof(Crop), nameof(Crop.harvest), new[]
        {
            typeof(int),
            typeof(int),
            typeof(HoeDirt),
            typeof(JunimoHarvester),
            typeof(bool)
        });
        if (harvestMethod == null)
        {
            monitor.Log(
                "Não foi possível localizar Crop.harvest; o bônus do Adubo Entomológico ficará desativado.",
                LogLevel.Error);
            return;
        }

        var harmony = new Harmony($"{modId}.EntomologicalFertilizer");
        harmony.Patch(
            original: harvestMethod,
            postfix: new HarmonyMethod(
                typeof(EntomologicalFertilizerHarvestPatch),
                nameof(Crop_Harvest_Postfix)));

        hooksRegistered = true;
        monitor.Log("Efeitos do Adubo Entomológico registrados.", LogLevel.Debug);
    }

    private static void Crop_Harvest_Postfix(
        Crop __instance,
        int xTile,
        int yTile,
        HoeDirt soil,
        JunimoHarvester? junimoHarvester,
        bool isForcedScytheHarvest,
        bool __result)
    {
        if (soil == null
            || !soil.modData.ContainsKey(EntomologicalFertilizerAbility.AppliedModDataKey)
            || __instance.dead.Value)
        {
            return;
        }

        bool regrows = __instance.RegrowsAfterHarvest();

        // O vanilla mantém a cultura viva e retorna false em certos fluxos de rebrota.
        bool harvestSucceeded = __result
            || (regrows
                && __instance.fullyGrown.Value
                && __instance.dayOfCurrentPhase.Value > 0);

        if (!harvestSucceeded)
            return;

        if (regrows && __instance.dayOfCurrentPhase.Value > 0)
        {
            __instance.dayOfCurrentPhase.Value = Math.Max(
                0,
                __instance.dayOfCurrentPhase.Value - 1);
        }

        string? harvestId = __instance.indexOfHarvest.Value;
        if (string.IsNullOrWhiteSpace(harvestId))
            return;

        // Distribuição: 45% +1, 25% +2, 10% +3 e 20% sem bônus.
        double roll = Game1.random.NextDouble();
        int bonusAmount = roll switch
        {
            < 0.10 => 3,
            < 0.35 => 2,
            < 0.80 => 1,
            _ => 0
        };

        Vector2 debrisPosition = new(
            xTile * Game1.tileSize + Game1.tileSize / 2f,
            yTile * Game1.tileSize + Game1.tileSize / 2f);

        for (int i = 0; i < bonusAmount; i++)
        {
            Item extra = ItemRegistry.Create(harvestId, 1);

            if (junimoHarvester != null)
            {
                junimoHarvester.tryToAddItemToHut(extra);
            }
            else if (isForcedScytheHarvest || !Game1.player.addItemToInventoryBool(extra))
            {
                Game1.createItemDebris(extra, debrisPosition, -1);
            }
        }
    }
}
