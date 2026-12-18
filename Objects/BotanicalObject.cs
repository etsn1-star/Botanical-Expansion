namespace BotanicalExpansion.Objects;

using BotanicalExpansion.Data;
using BotanicalExpansion.Objects.Abilities;

/// <summary>
/// Definição C# de um objeto (item comum) adicionado pelo Botanical Expansion.
/// </summary>
public abstract class BotanicalObject
{
    public ObjectItemData Item { get; }
    public CraftingData? Crafting { get; }
    public ObjectAbility? Ability { get; }

    public string Id => this.Item.Id;

    protected BotanicalObject(
        ObjectItemData item,
        CraftingData? crafting = null,
        ObjectAbility? ability = null)
    {
        this.Item = item ?? throw new ArgumentNullException(nameof(item));
        this.Crafting = crafting;
        this.Ability = ability;
    }
}
