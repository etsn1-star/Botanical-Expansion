
namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public class EventManager
{
    private readonly PlantManager plantManager;
    private readonly ShopManager shopManager;

    public EventManager(PlantManager plantManager)
    {
        this.plantManager = plantManager;
        this.shopManager = shopManager;
    }

    public void RegisterEvents(
        IModHelper helper,
        IMonitor monitor,
        string modId)
    {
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
            GameLocation.RegisterTileAction(currentShop.TileActionId, (location, args, player, tile) =>
            {
                if (!currentShop.IsOpenAt(Game1.timeOfDay))
                {
                    Game1.drawObjectDialogue(currentShop.ClosedMessage);
                    return true;
                }

                Utility.TryOpenShopMenu(currentShop.Id, location);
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
                    continue;

                string? seedId = dirt.crop.netSeedIndex.Value;

                if (this.plantManager.TryGetPlant(
                    seedId, out BotanicalPlant? plant)
                    && plant?.Ability != null)
                {
                    plant.Ability.OnDayStarted(
                        location,
                        pair.Key,
                        dirt,
                        dirt.crop
                    );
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

        if (!e.IsMultipleOf(30) || Game1.currentLocation == null)
            return;

        GameLocation location = Game1.currentLocation;

        foreach (KeyValuePair<Vector2, TerrainFeature> pair
            in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt
                || dirt.crop == null
                || dirt.crop.dead.Value)
                continue;

            string? seedId = dirt.crop.netSeedIndex.Value;

            if (this.plantManager.TryGetPlant(
                seedId, out BotanicalPlant? plant)
                && plant?.Ability != null)
            {
                plant.Ability.OnUpdateTicked(
                    location,
                    pair.Key,
                    dirt,
                    dirt.crop
                );
            }
        }
    }
}
