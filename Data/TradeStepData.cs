namespace BotanicalExpansion.Data;

/// <summary>Uma etapa de uma receita de escambo: um ingrediente e a quantidade exigida.</summary>
public sealed class TradeStepData
{
    /// <summary>ID do item exigido (de preferência qualificado, ex.: "(O)767").</summary>
    public string ItemId { get; }
    public int Amount { get; }

    public TradeStepData(string itemId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            throw new ArgumentException("O ID do ingrediente não pode ser vazio.", nameof(itemId));
        if (amount < 1)
            throw new ArgumentOutOfRangeException(nameof(amount), "A quantidade do ingrediente deve ser pelo menos 1.");

        this.ItemId = itemId;
        this.Amount = amount;
    }
}
