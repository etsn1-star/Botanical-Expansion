namespace BotanicalExpansion.Furniture;

using BotanicalExpansion.Furniture.Abilities;

/// <summary>
/// Definição C# de um móvel/decorativo adicionado pelo Botanical Expansion,
/// publicado em Data/Furniture e gerenciado nativamente como StardewValley.Objects.Furniture.
/// </summary>
public abstract class BotanicalFurniture
{
    public FurnitureItemData Item { get; }
    public FurnitureAbility? Ability { get; }

    public string Id => this.Item.Id;

    protected BotanicalFurniture(
        FurnitureItemData item,
        FurnitureAbility? ability = null)
    {
        this.Item = item ?? throw new ArgumentNullException(nameof(item));
        this.Ability = ability;
    }
}
