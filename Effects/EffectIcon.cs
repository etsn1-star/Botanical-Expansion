
namespace BotanicalExpansion.Effects;

public sealed class EffectIcon
{
    public string Name { get; }
    public int SpriteIndex { get; }

    /// <summary>
    /// Caminho do asset registrado no GameContent.
    /// Ex.: "Expedito.BotanicalExpansion/Effects/Immortality"
    /// </summary>
    public string GetTextureAssetName(string modId)
    {
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("O ID do mod não pode ser vazio.", nameof(modId));

        return $"{modId}/Effects/{this.Name}";
    }

    /// <summary>
    /// Caminho relativo do PNG dentro do projeto.
    /// </summary>
    public string FilePath => $"assets/effects/{this.Name}.png";

    public EffectIcon(string name, int spriteIndex = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("O nome do ícone não pode ser vazio.", nameof(name));

        if (spriteIndex < 0)
            throw new ArgumentOutOfRangeException(
                nameof(spriteIndex),
                "O índice do sprite não pode ser negativo."
            );

        this.Name = name;
        this.SpriteIndex = spriteIndex;
    }
}
