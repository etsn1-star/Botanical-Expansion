namespace BotanicalExpansion.Abilities;

using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

public sealed class InsectivoraAbility : PlantAbility
{
    private readonly string seedId;
    private readonly string essenceItemId;
    private readonly InsectivoraFeedingService feedingService;
    private readonly InsectivoraHarvestGuard harvestGuard;
    private readonly InsectivoraVisualController visualController;

    public InsectivoraAbility(string seedId, string essenceItemId)
    {
        this.seedId = seedId ?? throw new ArgumentNullException(nameof(seedId));
        this.essenceItemId = string.IsNullOrWhiteSpace(essenceItemId)
            ? throw new ArgumentNullException(nameof(essenceItemId))
            : essenceItemId;

        this.feedingService = new InsectivoraFeedingService(this.essenceItemId);
        this.harvestGuard = new InsectivoraHarvestGuard(this.seedId);
        this.visualController = new InsectivoraVisualController(this.seedId);
    }

    public override void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
        this.visualController.RegisterEvents(helper);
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
        var harmony = new Harmony(modId);
        this.harvestGuard.Apply(harmony);
        this.visualController.ApplyPatches(harmony, modId);
    }
}
