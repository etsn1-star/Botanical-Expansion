namespace BotanicalExpansion.Data;

public sealed class ShopTradeData
{
    public string ShopId { get; }
    public string RequiredItemId { get; }
    public int RequiredAmount { get; }
    public string? Condition { get; }

    public ShopTradeData(
        string shopId,
        string requiredItemId,
        int requiredAmount = 1,
        string? condition = null)
    {
        if (string.IsNullOrWhiteSpace(shopId))
            throw new ArgumentException("O ID da loja não pode ser vazio.", nameof(shopId));
        if (string.IsNullOrWhiteSpace(requiredItemId))
            throw new ArgumentException("O ID do item de troca não pode ser vazio.", nameof(requiredItemId));

        this.ShopId = shopId;
        this.RequiredItemId = requiredItemId;
        this.RequiredAmount = requiredAmount;
        this.Condition = condition;
    }
}