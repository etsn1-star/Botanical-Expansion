namespace BotanicalExpansion.BigCraftables;

using BotanicalExpansion.BigCraftables.Abilities;
using BotanicalExpansion.Data;

/// <summary>
/// Definição C# de um Big Craftable adicionado pelo Botanical Expansion.
/// Os dados do item são publicados em Data/BigCraftables, não em Data/Objects.
/// </summary>
public abstract class BotanicalBigCraftable
{
    public BigCraftableItemData Item { get; }
    public CraftingData? Crafting { get; }
    public BigCraftableAbility? Ability { get; }

    public string Id => this.Item.Id;

    protected BotanicalBigCraftable(
        BigCraftableItemData item,
        CraftingData? crafting = null,
        BigCraftableAbility? ability = null)
    {
        this.Item = item;
        this.Crafting = crafting;
        this.Ability = ability;
    }
}
