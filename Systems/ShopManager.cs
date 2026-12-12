namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Shops;

public class ShopManager
{
    private readonly List<BotanicalShop> shops = new();
    private readonly Dictionary<string, BotanicalShop> shopsById = new();

    public IReadOnlyList<BotanicalShop> Shops => this.shops;

    public ShopManager()
    {
        this.RegisterShops();
    }

    private void RegisterShops()
    {
        this.AddShop(new NightSeedShop(startX: 4, endX: 6, y: 17));
    }

    private void AddShop(BotanicalShop shop)
    {
        ArgumentNullException.ThrowIfNull(shop);

        if (this.shopsById.ContainsKey(shop.Id))
        {
            throw new InvalidOperationException(
                $"Já existe uma loja registrada com o ID '{shop.Id}'."
            );
        }

        this.shops.Add(shop);
        this.shopsById.Add(shop.Id, shop);
    }

    public bool TryGetShop(string? shopId, out BotanicalShop? shop)
    {
        if (string.IsNullOrWhiteSpace(shopId))
        {
            shop = null;
            return false;
        }

        return this.shopsById.TryGetValue(shopId, out shop);
    }
}