namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Plants;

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
        this.AddPlant(new LunarLotus());
        this.AddPlant(new FurrowWanderer());
    }

    private void AddPlant(BotanicalPlant plant)
    {
        this.Plants.Add(plant);
        this.plantsBySeedId[plant.SeedId] = plant;
    }

    public bool TryGetPlant(string seedId, out BotanicalPlant? plant)
    {
        return this.plantsBySeedId.TryGetValue(seedId, out plant);
    }
}