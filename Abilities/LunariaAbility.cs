
namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.EnvironmentalEffects;
using System.Globalization;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

public sealed class LunariaAbility : PlantAbility
{
    public const string ProgressKey =
        "Expedito.BotanicalExpansion_LunariaProgress";

    public const string LastRecordedMinuteKey =
        "Expedito.BotanicalExpansion_LunariaLastMinute";

    // 4 fases (0..3) => 3.0 de progresso total até a maturidade.
    // 1 dia sem ídolo = 480 min-jogo noturnos (18:00 às 02:00).
    // 20 dias = 9.600 min => 3.0 / 9600 = 0.0003125f.
    // 1 dia com ídolo = 1.200 min-jogo (06:00 às 02:00).
    // 8 dias completos sob ídolo.
    private const float ProgressPerPhase = 1.0f;
    private const float ProgressPerGameMinute = 0.0003125f;

    private const double DayStartMinutes = 360.0;
    private const double NightStartMinutes = 1080.0;
    private const double DayEndMinutes = 1560.0;

    private readonly string seedId;

    public LunariaAbility(string seedId)
    {
        this.seedId = seedId
            ?? throw new ArgumentNullException(nameof(seedId));

    }

    public override void OnDayStarted(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        // Caso o dia tenha virado sem passar por DayEnding,
        // contabiliza o restante do dia anterior.
        double lastMinute = GetLastRecordedMinute(crop);

        if (lastMinute < DayEndMinutes)
        {
            ApplyDarknessInterval(
                crop,
                location,
                tile,
                lastMinute,
                DayEndMinutes);
        }

        SetLastRecordedMinute(crop, DayStartMinutes);

        SyncCropPhase(crop, GetProgress(crop));
    }

    public override void OnUpdateTicked(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        ProcessCropRealTime(location, tile, crop);
    }

    private static void ProcessCropRealTime(
        GameLocation location,
        Vector2 tile,
        Crop crop)
    {
        double currentMinutes = Math.Clamp(
            GetCurrentGameMinutes(),
            DayStartMinutes,
            DayEndMinutes);

        double lastMinute = GetLastRecordedMinute(crop);

        // Se acabou de ser plantada no meio do dia,
        // inicializa o marcador no horário atual.
        if (!crop.modData.ContainsKey(LastRecordedMinuteKey))
        {
            SetLastRecordedMinute(crop, currentMinutes);
            return;
        }

        if (currentMinutes <= lastMinute)
            return;

        if (!crop.dead.Value
            && crop.currentPhase.Value < crop.phaseDays.Count - 1)
        {
            ApplyDarknessInterval(
                crop,
                location,
                tile,
                lastMinute,
                currentMinutes);
        }

        SetLastRecordedMinute(crop, currentMinutes);
    }

    public override void OnDayEnding(
        object? sender,
        DayEndingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        Utility.ForEachLocation(location =>
        {
            foreach (KeyValuePair<Vector2, TerrainFeature> pair
                in location.terrainFeatures.Pairs)
            {
                if (pair.Value is not HoeDirt dirt
                    || dirt.crop == null
                    || dirt.crop.dead.Value
                    || dirt.crop.netSeedIndex.Value != this.seedId)
                {
                    continue;
                }

                Crop crop = dirt.crop;

                double lastMinute = GetLastRecordedMinute(crop);

                if (!crop.modData.ContainsKey(LastRecordedMinuteKey))
                {
                    lastMinute = Math.Clamp(
                        GetCurrentGameMinutes(),
                        DayStartMinutes,
                        DayEndMinutes);
                }

                if (crop.currentPhase.Value < crop.phaseDays.Count - 1
                    && lastMinute < DayEndMinutes)
                {
                    ApplyDarknessInterval(
                        crop,
                        location,
                        pair.Key,
                        lastMinute,
                        DayEndMinutes);
                }

                // Marca como concluído até o fim deste dia.
                // Evita contabilização duplicada em OnDayStarted.
                SetLastRecordedMinute(crop, DayEndMinutes);
            }

            return true;
        });
    }

