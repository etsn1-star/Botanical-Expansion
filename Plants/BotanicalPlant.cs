namespace BotanicalExpansion.Plants;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.Data;
using BotanicalExpansion.Categories;
using BotanicalExpansion.Traits;

public abstract class BotanicalPlant
{
    public string Id { get; }
    public PlantCategory Category { get; }

    public SeedData Seed { get; }
    public HarvestData Harvest { get; }
    public IReadOnlyList<HarvestData> AdditionalHarvests { get; }
    public HarvestPoolData? RandomHarvestPool { get; }
    public IReadOnlyList<HarvestData> HarvestOutputs { get; }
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
        IEnumerable<HarvestData>? additionalHarvests = null,
        HarvestPoolData? randomHarvestPool = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID da planta não pode ser vazio.", nameof(id));

        this.Id = id;
        this.Category = category;
        this.Seed = seed ?? throw new ArgumentNullException(nameof(seed));
        this.Harvest = harvest ?? throw new ArgumentNullException(nameof(harvest));
        this.Growth = growth ?? throw new ArgumentNullException(nameof(growth));
        this.RandomHarvestPool = randomHarvestPool;

        this.AdditionalHarvests = Array.AsReadOnly(
            (additionalHarvests ?? Array.Empty<HarvestData>()).ToArray());

        // O AssetManager registra todos os produtos de uma planta por meio desta coleção.
        // Produtos repetidos pelo mesmo ID são incluídos apenas uma vez (ex.: produto-base
        // também listado na tabela de colheita aleatória).
        var outputs = new List<HarvestData>();
        var knownIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        AddOutput(this.Harvest);

        foreach (HarvestData additional in this.AdditionalHarvests)
            AddOutput(additional);

        if (this.RandomHarvestPool != null)
        {
            foreach (HarvestData randomHarvest in this.RandomHarvestPool.Harvests)
                AddOutput(randomHarvest);
        }

        this.HarvestOutputs = outputs.AsReadOnly();

        void AddOutput(HarvestData output)
        {
            ArgumentNullException.ThrowIfNull(output);
            if (knownIds.Add(output.Id))
                outputs.Add(output);
        }
    }
}
