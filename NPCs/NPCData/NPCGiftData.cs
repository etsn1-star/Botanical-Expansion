namespace BotanicalExpansion.NPCData;
public sealed class NPCGiftData
{
    public string Love { get; }
    public string Like { get; }
    public string Dislike { get; }
    public string Hate { get; }
    public string Neutral { get; }

    public NPCGiftData(
        string love = "",
        string like = "",
        string dislike = "",
        string hate = "",
        string neutral = "")
    {
        this.Love = love;
        this.Like = like;
        this.Dislike = dislike;
        this.Hate = hate;
        this.Neutral = neutral;
    }
}