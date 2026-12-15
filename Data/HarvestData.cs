namespace BotanicalExpansion.Data;

public sealed class HarvestData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility { get; }

    public int Category { get; }
    public ProduceType ProduceType { get; }
    public int ProduceCategory => (int)this.ProduceType;

    public HarvestData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int edibility = -300,
        int category = 0,
        ProduceType produceType = ProduceType.Basic)
    {
        this.Id = id;
        this.DisplayName = displayName;
        this.Description = description;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Edibility = edibility;
        this.Category = category;
        this.ProduceType = produceType;
    }
}