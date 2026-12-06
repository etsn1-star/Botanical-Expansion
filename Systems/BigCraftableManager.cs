namespace BotanicalExpansion.Systems;

using BotanicalExpansion.BigCraftables;
using BotanicalExpansion.BigCraftables.Definitions;

/// <summary>Registra e consulta as definições de Big Craftables do mod.</summary>
public class BigCraftableManager
{
    public List<BotanicalBigCraftable> BigCraftables { get; } = new();

    private readonly Dictionary<string, BotanicalBigCraftable> byId = new();

    public BigCraftableManager()
    {
        this.AddBigCraftable(new LunarIdol());
    }

    private void AddBigCraftable(BotanicalBigCraftable bigCraftable)
    {
        this.BigCraftables.Add(bigCraftable);
        this.byId[bigCraftable.Id] = bigCraftable;
    }

    public bool TryGetBigCraftable(string id, out BotanicalBigCraftable? bigCraftable)
    {
        return this.byId.TryGetValue(id, out bigCraftable);
    }
}
