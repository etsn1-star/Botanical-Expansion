namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Furniture;
using BotanicalExpansion.Furniture.Definitions;

public class FurnitureManager
{
    private readonly List<BotanicalFurniture> furniture = new();

    public IReadOnlyList<BotanicalFurniture> Furniture => this.furniture;

    public FurnitureManager()
    {
        this.furniture.Add(new WizardSeedPotDecor());
    }

    public bool TryGetFurniture(string id, out BotanicalFurniture? item)
    {
        item = this.furniture.FirstOrDefault(f =>
            string.Equals(f.Id, id, StringComparison.OrdinalIgnoreCase));
        return item != null;
    }
}
