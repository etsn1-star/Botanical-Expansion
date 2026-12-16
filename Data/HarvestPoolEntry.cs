namespace BotanicalExpansion.Data;

/// <summary>Um produto possível em uma tabela de colheita aleatória e seu peso relativo.</summary>
public sealed class HarvestPoolEntry
{
    public HarvestData Harvest { get; }
    public int Weight { get; }

    public HarvestPoolEntry(HarvestData harvest, int weight = 1)
    {
        this.Harvest = harvest ?? throw new ArgumentNullException(nameof(harvest));

        if (weight <= 0)
            throw new ArgumentOutOfRangeException(nameof(weight), "O peso precisa ser maior que zero.");

        this.Weight = weight;
    }
}