    private static void ApplyDarknessInterval(
        Crop crop,
        GameLocation location,
        Vector2 tile,
        double startMin,
        double endMin)
    {
        double clampedStart = Math.Clamp(
            startMin,
            DayStartMinutes,
            DayEndMinutes);

        double clampedEnd = Math.Clamp(
            endMin,
            DayStartMinutes,
            DayEndMinutes);

        if (clampedEnd <= clampedStart)
            return;

        bool hasMoonlightIdol =
            EnvironmentalEffectManager.Instance?
                .Moonlight.IsMoonlit(location, tile) ?? false;

        double darknessMinutes;

        if (hasMoonlightIdol)
        {
            // Sob o Ídolo Lunar, todo o intervalo
            // (dia e noite) conta como escuridão.
            darknessMinutes = clampedEnd - clampedStart;
        }
        else
        {
            // Sem o Ídolo Lunar, apenas a interseção
            // com o intervalo das 18:00 às 02:00 conta.
            double effectiveStart = Math.Max(
                clampedStart,
                NightStartMinutes);

            darknessMinutes = Math.Max(
                0.0,
                clampedEnd - effectiveStart);
        }

        if (darknessMinutes <= 0.0)
            return;

        float currentProgress = GetProgress(crop);

        float maxProgress =
            Math.Max(1, crop.phaseDays.Count - 1)
            * ProgressPerPhase;

        float nextProgress = Math.Min(
            maxProgress,
            currentProgress +
            (float)(darknessMinutes * ProgressPerGameMinute));

        SetProgress(crop, nextProgress);

        SyncCropPhase(crop, nextProgress);
    }

    public override void ApplyPatches(
        IModHelper helper,
        IMonitor monitor,
        string modId)
    {
        LunariaPatches.Apply(monitor, modId, this.seedId);
    }

    private static float GetProgress(Crop crop)
    {
        if (crop.modData.TryGetValue(
            ProgressKey,
            out string? raw)
            && float.TryParse(
                raw,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float value))
        {
            return Math.Max(0f, value);
        }

        return Math.Max(
            0f,
            crop.currentPhase.Value * ProgressPerPhase);
    }

    private static void SetProgress(
        Crop crop,
        float progress)
    {
        crop.modData[ProgressKey] = progress.ToString(
            "0.######",
            CultureInfo.InvariantCulture);
    }

    private static double GetLastRecordedMinute(Crop crop)
    {
        if (crop.modData.TryGetValue(
            LastRecordedMinuteKey,
            out string? raw)
            && double.TryParse(
                raw,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double value))
        {
            return value;
        }

        return DayStartMinutes;
    }

    private static void SetLastRecordedMinute(
        Crop crop,
        double minutes)
    {
        crop.modData[LastRecordedMinuteKey] = minutes.ToString(
            "0.######",
            CultureInfo.InvariantCulture);
    }

    private static void SyncCropPhase(
        Crop crop,
        float progress)
    {
        int maxPhase = Math.Max(
            0,
            crop.phaseDays.Count - 1);

        int targetPhase = Math.Clamp(
            (int)Math.Floor(progress / ProgressPerPhase),
            0,
            maxPhase);

        if (crop.currentPhase.Value != targetPhase)
        {
            crop.currentPhase.Value = targetPhase;

            crop.updateDrawMath(
                new Vector2(
                    crop.tilePosition.X,
                    crop.tilePosition.Y));
        }

        if (crop.currentPhase.Value < maxPhase
            && crop.dayOfCurrentPhase.Value <= 0)
        {
            crop.dayOfCurrentPhase.Value = 1;
        }
    }

    private static double GetCurrentGameMinutes()
    {
        int hours = Game1.timeOfDay / 100;
        int minutes = Game1.timeOfDay % 100;

        double fractionalMinute =
            Game1.gameTimeInterval / 7000.0 * 10.0;

        return (hours * 60.0)
            + minutes
            + Math.Clamp(fractionalMinute, 0.0, 10.0);
    }


}
