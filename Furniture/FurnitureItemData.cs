namespace BotanicalExpansion.Furniture;

using Microsoft.Xna.Framework;

public class FurnitureItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public string Type { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Rotations { get; }
    public Point? Size { get; }
    public string? TextureAssetSuffix { get; }

    public FurnitureItemData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        string type = "decor",
        int rotations = 1,
        Point? size = null,
        string? textureAssetSuffix = null)
    {
        this.Id = id ?? throw new ArgumentNullException(nameof(id));
        this.DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        this.Description = description ?? throw new ArgumentNullException(nameof(description));
        this.Type = string.IsNullOrWhiteSpace(type) ? "decor" : type;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Rotations = Math.Max(1, rotations);
        this.Size = size;
        this.TextureAssetSuffix = textureAssetSuffix;
    }
}
