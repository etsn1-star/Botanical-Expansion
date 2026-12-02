namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public class PlantManager
{
    public List<BotanicalPlant> Plants { get; } = new();
    private readonly Dictionary<string, BotanicalPlant> plantsBySeedId = new();

    public PlantManager()
    {
        this.RegisterPlants();
    }

    private void RegisterPlants()
    {
        this.AddPlant(new CrimsonMandrake());
        this.AddPlant(new MuddyRoot());
        this.AddPlant(new Heteroflora());
    }

    private void AddPlant(BotanicalPlant plant)
    {
        this.Plants.Add(plant);
        this.plantsBySeedId[plant.SeedId] = plant;
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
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
                if (this.plantsBySeedId.TryGetValue(seedId, out BotanicalPlant? plant) && plant.Ability != null)
                {
                    plant.Ability.OnDayStarted(location, pair.Key, dirt, dirt.crop);
                }
            }

            return true;
        });
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !e.IsMultipleOf(30) || Game1.currentLocation == null)
            return;

        GameLocation location = Game1.currentLocation;

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                continue;

            string seedId = dirt.crop.netSeedIndex.Value;
            if (this.plantsBySeedId.TryGetValue(seedId, out BotanicalPlant? plant) && plant.Ability != null)
            {
                plant.Ability.OnUpdateTicked(location, pair.Key, dirt, dirt.crop);
            }
        }
    }

    public void RegisterSeedCommands(IModHelper helper, IMonitor monitor)
    {
        foreach (BotanicalPlant plant in this.Plants)
        {
            string commandName = $"seeds_{plant.Id}";

            helper.ConsoleCommands.Add(
                commandName,
                $"Adiciona uma semente de {plant.Seed.DisplayName}.",
                (command, args) =>
                {
                    if (!Context.IsWorldReady)
                    {
                        monitor.Log("Carregue um save primeiro!", LogLevel.Warn);
                        return;
                    }

                    Item seed = ItemRegistry.Create($"(O){plant.SeedId}");
                    Game1.player.addItemToInventory(seed);

                    monitor.Log($"Semente de {plant.Seed.DisplayName} adicionada!", LogLevel.Info);
                }
            );
        }
    }
}