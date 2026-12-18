namespace BotanicalExpansion.Abilities;

using HarmonyLib;
using StardewModdingAPI;
using Microsoft.Xna.Framework;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public sealed class InsectivoraAbility : PlantAbility
{
    private readonly InsectivoraHarvestGuard harvestGuard;
    private readonly InsectivoraVisualController visualController;

    public InsectivoraAbility(string seedId, string essenceItemId)
    {
        ArgumentNullException.ThrowIfNull(seedId);
        if (string.IsNullOrWhiteSpace(essenceItemId))
            throw new ArgumentException("Essence item ID is required.", nameof(essenceItemId));

        var feedingService = new InsectivoraFeedingService(essenceItemId);
        this.harvestGuard = new InsectivoraHarvestGuard(seedId, feedingService);
        this.visualController = new InsectivoraVisualController(seedId);
    }

    public override void OnDayStarted()
    {
        this.visualController.OnDayStarted();
    }

    public override void OnWarped(object? sender, WarpedEventArgs e)
    {
        this.visualController.OnWarped();
    }

    public override void OnGameUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this.visualController.OnUpdateTicked(sender, e);
    }

    public override void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.visualController.OnReturnedToTitle();
    }

    public override void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        this.visualController.OnRenderedWorld(sender, e);
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        if (crop.dead.Value)
            return;

        int adultPhase = Math.Max(0, crop.phaseDays.Count - 1);
        bool isAdult = crop.currentPhase.Value >= adultPhase;
        InsectivoraState state = InsectivoraState.Load(crop, isAdult);

        state.AdvanceDay(isAdult);
        state.Save(crop);

        if (isAdult)
        {
            InsectivoraFeedingService.KeepPlantIntact(crop, dirt);
        }
    }

    public override void OnUpdateTicked(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        if (crop.dead.Value)
            return;

        int adultPhase = Math.Max(0, crop.phaseDays.Count - 1);
        bool isAdult = crop.currentPhase.Value >= adultPhase;
        InsectivoraState state = InsectivoraState.Load(crop, isAdult);

        if (isAdult && state.Stage == InsectivoraStage.Growing)
        {
            state.Stage = InsectivoraStage.AwaitingFeeding;
            state.Save(crop);
            InsectivoraFeedingService.KeepPlantIntact(crop, dirt);
        }
    }

    public override void ApplyPatches(IModHelper helper, IMonitor monitor, string modId)
    {
        var harmony = new Harmony($"{modId}.Insectivora");
        this.harvestGuard.Apply(harmony, monitor);
        this.visualController.ApplyPatches(harmony, modId, monitor);
    }
}
