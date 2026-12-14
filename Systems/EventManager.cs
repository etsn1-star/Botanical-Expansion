
namespace BotanicalExpansion.Systems;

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
    private IMonitor? monitor;

    public EventManager(PlantManager plantManager, ShopManager shopManager)
    {
        this.plantManager = plantManager
            ?? throw new ArgumentNullException(nameof(plantManager));

        this.shopManager = shopManager
            ?? throw new ArgumentNullException(nameof(shopManager));
    }

    public void RegisterEvents(
        IModHelper helper,
        IMonitor monitor,
        string modId)
    {
        this.monitor = monitor;

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;

        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            plant.Ability?.ApplyPatches(helper, monitor, modId);
            plant.Ability?.RegisterEvents(helper, monitor);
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
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        if (!e.IsMultipleOf(30))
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
