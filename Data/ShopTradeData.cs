namespace BotanicalExpansion.Data;

/// <summary>
/// Receita de escambo sequencial de uma semente: os ingredientes são entregues um a um, na ordem,
/// e o produto só é concedido quando a última etapa é concluída. Aceita qualquer número de etapas (>= 1).
/// </summary>
public sealed class ShopTradeData
{
    public string ShopId { get; }
    public IReadOnlyList<TradeStepData> Steps { get; }
    public string? Condition { get; }

    public ShopTradeData(string shopId, string? condition, params TradeStepData[] steps)
    {
        if (string.IsNullOrWhiteSpace(shopId))
            throw new ArgumentException("O ID da loja não pode ser vazio.", nameof(shopId));
        if (steps == null || steps.Length == 0)
            throw new ArgumentException("Uma receita de escambo precisa de pelo menos um ingrediente.", nameof(steps));
        if (steps.Any(step => step == null))
            throw new ArgumentException("Uma receita de escambo não pode conter etapas nulas.", nameof(steps));

        this.ShopId = shopId;
        this.Condition = condition;
        this.Steps = Array.AsReadOnly((TradeStepData[])steps.Clone());
    }

    public ShopTradeData(string shopId, params TradeStepData[] steps)
        : this(shopId, null, steps)
    {
    }
}
