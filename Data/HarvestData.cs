namespace BotanicalExpansion.Data;

using BotanicalExpansion.Categories;

/// <summary>Dados de um produto colhido de uma planta botânica.</summary>
public sealed class HarvestData
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public int Price { get; }
    public int SpriteIndex { get; }
    public int Edibility { get; }

    /// <summary>Categoria agrícola usada pelo Stardew Valley (flor, fruto, vegetal ou básico).</summary>
    public ProduceType ProduceType { get; }

    /// <summary>Valor numérico esperado pelo Data/Objects do jogo.</summary>
    public int Category => (int)this.ProduceType;

    public HarvestData(
        string id,
        string displayName,
        string description,
        int price,
        int spriteIndex,
        int edibility = -300,
        ProduceType produceType = ProduceType.Basic)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID do produto não pode ser vazio.", nameof(id));
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("O nome do produto não pode ser vazio.", nameof(displayName));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price), "O preço não pode ser negativo.");
        if (spriteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(spriteIndex), "O índice do sprite não pode ser negativo.");

        this.Id = id;
        this.DisplayName = displayName;
        this.Description = description;
        this.Price = price;
        this.SpriteIndex = spriteIndex;
        this.Edibility = edibility;
        this.ProduceType = produceType;
    }
}
