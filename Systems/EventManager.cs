namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public class EventManager
{
    private readonly PlantManager plantManager;
    private bool rolledCurrentEat = false;

    public EventManager(PlantManager plantManager)
    {
        this.plantManager = plantManager;
    }

    public void RegisterEvents(IModHelper helper, IMonitor monitor, string modId)
    {
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;

        // Habilidades que precisam de eventos próprios registram-se aqui
        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            plant.Ability?.ApplyPatches(helper, monitor, modId);
            plant.Ability?.RegisterEvents(helper, monitor);
        }
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        Utility.ForEachLocation(location =>
        {
            foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
            {
                if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                    continue;

                string seedId = dirt.crop.netSeedIndex.Value;

                if (this.plantManager.TryGetPlant(seedId, out BotanicalPlant? plant)
                    && plant?.Ability != null)
                {
                    plant.Ability.OnDayStarted(location, pair.Key, dirt, dirt.crop);
                }
            }

            return true;
        });
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        var shippingBin = Game1.getFarm().getShippingBin(Game1.player);
        List<Item> individualFruits = new();

        for (int i = shippingBin.Count - 1; i >= 0; i--)
        {
            if (shippingBin[i] is StardewValley.Object obj && obj.ItemId == "HeterofloraFruit")
            {
                int stackCount = obj.Stack;
                shippingBin.RemoveAt(i);

                for (int c = 0; c < stackCount; c++)
                {
                    var single = (StardewValley.Object)obj.getOne();
                    single.Price = Game1.random.Next(50, 501);
                    individualFruits.Add(single);
                }
            }
        }

        foreach (Item fruit in individualFruits)
        {
            shippingBin.Add(fruit);
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        // Detecta o início da mordida em uma Heterofruta sem atrapalhar o empilhamento
        if (Game1.player.isEating && Game1.player.itemToEat is StardewValley.Object eatingObj && eatingObj.ItemId == "HeterofloraFruit")
        {
            if (!this.rolledCurrentEat)
            {
                if (this.plantManager.TryGetPlant("HeterofloraSeeds", out BotanicalPlant? plant)
                    && plant?.Ability is HeterofloraTransmutationAbility heteroAbility)
                {
                    heteroAbility.ApplyRandomEatEffect(Game1.player, eatingObj);
                }

                this.rolledCurrentEat = true;
            }
        }
        else if (!Game1.player.isEating)
        {
            this.rolledCurrentEat = false;
        }

        if (!e.IsMultipleOf(30) || Game1.currentLocation == null)
            return;

        GameLocation location = Game1.currentLocation;

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                continue;

            string seedId = dirt.crop.netSeedIndex.Value;

            if (this.plantManager.TryGetPlant(seedId, out BotanicalPlant? plant)
                && plant?.Ability != null)
            {
                plant.Ability.OnUpdateTicked(location, pair.Key, dirt, dirt.crop);
            }
        }
    }
}