namespace BotanicalExpansion.Data;

/// <summary>
/// Dados próprios de um Big Craftable. Não inclui propriedades exclusivas de objetos comuns,
/// como categoria e comestibilidade.
/// </summary>
public class BigCraftableItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Fragility { get; }
    public bool CanBePlacedIndoors { get; }
    public bool CanBePlacedOutdoors { get; }
    public bool IsLamp { get; }

    public BigCraftableItemData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int fragility = 0,
        bool canBePlacedIndoors = true,
        bool canBePlacedOutdoors = true,
        bool isLamp = false)
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
        Price = price;
        SpriteIndex = spriteIndex;
        Fragility = fragility;
        CanBePlacedIndoors = canBePlacedIndoors;
        CanBePlacedOutdoors = canBePlacedOutdoors;
        IsLamp = isLamp;
    }
}
