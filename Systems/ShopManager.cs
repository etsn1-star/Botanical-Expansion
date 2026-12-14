namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Shops;

public class ShopManager
{
    private readonly List<BotanicalShop> shops = new();
    private readonly Dictionary<string, BotanicalShop> shopsById = new();

    public IReadOnlyList<BotanicalShop> Shops => this.shops;

    public ShopManager(params BotanicalShop[] shops)
    {
        ArgumentNullException.ThrowIfNull(shops);

        foreach (BotanicalShop shop in shops)
            this.AddShop(shop);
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