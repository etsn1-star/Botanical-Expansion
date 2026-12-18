namespace BotanicalExpansion.Objects.Abilities;

using BotanicalExpansion.Objects.Definitions;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Characters;
using StardewValley.TerrainFeatures;
using StardewValley.Objects;

/// <summary>
/// Aplica o adubo à terra e executa seus efeitos após uma colheita bem-sucedida.
/// O EventManager encaminha ButtonPressed; o patch Harmony observa Crop.harvest.
/// </summary>
public sealed class EntomologicalFertilizerAbility : ObjectAbility
{
    public const string AppliedModDataKey =
        "Expedito.BotanicalExpansion_EntomologicalFertilizerApplied";

    private static bool hooksRegistered;

    public override void ApplyPatches(IMonitor monitor, string modId)
    {
        if (hooksRegistered)
            return;

        var harvestMethod = AccessTools.Method(typeof(Crop), nameof(Crop.harvest));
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
                typeof(EntomologicalFertilizerAbility),
                nameof(Crop_Harvest_Postfix))
        );

        hooksRegistered = true;
        monitor.Log("Efeitos do Adubo Entomológico registrados.", LogLevel.Debug);
    }

    public override bool OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree
            || Game1.activeClickableMenu != null
            || !e.Button.IsUseToolButton())
        {
            return false;
        }

        Farmer player = Game1.player;
        StardewValley.Object? held = player.ActiveObject;
        if (held == null || held.QualifiedItemId != $"(O){EntomologicalFertilizer.ObjectId}")
            return false;

        // GrabTile respeita o alvo de interação do controle, inclusive quando o cursor
        // lógico está limitado à distância de alcance do jogador.
        Vector2 tile = e.Cursor.GrabTile;

        GameLocation location = Game1.currentLocation;
        if (!TryGetHoeDirt(location, tile, out HoeDirt? dirt) || dirt == null)
            return false;
        // O item é tratado por esta habilidade, não pelo fluxo vanilla de fertilizantes.
        if (dirt.modData.ContainsKey(AppliedModDataKey))
        {
            Game1.addHUDMessage(new HUDMessage(
                "Este solo já possui Adubo Entomológico aplicado.",
                HUDMessage.error_type));
            return true;
        }

        // A propriedade fica na terra, não apenas na Crop, para também valer quando
        // o adubo é aplicado antes do plantio e para persistir entre colheitas de rebrota.
        dirt.modData[AppliedModDataKey] = "true";
        player.reduceActiveItemByOne();

        location.playSound("dirtyHit");
        Game1.addHUDMessage(new HUDMessage(
            "Adubo Entomológico aplicado! A próxima colheita pode render itens extras.",
            HUDMessage.newQuest_type));
        return true;
    }

    private static bool TryGetHoeDirt(GameLocation location, Vector2 tile, out HoeDirt? dirt)
    {
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature)
            && feature is HoeDirt groundDirt)
        {
            dirt = groundDirt;
            return true;
        }

        // Vasos de jardim guardam sua própria instância de HoeDirt dentro do objeto.
        if (location.objects.TryGetValue(tile, out StardewValley.Object? placedObject)
            && placedObject is IndoorPot pot)
        {
            dirt = pot.hoeDirt.Value;
            return dirt != null;
        }

        dirt = null;
        return false;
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
        if (soil == null)
            return;

        bool fertilized = soil.modData.ContainsKey(AppliedModDataKey);

        if (!fertilized || __instance.dead.Value)
            return;

        bool regrows = __instance.RegrowsAfterHarvest();

        // Crop.harvest retorna true quando uma colheita não-recorrente foi concluída.
        // Nas culturas de rebrota, retorna false para manter a planta; nesse caso,
        // o contador é atualizado pelo próprio jogo para RegrowDays após a colheita.
        bool harvestSucceeded = __result
            || (regrows
                && __instance.fullyGrown.Value
                && __instance.dayOfCurrentPhase.Value > 0);

        if (!harvestSucceeded)
            return;

        // O efeito de rebrota independe da existência de um item de colheita associado.
        // Reduzimos o contador apenas depois de o jogo confirmar a colheita recorrente.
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
