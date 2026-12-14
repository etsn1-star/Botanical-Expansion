namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Data;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Shops;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

/// <summary>
/// Ponte entre a máquina de estados (BarterManager) e o ShopMenu nativo: mostra no menu o ingrediente da etapa
/// atual (usando o próprio item/quantidade de escambo do jogo), bloqueia a venda e processa as tentativas de compra.
/// Não contém regras de transação — apenas apresentação e comunicação com o menu.
/// </summary>
public class ShopMenuBarterIntegration
{
    private readonly BarterManager barterManager;
    private readonly ShopManager shopManager;
    private readonly IMonitor monitor;

    /// <summary>Falso se o patch de compra não pôde ser aplicado: nesse caso as lojas de escambo ficam fechadas (fail-safe).</summary>
    public bool PurchaseHookActive { get; set; }

    public ShopMenuBarterIntegration(BarterManager barterManager, ShopManager shopManager, IMonitor monitor)
    {
        this.barterManager = barterManager;
        this.shopManager = shopManager;
        this.monitor = monitor;
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
    }

    public bool IsBarterMenu(ShopMenu menu)
    {
        return this.shopManager.TryGetShop(menu.ShopId, out BotanicalShop? shop) && shop != null;
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (e.NewMenu is not ShopMenu menu || !this.IsBarterMenu(menu))
            return;

        if (!this.PurchaseHookActive)
        {
            this.monitor.Log("[Barter] Hook de compra inativo; fechando a loja de escambo por segurança.", LogLevel.Error);
            Game1.exitActiveMenu();
            return;
        }

        // Nada pode ser vendido nesta loja: nenhum item do inventário fica selecionável para venda.
        menu.inventory.highlightMethod = _ => false;

        foreach (ISalable salable in menu.forSale.ToList())
            this.RefreshEntry(menu, salable);
    }

    /// <summary>Atualiza o item/quantidade de escambo da entrada de acordo com a etapa atual do jogador.</summary>
    public void RefreshEntry(ShopMenu menu, ISalable salable)
    {
        if (salable is not Item item
            || !this.barterManager.TryGetRecipe(menu.ShopId, item.ItemId, out BotanicalPlant? plant, out _)
            || plant == null
            || !menu.itemPriceAndStock.TryGetValue(salable, out var info))
            return;

        TradeStepData step = this.barterManager.GetCurrentStep(Game1.player, menu.ShopId, plant);

        // Altera e regrava a entrada (o menu lê o dicionário a cada frame); funciona com struct ou classe.
        info.Price = 0;
        info.TradeItem = step.ItemId;
        info.TradeItemCount = step.Amount;
        menu.itemPriceAndStock[salable] = info;
    }

    /// <summary>Chamado pelo patch no lugar da compra nativa. Nunca cobra ouro e nunca entrega o produto fora da última etapa.</summary>
    public void HandlePurchaseAttempt(ShopMenu menu, ISalable salable)
    {
        BarterOutcome outcome = BarterOutcome.NotABarterItem;

        if (salable is Item item)
        {
            outcome = this.barterManager.TryDeliver(
                Game1.player,
                menu.ShopId,
                item.ItemId,
                canReceiveProduct: () => CanHold(menu, item),
                giveProduct: product => Give(menu, product));
        }

        switch (outcome)
        {
            case BarterOutcome.StepCompleted:
                Game1.playSound("purchaseClick");
                break;
            case BarterOutcome.RecipeCompleted:
                Game1.playSound("purchase");
                break;
            default:
                Game1.playSound("cancel");
                break;
        }

        this.RefreshEntry(menu, salable);
    }

    private static bool CanHold(ShopMenu menu, Item sample)
    {
        return menu.heldItem == null
            || (menu.heldItem is Item held && held.canStackWith(sample) && held.Stack < held.maximumStackSize());
    }

    private static bool Give(ShopMenu menu, Item product)
    {
        if (menu.heldItem == null)
        {
            menu.heldItem = product; // igual ao jogo: o produto vai para o cursor
            return true;
        }

        if (menu.heldItem is Item held && held.canStackWith(product) && held.Stack < held.maximumStackSize())
        {
            held.Stack += product.Stack;
            return true;
        }

        return false;
    }
}
