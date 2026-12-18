namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Plants;

public class PlantManager
{
    private readonly List<BotanicalPlant> plants = new();

    public IReadOnlyList<BotanicalPlant> Plants => this.plants;

    private readonly Dictionary<string, BotanicalPlant> plantsBySeedId =
        new(StringComparer.OrdinalIgnoreCase);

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
        this.AddPlant(new CarrionTongue());
        this.AddPlant(new Lunaria());
        this.AddPlant(new Xadrezal());
        this.AddPlant(new Insectivora());
    }

    private void AddPlant(BotanicalPlant plant)
    {
        ArgumentNullException.ThrowIfNull(plant);

        if (this.plantsBySeedId.ContainsKey(plant.SeedId))
        {
            throw new InvalidOperationException(
                $"Já existe uma planta registrada com o ID de semente '{plant.SeedId}'."
            );
        }

        if (this.plants.Any(existing => string.Equals(
                existing.Id, plant.Id, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Já existe uma planta registrada com o ID '{plant.Id}'."
            );
        }

        this.plants.Add(plant);
        this.plantsBySeedId.Add(plant.SeedId, plant);
    }

    public bool TryGetPlant(string? seedId, out BotanicalPlant? plant)
    {
        if (string.IsNullOrWhiteSpace(seedId))
        {
            plant = null;
            return false;
        }

        return this.plantsBySeedId.TryGetValue(seedId, out plant);
    }
}