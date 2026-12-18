namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Shops;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;

/// <summary>Registra as ações de tile das lojas customizadas do mod.</summary>
public sealed class ShopActionManager
{
    private readonly ShopManager shopManager;
    private readonly IMonitor monitor;
    private bool eventsRegistered;

    public ShopActionManager(ShopManager shopManager, IMonitor monitor)
    {
        this.shopManager = shopManager ?? throw new ArgumentNullException(nameof(shopManager));
        this.monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
    }

    public void RegisterEvents(IModHelper helper)
    {
        ArgumentNullException.ThrowIfNull(helper);
        if (this.eventsRegistered)
            return;

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.eventsRegistered = true;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        foreach (BotanicalShop shop in this.shopManager.Shops)
        {
            BotanicalShop currentShop = shop;

            GameLocation.RegisterTileAction(
                currentShop.TileActionId,
                (location, args, player, tile) =>
                {
                    if (!currentShop.IsOpenAt(Game1.timeOfDay))
                    {
                        Game1.drawObjectDialogue(currentShop.ClosedMessage);
                        return true;
                    }

                    if (!Utility.TryOpenShopMenu(currentShop.Id, location))
                    {
                        this.monitor.Log(
                            $"[Loja] O jogo não abriu a loja '{currentShop.Id}' " +
                            "(TryOpenShopMenu retornou false). Verifique Data/Shops: dono, condições e itens.",
                            LogLevel.Warn);
                    }

                    return true;
                });
        }
    }
}
