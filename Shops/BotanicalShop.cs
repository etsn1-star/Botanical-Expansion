namespace BotanicalExpansion.Shops;

using Microsoft.Xna.Framework;

public abstract class BotanicalShop
{
    public string Id { get; }
    public string TileActionId { get; }
    public string LocationName { get; }
    public IReadOnlyList<Point> InteractiveTiles { get; }

    protected BotanicalShop(
        string id,
        string tileActionId,
        string locationName,
        IReadOnlyList<Point> interactiveTiles)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID da loja não pode ser vazio.", nameof(id));
        if (string.IsNullOrWhiteSpace(tileActionId))
            throw new ArgumentException("O ID da ação de tile não pode ser vazio.", nameof(tileActionId));
        if (string.IsNullOrWhiteSpace(locationName))
            throw new ArgumentException("O nome da localização não pode ser vazio.", nameof(locationName));

        this.Id = id;
        this.TileActionId = tileActionId;
        this.LocationName = locationName;
        this.InteractiveTiles = interactiveTiles ?? throw new ArgumentNullException(nameof(interactiveTiles));
    }

    public virtual bool IsOpenAt(int timeOfDay) => true;

    public virtual string ClosedMessage => "Esta loja não está aberta no momento.";

    protected static IReadOnlyList<Point> BuildHorizontalRow(int startX, int endX, int y)
    {
        int minX = Math.Min(startX, endX);
        int maxX = Math.Max(startX, endX);

        var tiles = new List<Point>(maxX - minX + 1);
        for (int x = minX; x <= maxX; x++)
        {
            tiles.Add(new Point(x, y));
        }

        return tiles.AsReadOnly();
    }
}