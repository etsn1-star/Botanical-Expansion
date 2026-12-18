namespace BotanicalExpansion.Data;

/// <summary>Dados de publicação de um objeto comum do mod em Data/Objects.</summary>
public sealed class ObjectItemData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility { get; }
    public int Category { get; }
    public string Type { get; }

    /// <summary>
    /// Nome do asset de textura sem extensão e sem o prefixo do mod.
    /// O arquivo correspondente deve existir em assets/&lt;TextureName&gt;.png.
    /// </summary>
    public string TextureName { get; }

    public ObjectItemData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int category = 0,
        int edibility = -300,
        string type = "Basic",
        string? textureName = null)
    {
        this.Id = string.IsNullOrWhiteSpace(id)
            ? throw new ArgumentException("O ID do objeto não pode ser vazio.", nameof(id))
            : id;
        this.DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        this.Description = description ?? throw new ArgumentNullException(nameof(description));
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Category = category;
        this.Edibility = edibility;
        this.Type = string.IsNullOrWhiteSpace(type) ? "Basic" : type;
        this.TextureName = string.IsNullOrWhiteSpace(textureName) ? id : textureName;
    }
}
