namespace BotanicalExpansion.Data;

using StardewValley;

public class GrowthData
{
    public IReadOnlyList<Season> Seasons { get; }
    public IReadOnlyList<int> DaysInPhase { get; }

    public int RegrowDays { get; }
    public int SpriteIndex { get; }

    /// <summary>Nome-base opcional de um spritesheet alternativo para o estágio maduro (sem extensão).</summary>
    public string? MatureTextureName { get; }

    public GrowthData(
        IEnumerable<Season> seasons,
        IEnumerable<int> daysInPhase,
        int regrowDays = -1,
        int spriteIndex = 0,
        string? matureTextureName = null)
    {
        ArgumentNullException.ThrowIfNull(seasons);
        ArgumentNullException.ThrowIfNull(daysInPhase);

        List<Season> seasonList = seasons.Distinct().ToList();
        List<int> phaseList = daysInPhase.ToList();

        if (seasonList.Count == 0)
            throw new ArgumentException("A planta precisa ter pelo menos uma estação.");

        if (phaseList.Count == 0 || phaseList.Any(days => days < 0))
            throw new ArgumentException("As fases de crescimento são inválidas.");

        if (regrowDays < -1)
            throw new ArgumentOutOfRangeException(nameof(regrowDays));

        if (spriteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(spriteIndex));

        if (matureTextureName != null && string.IsNullOrWhiteSpace(matureTextureName))
            throw new ArgumentException("O nome do spritesheet maduro não pode ser vazio.", nameof(matureTextureName));

        this.Seasons = seasonList.AsReadOnly();
        this.DaysInPhase = phaseList.AsReadOnly();

        this.RegrowDays = regrowDays;
        this.SpriteIndex = spriteIndex;
        this.MatureTextureName = matureTextureName;
    }
}