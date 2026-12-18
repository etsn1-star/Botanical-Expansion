namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Furniture;
using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.Objects;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Shops;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public class EventManager
{
    private readonly PlantManager plantManager;
    private readonly ShopManager shopManager;
    private readonly ObjectManager objectManager;
    private readonly FurnitureManager furnitureManager;
    private readonly EntomologicalFertilizerQuestManager fertilizerQuestManager;
    private IMonitor? monitor;
    private IModHelper? helper;

    public EventManager(
        PlantManager plantManager,
        ShopManager shopManager,
        ObjectManager objectManager,
        FurnitureManager furnitureManager,
        EntomologicalFertilizerQuestManager fertilizerQuestManager)
    {
        this.plantManager = plantManager
            ?? throw new ArgumentNullException(nameof(plantManager));
        this.shopManager = shopManager
            ?? throw new ArgumentNullException(nameof(shopManager));
        this.objectManager = objectManager
            ?? throw new ArgumentNullException(nameof(objectManager));
        this.furnitureManager = furnitureManager
            ?? throw new ArgumentNullException(nameof(furnitureManager));
        this.fertilizerQuestManager = fertilizerQuestManager
            ?? throw new ArgumentNullException(nameof(fertilizerQuestManager));
    }

    public void RegisterEvents(
        IModHelper helper,
        IMonitor monitor,
        string modId)
    {
        this.monitor = monitor;
        this.helper = helper;

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;

        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            plant.Ability?.ApplyPatches(helper, monitor, modId);
            plant.Ability?.RegisterEvents(helper, monitor);
        }

        foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
        {
            botanicalObject.Ability?.ApplyPatches(monitor, modId);
        }

        foreach (BotanicalFurniture botanicalFurniture in this.furnitureManager.Furniture)
        {
            botanicalFurniture.Ability?.RegisterEvents(helper, monitor, modId);
        }
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.IsSuppressed(e.Button))
            return;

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

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        foreach (BotanicalShop shop in this.shopManager.Shops)
        {
            BotanicalShop currentShop = shop;

            GameLocation.RegisterTileAction(
                currentShop.TileActionId,
                (location, args, player, tile) =>
                {
                    if (!currentShop.IsOpenAt(Game1.timeOfDay))
                    {
                        Game1.drawObjectDialogue(currentShop.ClosedMessage);
                        return true;
                    }

                    if (!Utility.TryOpenShopMenu(currentShop.Id, location))
                    {
                        this.monitor?.Log(
                            $"[Loja] O jogo não abriu a loja '{currentShop.Id}' " +
                            "(TryOpenShopMenu retornou false). " +
                            "Verifique Data/Shops: dono (Owners), condições e itens.",
                            LogLevel.Warn);
                    }

                    return true;
                });
        }
    }

    private void OnDayStarted(
        object? sender,
        DayStartedEventArgs e)
    {
        // Missões são pessoais, então cada jogador verifica a própria amizade e diário.
        this.fertilizerQuestManager.OnDayStarted();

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
        if (!Context.IsWorldReady || !e.IsMultipleOf(30))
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
