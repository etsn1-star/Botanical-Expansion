namespace BotanicalExpansion.Abilities;

using System.Globalization;
using StardewValley;

public enum InsectivoraStage
{
    Growing = 0,
    AwaitingFeeding = 1,
    Digesting = 2,
    ReadyForEssence = 3
}

public sealed class InsectivoraState
{
    public const string StageKey = "Expedito.BotanicalExpansion_InsectivoraStage";
    public const string DigestDaysKey = "Expedito.BotanicalExpansion_InsectivoraDigestDays";
    public const int RequiredBugMeatCount = 20;
    public const int DigestionDurationDays = 3;

    public InsectivoraStage Stage { get; set; } = InsectivoraStage.Growing;
    public int DigestDaysRemaining { get; set; }

    public static InsectivoraState Load(Crop crop, bool isAdultPhase)
    {
        var state = new InsectivoraState();

        if (crop.modData.TryGetValue(StageKey, out string? rawStage)
            && Enum.TryParse(rawStage, ignoreCase: true, out InsectivoraStage parsedStage))
        {
            state.Stage = parsedStage;
        }
        else
        {
            state.Stage = isAdultPhase ? InsectivoraStage.AwaitingFeeding : InsectivoraStage.Growing;
        }

        if (crop.modData.TryGetValue(DigestDaysKey, out string? rawDays)
            && int.TryParse(rawDays, NumberStyles.Integer, CultureInfo.InvariantCulture, out int days))
        {
            state.DigestDaysRemaining = Math.Max(0, days);
        }

        if (isAdultPhase && state.Stage == InsectivoraStage.Growing)
        {
            state.Stage = InsectivoraStage.AwaitingFeeding;
        }

        return state;
    }

    public void Save(Crop crop)
    {
        crop.modData[StageKey] = this.Stage.ToString();
        crop.modData[DigestDaysKey] = this.DigestDaysRemaining.ToString(CultureInfo.InvariantCulture);
    }

    public void StartDigestion()
    {
        this.Stage = InsectivoraStage.Digesting;
        this.DigestDaysRemaining = DigestionDurationDays;
    }

    public void AdvanceDay(bool isAdultPhase)
    {
        if (!isAdultPhase)
        {
            this.Stage = InsectivoraStage.Growing;
            this.DigestDaysRemaining = 0;
            return;
        }

        if (this.Stage == InsectivoraStage.Growing)
        {
            this.Stage = InsectivoraStage.AwaitingFeeding;
            return;
        }

        if (this.Stage == InsectivoraStage.Digesting)
        {
            this.DigestDaysRemaining = Math.Max(0, this.DigestDaysRemaining - 1);
            if (this.DigestDaysRemaining == 0)
            {
                this.Stage = InsectivoraStage.ReadyForEssence;
            }
        }
    }

    public void ResetAfterEssenceCollected()
    {
        this.Stage = InsectivoraStage.AwaitingFeeding;
        this.DigestDaysRemaining = 0;
    }
}
