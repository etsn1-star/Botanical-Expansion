namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Furniture;
using BotanicalExpansion.Furniture.Definitions;

/// <summary>Catálogo único das definições de móveis do mod.</summary>
public sealed class FurnitureManager
{
    private readonly List<BotanicalFurniture> furniture = new();
    private readonly Dictionary<string, BotanicalFurniture> byId =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<BotanicalFurniture> Furniture => this.furniture;

    public FurnitureManager()
    {
        this.AddFurniture(new WizardSeedPotDecor());
        this.AddFurniture(new WizardPlantPotDecor());
    }

    private void AddFurniture(BotanicalFurniture item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!this.byId.TryAdd(item.Id, item))
        {
            throw new InvalidOperationException(
                $"Já existe um móvel do Botanical Expansion com o ID '{item.Id}'.");
        }

        this.furniture.Add(item);
    }

    public bool TryGetFurniture(string id, out BotanicalFurniture? item)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            item = null;
            return false;
        }

        return this.byId.TryGetValue(id, out item);
    }
}
