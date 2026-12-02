namespace BotanicalExpansion.Data;
public class HarvestData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility {get;}

    public HarvestData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int edibility)
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
        Price = price;
        SpriteIndex = spriteIndex;
        Edibility = edibility;
    }
}