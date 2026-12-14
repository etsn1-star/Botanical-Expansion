namespace BotanicalExpansion.Shops;

using Microsoft.Xna.Framework;

public sealed class NightSeedShop : BotanicalShop
{
    public const string DefaultShopId = "Expedito.BotanicalExpansion_NightSeedShop";
    public const string DefaultTileActionId = "Expedito.BotanicalExpansion_OpenNightShop";
    public const string DefaultLocation = "Expedito.BotanicalExpansion_SiblingsHouse";

    public const int OpenTime = 1800;  // 18:00
    public const int CloseTime = 2400; // 00:00

    public override string ClosedMessage => "O comércio noturno só funciona entre 18:00 e 00:00.";

    public NightSeedShop(int startX, int endX, int y)
        : base(
            id: DefaultShopId,
            tileActionId: DefaultTileActionId,
            locationName: DefaultLocation,
            interactiveTiles: BuildHorizontalRow(startX, endX, y))
    {
    }

    public NightSeedShop(params Point[] tiles)
        : base(
            id: DefaultShopId,
            tileActionId: DefaultTileActionId,
            locationName: DefaultLocation,
            interactiveTiles: ToReadOnlyTiles(tiles))
    {
    }

    private static IReadOnlyList<Point> ToReadOnlyTiles(Point[] tiles)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        if (tiles.Length == 0)
            throw new ArgumentException("A loja precisa ter pelo menos um tile interativo.", nameof(tiles));

        return Array.AsReadOnly(tiles);
    }

    public override bool IsOpenAt(int timeOfDay)
    {
        return timeOfDay >= OpenTime && timeOfDay < CloseTime;
    }
}