namespace BotanicalExpansion.Data;

using StardewValley;

public class GrowthData
{
    public List<Season> Seasons { get; }
    public List<int> DaysInPhase { get; }
    public int RegrowDays { get; }
    public int SpriteIndex { get; }

    public GrowthData(
        List<Season> seasons,
        List<int> daysInPhase,
        int regrowDays = -1,
        int spriteIndex = 0)
    {
        this.Seasons = seasons;
        this.DaysInPhase = daysInPhase;
        this.RegrowDays = regrowDays;
        this.SpriteIndex = spriteIndex;
    }
}