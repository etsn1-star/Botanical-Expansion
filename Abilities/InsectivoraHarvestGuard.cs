namespace BotanicalExpansion.Abilities;

using HarmonyLib;
using StardewModdingAPI;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;
using StardewValley.TerrainFeatures;

public sealed class InsectivoraHarvestGuard
{
    private static InsectivoraHarvestGuard? activeInstance;

    private readonly string seedId;
    private readonly InsectivoraFeedingService feedingService;

    public InsectivoraHarvestGuard(
        string seedId,
        InsectivoraFeedingService feedingService)
    {
        this.seedId = string.IsNullOrWhiteSpace(seedId)
            ? throw new ArgumentException("Seed ID is required.", nameof(seedId))
            : seedId;
        this.feedingService = feedingService
            ?? throw new ArgumentNullException(nameof(feedingService));
        activeInstance = this;
    }

    public void Apply(Harmony harmony, IMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        ArgumentNullException.ThrowIfNull(monitor);

        var harvestMethod = AccessTools.Method(typeof(Crop), nameof(Crop.harvest), new[]
        {
            typeof(int),
            typeof(int),
            typeof(HoeDirt),
            typeof(JunimoHarvester),
            typeof(bool)
        });
        var performUseAction = AccessTools.Method(
            typeof(HoeDirt),
            nameof(HoeDirt.performUseAction),
            new[] { typeof(Vector2) });

        if (harvestMethod == null || performUseAction == null)
        {
            monitor.Log(
                "Não foi possível localizar os métodos de colheita/interação da Insectivora; seus bloqueios foram desativados.",
                LogLevel.Error);
            return;
        }

        harmony.Patch(
            original: harvestMethod,
            prefix: new HarmonyMethod(typeof(InsectivoraHarvestGuard), nameof(Crop_Harvest_Prefix)));
        harmony.Patch(
            original: performUseAction,
            prefix: new HarmonyMethod(typeof(InsectivoraHarvestGuard), nameof(HoeDirt_PerformUseAction_Prefix)));
    }

    public static bool IsTargetCrop(Crop? crop)
    {
        return crop != null
            && activeInstance != null
            && crop.netSeedIndex.Value == activeInstance.seedId;
    }

    private static bool Crop_Harvest_Prefix(Crop __instance, ref bool __result)
    {
        if (!IsTargetCrop(__instance))
            return true;

        // Bloqueia colheita padrão da Crop para não remover ou entregar item comum.
        __result = false;
        return false;
    }

    private static bool HoeDirt_PerformUseAction_Prefix(HoeDirt __instance, ref bool __result)
    {
        Crop? crop = __instance.crop;
        if (!IsTargetCrop(crop) || crop == null)
            return true;

        bool isAdult = crop.currentPhase.Value >= Math.Max(0, crop.phaseDays.Count - 1);
        InsectivoraState state = InsectivoraState.Load(crop, isAdult);

        if (!isAdult || state.Stage == InsectivoraStage.Growing)
        {
            Game1.addHUDMessage(new HUDMessage("A Insectívora ainda está crescendo.", HUDMessage.error_type));
            __result = false;
            return false;
        }

        GameLocation location = __instance.Location ?? Game1.currentLocation;
        Farmer player = Game1.player;
        InsectivoraFeedingService? feedingService = activeInstance?.feedingService;
        if (feedingService == null)
        {
            __result = false;
            return false;
        }

        if (state.Stage == InsectivoraStage.AwaitingFeeding)
        {
            feedingService.TryFeed(player, crop, __instance, state);
            __result = true;
            return false;
        }

        if (state.Stage == InsectivoraStage.Digesting)
        {
            Game1.addHUDMessage(new HUDMessage(
                $"A Insectívora está digerindo ({state.DigestDaysRemaining} dia(s) restante(s)).",
                HUDMessage.error_type));
            __result = false;
            return false;
        }

        if (state.Stage == InsectivoraStage.ReadyForEssence)
        {
            feedingService.TryCollectEssence(player, location, crop, __instance, state);
            __result = true;
            return false;
        }

        __result = false;
        return false;
    }
}
