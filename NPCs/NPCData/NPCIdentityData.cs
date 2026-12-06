namespace BotanicalExpansion.NPCData;
public sealed class NPCIdentityData
{
    public string DisplayName { get; }
    public Gender Gender { get; }
    public Season BirthSeason { get; }
    public int BirthDay { get; }
    public bool CanBeRomanced { get; }

    public NPCIdentityData(
        string displayName,
        Gender gender,
        Season birthSeason,
        int birthDay,
        bool canBeRomanced = false)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("O nome de exibição do NPC não pode ser vazio.", nameof(displayName));

        this.DisplayName = displayName;
        this.Gender = gender;
        this.BirthSeason = birthSeason;
        this.BirthDay = birthDay;
        this.CanBeRomanced = canBeRomanced;
    }
}