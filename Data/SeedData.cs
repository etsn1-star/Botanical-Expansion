namespace BotanicalExpansion.Data;

/// <summary>Dados de uma semente do mod e sua forma de aquisição.</summary>
public class SeedData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }

    /// <summary>Receita de escambo sequencial da semente. Null = sem escambo.</summary>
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
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID da semente não pode ser vazio.", nameof(id));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("O nome da semente não pode ser vazio.", nameof(displayName));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price), "O preço-base não pode ser negativo.");
        if (spriteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(spriteIndex), "O índice do sprite não pode ser negativo.");

        this.Id = id;
        this.DisplayName = displayName;
        this.Description = description;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.ShopId = shopId;
        this.Trade = trade;
    }
}