namespace BotanicalExpansion.Data;
public class SeedData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }

    public ShopTradeData? Trade { get; }

    /// <summary>Id da loja do jogo (Data/Shops) que vende esta semente. Null = não vendida em loja.</summary>
    public string? ShopId { get; }

    public SeedData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        string? shopId = null,
    ShopTradeData? trade = null)
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
        Price = price;
        SpriteIndex = spriteIndex;
        ShopId = shopId;
        Trade = trade;
    }
}