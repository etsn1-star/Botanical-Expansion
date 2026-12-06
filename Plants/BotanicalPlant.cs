namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Data;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Abilities;
using BotanicalExpansion.Traits;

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

    /// <summary>Características da planta (ex.: Nocturnal). Definidas pelo construtor da planta concreta.</summary>
    public PlantTrait Traits { get; protected set; } = PlantTrait.None;

    public bool HasTrait(PlantTrait trait) => (this.Traits & trait) == trait;

   protected BotanicalPlant(
    string id,
    PlantCategory category,
    SeedData seed,
    HarvestData harvest,
    GrowthData growth,
    params HarvestData[] additionalHarvests
)
{
    if (string.IsNullOrWhiteSpace(id))
        throw new ArgumentException("O ID da planta não pode ser vazio.", nameof(id));

    this.Id = id;
    this.Category = category;
    this.Seed = seed ?? throw new ArgumentNullException(nameof(seed));
    this.Harvest = harvest ?? throw new ArgumentNullException(nameof(harvest));
    this.Growth = growth ?? throw new ArgumentNullException(nameof(growth));

    this.AdditionalHarvests = Array.AsReadOnly(
        additionalHarvests.ToArray()
    );
}
}