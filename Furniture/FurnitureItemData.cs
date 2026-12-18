namespace BotanicalExpansion.Furniture;

using Microsoft.Xna.Framework;

/// <summary>Dados estáticos usados para publicar um móvel em Data/Furniture (Stardew Valley 1.6).</summary>
public sealed class FurnitureItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Type { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Rotations { get; }
    public Point? TextureSize { get; }
    public Point? BoundingBoxSize { get; }
    public int PlacementRestriction { get; }
    public string? TextureAssetSuffix { get; }
    public bool ExcludeFromRandomSale { get; }
    public string? ContextTags { get; }

    public FurnitureItemData(
        string id,
        string displayName,
        int price,
        int spriteIndex,
        string type = "decor",
        int rotations = 1,
        Point? textureSize = null,
        Point? boundingBoxSize = null,
        int placementRestriction = -1,
        string? textureAssetSuffix = null,
        bool excludeFromRandomSale = false,
        string? contextTags = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Furniture ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Furniture display name is required.", nameof(displayName));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price), "Furniture price cannot be negative.");
        if (spriteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(spriteIndex), "Furniture sprite index cannot be negative.");
        if (rotations is not (1 or 2 or 4))
            throw new ArgumentOutOfRangeException(nameof(rotations), "Furniture rotations must be 1, 2, or 4.");
        if (placementRestriction is not (-1 or 0 or 1 or 2))
            throw new ArgumentOutOfRangeException(nameof(placementRestriction));

        ValidateSize(textureSize, nameof(textureSize));
        ValidateSize(boundingBoxSize, nameof(boundingBoxSize));

        this.Id = id;
        this.DisplayName = displayName;
        this.Type = string.IsNullOrWhiteSpace(type) ? "decor" : type;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Rotations = rotations;
        this.TextureSize = textureSize;
        this.BoundingBoxSize = boundingBoxSize;
        this.PlacementRestriction = placementRestriction;
        this.TextureAssetSuffix = string.IsNullOrWhiteSpace(textureAssetSuffix)
            ? null
            : textureAssetSuffix.Trim();
        this.ExcludeFromRandomSale = excludeFromRandomSale;
        this.ContextTags = string.IsNullOrWhiteSpace(contextTags) ? null : contextTags.Trim();
    }

    private static void ValidateSize(Point? size, string parameterName)
    {
        if (size is Point value && (value.X <= 0 || value.Y <= 0))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Furniture dimensions must be positive when specified.");
        }
    }
}
