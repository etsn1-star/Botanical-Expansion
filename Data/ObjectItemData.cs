namespace BotanicalExpansion.Data;

using BotanicalExpansion.Categories;

/// <summary>Dados genéricos de um objeto comum do mod.</summary>
public class ObjectItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility { get; }
    public ProduceType ProduceType { get; }
    public int Category => (int)this.ProduceType;
    public string Type { get; }

    public ObjectItemData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int edibility = -300,
        ProduceType produceType = ProduceType.Basic,
        string type = "Crafting")
    {
        this.Id = id;
        this.DisplayName = displayName;
        this.Description = description;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Edibility = edibility;
        this.ProduceType = produceType;
        this.Type = type;
    }
}
