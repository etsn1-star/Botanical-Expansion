namespace BotanicalExpansion.Systems;

using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.Objects;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public class EventManager
{
    private readonly PlantManager plantManager;
    private readonly ObjectManager objectManager;
    private readonly FurnitureInteractionManager furnitureInteractionManager;
    private readonly EntomologicalFertilizerQuestManager fertilizerQuestManager;
    private IModHelper? helper;

    public EventManager(
        PlantManager plantManager,
        ObjectManager objectManager,
        FurnitureInteractionManager furnitureInteractionManager,
        EntomologicalFertilizerQuestManager fertilizerQuestManager)
    {
        this.plantManager = plantManager
            ?? throw new ArgumentNullException(nameof(plantManager));
        this.objectManager = objectManager
            ?? throw new ArgumentNullException(nameof(objectManager));
        this.furnitureInteractionManager = furnitureInteractionManager
            ?? throw new ArgumentNullException(nameof(furnitureInteractionManager));
        this.fertilizerQuestManager = fertilizerQuestManager
            ?? throw new ArgumentNullException(nameof(fertilizerQuestManager));
    }

    public void RegisterEvents(IModHelper helper)
    {
        ArgumentNullException.ThrowIfNull(helper);
        this.helper = helper;

        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Player.Warped += this.OnWarped;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;

        this.furnitureInteractionManager.RegisterEvents(helper);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.IsSuppressed(e.Button))
            return;

        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            if (plant.Ability?.OnButtonPressed(sender, e) == true)
            {
                this.helper?.Input.Suppress(e.Button);
                return;
            }
        }

        foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
        {
            // A habilidade informa se consumiu a interação. A supressão do evento
            // permanece sob responsabilidade do gerenciador central do SMAPI.
            if (botanicalObject.Ability?.OnButtonPressed(sender, e) == true)
            {
                this.helper?.Input.Suppress(e.Button);
                return;
            }
        }
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnDayEnding(sender, e);
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnWarped(sender, e);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnReturnedToTitle(sender, e);
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnRenderedWorld(sender, e);
    }

    private void OnDayStarted(
        object? sender,
        DayStartedEventArgs e)
    {
        // Hooks globais (visuais/estado local) são executados em todos os clientes.
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnDayStarted();

        // Missões são pessoais, então cada jogador verifica a própria amizade e diário.
        this.fertilizerQuestManager.OnDayStarted();

        if (!Context.IsMainPlayer)
            return;

        Utility.ForEachLocation(location =>
        {
            // Algumas habilidades (ex.: Propagation) podem inserir novos HoeDirt.
            // A enumeração usa snapshot para evitar InvalidOperationException.
            foreach (KeyValuePair<Vector2, TerrainFeature> pair
                in location.terrainFeatures.Pairs.ToList())
            {
                if (pair.Value is not HoeDirt dirt
                    || dirt.crop == null
                    || dirt.crop.dead.Value)
                {
                    continue;
                }

                string? seedId = dirt.crop.netSeedIndex.Value;

                if (this.plantManager.TryGetPlant(
                    seedId, out BotanicalPlant? plant)
                    && plant?.Ability != null)
                {
                    plant.Ability.OnDayStarted(
                        location,
                        pair.Key,
                        dirt,
                        dirt.crop);
                }
            }

            return true;
        });
    }

    private void OnUpdateTicked(
        object? sender,
        UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        // Atualizações visuais e simulações em tempo real rodam a cada frame.
        foreach (BotanicalPlant plant in this.plantManager.Plants)
            plant.Ability?.OnGameUpdateTicked(sender, e);

        if (!e.IsMultipleOf(30))
            return;

        this.fertilizerQuestManager.OnUpdateTicked();

        if (!Context.IsMainPlayer)
            return;

        Utility.ForEachLocation(location =>
        {
            foreach (KeyValuePair<Vector2, TerrainFeature> pair
                in location.terrainFeatures.Pairs)
            {
                if (pair.Value is not HoeDirt dirt
                    || dirt.crop == null
                    || dirt.crop.dead.Value)
                {
                    continue;
                }

                string? seedId = dirt.crop.netSeedIndex.Value;

                if (this.plantManager.TryGetPlant(
                    seedId, out BotanicalPlant? plant)
                    && plant?.Ability != null)
                {
                    plant.Ability.OnUpdateTicked(
                        location,
                        pair.Key,
                        dirt,
                        dirt.crop);
                }
            }

            return true;
        });
    }
}
