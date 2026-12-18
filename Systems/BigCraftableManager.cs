namespace BotanicalExpansion.Systems;

using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.BigCraftables.Definitions;

/// <summary>Registra e consulta as definições de Big Craftables do mod.</summary>
public sealed class BigCraftableManager
{
    private readonly List<BotanicalBigCraftable> bigCraftables = new();
    private readonly Dictionary<string, BotanicalBigCraftable> byId =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<BotanicalBigCraftable> BigCraftables => this.bigCraftables;

    public BigCraftableManager()
    {
        this.AddBigCraftable(new LunarIdol());
    }

    private void AddBigCraftable(BotanicalBigCraftable bigCraftable)
    {
        ArgumentNullException.ThrowIfNull(bigCraftable);

        if (!this.byId.TryAdd(bigCraftable.Id, bigCraftable))
        {
            throw new InvalidOperationException(
                $"Já existe um Big Craftable do Botanical Expansion com o ID '{bigCraftable.Id}'.");
        }

        this.bigCraftables.Add(bigCraftable);
    }

    public bool TryGetBigCraftable(string? id, out BotanicalBigCraftable? bigCraftable)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            bigCraftable = null;
            return false;
        }

        return this.byId.TryGetValue(id, out bigCraftable);
    }
}
