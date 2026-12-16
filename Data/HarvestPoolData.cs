namespace BotanicalExpansion.Data;

/// <summary>Define os produtos alternativos que uma planta pode conceder em cada colheita.</summary>
public sealed class HarvestPoolData
{
    private readonly int totalWeight;

    public IReadOnlyList<HarvestPoolEntry> Entries { get; }

    public IReadOnlyList<HarvestData> Harvests { get; }

    public HarvestPoolData(params HarvestPoolEntry[] entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (entries.Length == 0)
            throw new ArgumentException("A tabela precisa ter ao menos um produto.", nameof(entries));
        if (entries.Any(entry => entry == null))
            throw new ArgumentException("A tabela não pode conter opções nulas.", nameof(entries));

        var duplicateIds = entries
            .GroupBy(entry => entry.Harvest.Id, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateIds != null)
            throw new ArgumentException($"O produto '{duplicateIds.Key}' aparece mais de uma vez na tabela.", nameof(entries));

        this.Entries = Array.AsReadOnly((HarvestPoolEntry[])entries.Clone());
        this.Harvests = Array.AsReadOnly(entries.Select(entry => entry.Harvest).ToArray());
        this.totalWeight = entries.Sum(entry => entry.Weight);
    }

    /// <summary>Escolhe um produto respeitando os pesos relativos configurados.</summary>
    public HarvestData Choose(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        int roll = random.Next(this.totalWeight);

        foreach (HarvestPoolEntry entry in this.Entries)
        {
            if (roll < entry.Weight)
                return entry.Harvest;

            roll -= entry.Weight;
        }

        // A validação do total de pesos torna este retorno inalcançável;
        // permanece como proteção explícita contra alterações futuras.
        throw new InvalidOperationException("Não foi possível selecionar um produto da tabela.");
    }
}
