namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;

public abstract class BotanicalPlant
{
    public string Id { get; }
    public PlantCategory Category { get; }

    public SeedData Seed { get; }
    public HarvestData Harvest { get; }
    public IReadOnlyList<HarvestData> AdditionalHarvests { get; }
    public GrowthData Growth { get; }

    public string SeedId => this.Seed.Id;
    public string HarvestId => this.Harvest.Id;

    public PlantAbility? Ability { get; protected set; }

    protected BotanicalPlant(
        string id,
        PlantCategory category,
        SeedData seed,
        HarvestData harvest,
        GrowthData growth,
        params HarvestData[] additionalHarvests
        )
    {
        this.Id = id;
        this.Category = category;
        this.Seed = seed;
        this.Harvest = harvest;
        this.Growth = growth;
        this.AdditionalHarvests = additionalHarvests;

    }
}