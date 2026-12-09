namespace BotanicalExpansion.NPCData;

using StardewValley;

/// <summary>Como o aniversário do NPC é definido.</summary>
public enum NPCBirthdayRule
{
    /// <summary>Estação e dia fixos, informados na definição do NPC.</summary>
    Fixed,

    /// <summary>
    /// O aniversário é o dia em que o NPC passa a existir no save (a data é registrada
    /// pela narrativa no momento do desbloqueio e persistida por save).
    /// </summary>
    OnUnlock
}

public sealed class NPCIdentityData
{
    public string DisplayName { get; }
    public Gender Gender { get; }
    public bool CanBeRomanced { get; }
    public NPCBirthdayRule BirthdayRule { get; }

    /// <summary>Estação do aniversário fixo. Nulo quando a regra é <see cref="NPCBirthdayRule.OnUnlock"/>.</summary>
    public Season? BirthSeason { get; }

    /// <summary>Dia do aniversário fixo (1 a 28). Nulo quando a regra é <see cref="NPCBirthdayRule.OnUnlock"/>.</summary>
    public int? BirthDay { get; }

    public NPCIdentityData(
        string displayName,
        Gender gender,
        bool canBeRomanced = false,
        NPCBirthdayRule birthdayRule = NPCBirthdayRule.Fixed,
        Season? birthSeason = null,
        int? birthDay = null)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("O nome de exibição do NPC não pode ser vazio.", nameof(displayName));

        if (birthdayRule == NPCBirthdayRule.Fixed)
        {
            if (birthSeason == null || birthDay == null || birthDay < 1 || birthDay > 28)
                throw new ArgumentException("Aniversário fixo exige estação e dia entre 1 e 28.", nameof(birthDay));
        }
        else if (birthSeason != null || birthDay != null)
        {
            throw new ArgumentException("Aniversário definido no desbloqueio não aceita data fixa.", nameof(birthdayRule));
        }

        this.DisplayName = displayName;
        this.Gender = gender;
        this.CanBeRomanced = canBeRomanced;
        this.BirthdayRule = birthdayRule;
        this.BirthSeason = birthSeason;
        this.BirthDay = birthDay;
    }
}
