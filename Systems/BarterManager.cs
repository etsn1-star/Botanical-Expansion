namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Data;
using BotanicalExpansion.Plants;
using StardewModdingAPI;
using StardewValley;

public enum BarterOutcome
{
    NotABarterItem,
    MissingIngredients,
    NoRoomForProduct,
    StepCompleted,
    RecipeCompleted,
    Failed
}

/// <summary>
/// Máquina de estados do escambo sequencial. Não conhece menus nem interface: sabe apenas as receitas
/// (via PlantManager), o progresso de cada jogador (BarterProgressStore) e as regras da transação.
/// </summary>
public class BarterManager
{
    private readonly PlantManager plantManager;
    private readonly BarterProgressStore progress;
    private readonly IMonitor monitor;

    public BarterManager(PlantManager plantManager, BarterProgressStore progress, IMonitor monitor)
    {
        this.plantManager = plantManager;
        this.progress = progress;
        this.monitor = monitor;
    }

    public bool TryGetRecipe(string shopId, string? seedId, out BotanicalPlant? plant, out ShopTradeData? trade)
    {
        plant = null;
        trade = null;

        if (!this.plantManager.TryGetPlant(seedId, out plant) || plant?.Seed.Trade == null)
            return false;

        trade = plant.Seed.Trade;
        return trade.ShopId == shopId;
    }

    public int GetCurrentStepIndex(Farmer player, string shopId, BotanicalPlant plant)
    {
        ShopTradeData trade = plant.Seed.Trade!;
        return this.progress.GetStep(player, shopId, plant.SeedId, trade.Steps.Count);
    }

    public TradeStepData GetCurrentStep(Farmer player, string shopId, BotanicalPlant plant)
    {
        return plant.Seed.Trade!.Steps[this.GetCurrentStepIndex(player, shopId, plant)];
    }

    public void Reset(Farmer player, string shopId, BotanicalPlant plant)
    {
        this.progress.SetStep(player, shopId, plant.SeedId, 0);
    }

    /// <summary>
    /// Tenta entregar o ingrediente da etapa atual. Todas as validações acontecem ANTES de qualquer alteração;
    /// depois disso, consumo + avanço de progresso (+ entrega do produto na última etapa) ocorrem no mesmo
    /// bloco síncrono, com reembolso se algo falhar no meio.
    /// </summary>
    /// <param name="giveProduct">Entrega o produto (na última etapa). Retorna false se não conseguir entregar.</param>
    /// <param name="canReceiveProduct">Checa, antes de consumir qualquer coisa, se o produto poderá ser entregue.</param>
    public BarterOutcome TryDeliver(
        Farmer player,
        string shopId,
        string seedId,
        Func<bool> canReceiveProduct,
        Func<Item, bool> giveProduct)
    {
        if (!this.TryGetRecipe(shopId, seedId, out BotanicalPlant? plant, out ShopTradeData? trade)
            || plant == null || trade == null)
            return BarterOutcome.NotABarterItem;

        int stepIndex = this.progress.GetStep(player, shopId, seedId, trade.Steps.Count);
        TradeStepData step = trade.Steps[stepIndex];
        bool isLastStep = stepIndex == trade.Steps.Count - 1;

        string ingredientId = ItemRegistry.QualifyItemId(step.ItemId) ?? step.ItemId;

        // --- Validações (sem efeitos colaterais) ---
        if (player.Items.CountId(ingredientId) < step.Amount)
            return BarterOutcome.MissingIngredients;

        if (isLastStep && !canReceiveProduct())
            return BarterOutcome.NoRoomForProduct;

        // --- Transação ---
        try
        {
            player.Items.ReduceId(ingredientId, step.Amount);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"[Barter] Falha ao consumir '{step.ItemId}': {ex}", LogLevel.Error);
            return BarterOutcome.Failed;
        }

        try
        {
            if (isLastStep)
            {
                // Progresso primeiro (volta ao início); se a entrega falhar, o catch restaura tudo.
                this.progress.SetStep(player, shopId, seedId, 0);

                Item product = ItemRegistry.Create($"(O){seedId}");
                if (!giveProduct(product))
                    throw new InvalidOperationException("Não foi possível entregar o produto.");

                return BarterOutcome.RecipeCompleted;
            }

            this.progress.SetStep(player, shopId, seedId, stepIndex + 1);
            return BarterOutcome.StepCompleted;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"[Barter] Falha na etapa {stepIndex + 1}/{trade.Steps.Count} de '{seedId}'; reembolsando. {ex}", LogLevel.Error);
            this.Refund(player, step);
            this.progress.SetStep(player, shopId, seedId, stepIndex);
            return BarterOutcome.Failed;
        }
    }

    private void Refund(Farmer player, TradeStepData step)
    {
        Item refund = ItemRegistry.Create(ItemRegistry.QualifyItemId(step.ItemId) ?? step.ItemId, step.Amount);
        Item? leftover = player.addItemToInventory(refund);
        if (leftover != null)
            Game1.createItemDebris(leftover, player.getStandingPosition(), player.FacingDirection);
    }
}
