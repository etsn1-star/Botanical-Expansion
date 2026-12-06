namespace BotanicalExpansion.Data;

public class ObjectItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility { get; }
    public int Category { get; }
    public string Type { get; }

    public ObjectItemData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int edibility = -300,
        int category = 0,
        string type = "Crafting")
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
        Price = price;
        SpriteIndex = spriteIndex;
        Edibility = edibility;
        Category = category;
        Type = type;
    }
}

