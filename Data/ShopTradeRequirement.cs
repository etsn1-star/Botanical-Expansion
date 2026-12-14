namespace BotanicalExpansion.Data;

/// <summary>Um ingrediente exigido por unidade em uma troca de loja.</summary>
public sealed class ShopTradeRequirement
{
    public string ItemId { get; }
    public int Amount { get; }

    public ShopTradeRequirement(string itemId, int amount)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            throw new ArgumentException("O ID do ingrediente não pode ser vazio.", nameof(itemId));
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "A quantidade do ingrediente deve ser maior que zero.");

        this.ItemId = itemId;
        this.Amount = amount;
    }
}
