
namespace BotanicalExpansion.Abilities;

using System.Globalization;
using System.Reflection;
using BotanicalExpansion.EnvironmentalEffects;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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

    private const int RowHeight = 32;

    private static readonly PropertyInfo? TextureProp =
        typeof(Crop).GetProperty(
            "Texture",
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic);

    private static readonly FieldInfo? TextureField =
        typeof(Crop).GetField(
            "texture",
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic);

    private static readonly MethodInfo? GetTextureMethod =
        typeof(Crop).GetMethod(
            "GetTexture",
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic,
            Type.EmptyTypes);

    private static string? trackedSeedId;
    private static string? trackedModId;

    private readonly string seedId;

    public LunariaAbility(string seedId)
    {
        this.seedId = seedId
            ?? throw new ArgumentNullException(nameof(seedId));

        trackedSeedId = this.seedId;
    }

    public override void RegisterEvents(
        IModHelper helper,
        IMonitor monitor)
    {
        // O UpdateTicked é distribuído pelo EventManager.
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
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

    private void OnDayEnding(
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
        trackedSeedId = this.seedId;
        trackedModId = modId;

        var harmony = new Harmony(modId);

        harmony.Patch(
            original: AccessTools.Method(
                typeof(Crop),
                nameof(Crop.draw),
                new[]
                {
                    typeof(SpriteBatch),
                    typeof(Vector2),
                    typeof(Color),
                    typeof(float)
                }),
            prefix: new HarmonyMethod(
                typeof(LunariaAbility),
                nameof(Crop_Draw_Prefix)),
            postfix: new HarmonyMethod(
                typeof(LunariaAbility),
                nameof(Crop_Draw_Postfix)));

        harmony.Patch(
            original: AccessTools.Method(
                typeof(HoeDirt),
                nameof(HoeDirt.performUseAction),
                new[] { typeof(Vector2) }),
            prefix: new HarmonyMethod(
                typeof(LunariaAbility),
                nameof(HoeDirt_PerformUseAction_Prefix)));
    }

    private static bool IsNightActive(
        Crop crop,
        GameLocation location,
        Vector2 tile)
    {
        return EnvironmentalEffectManager.Instance?
            .IsNightFor(crop, location, tile)
            ?? (Game1.timeOfDay >=
                EnvironmentalEffectManager.NightStartTime);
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

    private static Texture2D? TryGetCropTexture(Crop crop)
    {
        if (!string.IsNullOrWhiteSpace(trackedModId))
        {
            try
            {
                return Game1.content.Load<Texture2D>(
                    $"{trackedModId}/Lunaria_planta");
            }
            catch
            {
                // Continua tentando obter a textura da instância.
            }
        }

        try
        {
            if (TextureProp?.GetValue(crop) is Texture2D propTex)
                return propTex;

            if (TextureField?.GetValue(crop) is Texture2D fieldTex)
                return fieldTex;

            if (GetTextureMethod?.Invoke(crop, null) is Texture2D methodTex)
                return methodTex;
        }
        catch
        {
            return null;
        }

        return null;
    }

    private static Rectangle ClampSourceRect(
        Rectangle rect,
        Texture2D texture)
    {
        int width = Math.Clamp(
            rect.Width,
            1,
            texture.Width);

        int height = Math.Clamp(
            rect.Height,
            1,
            texture.Height);

        int x = Math.Clamp(
            rect.X,
            0,
            Math.Max(0, texture.Width - width));

        int y = Math.Clamp(
            rect.Y,
            0,
            Math.Max(0, texture.Height - height));

        return new Rectangle(x, y, width, height);
    }

    private static void Crop_Draw_Prefix(
        Crop __instance,
        Vector2 tileLocation,
        out Rectangle __state)
    {
        __state = __instance.sourceRect;

        if (trackedSeedId == null
            || __instance.netSeedIndex.Value != trackedSeedId)
        {
            return;
        }

        Texture2D? texture = TryGetCropTexture(__instance);

        if (texture == null
            || texture.Width <= 0
            || texture.Height <= 0)
        {
            return;
        }

        GameLocation? location = Game1.currentLocation;

        if (location == null)
            return;

        bool isNight = IsNightActive(
            __instance,
            location,
            tileLocation);

        Rectangle rect = ClampSourceRect(
            __instance.sourceRect,
            texture);

        if (!isNight
            && texture.Height >= RowHeight * 2
            && rect.Y < RowHeight)
        {
            rect.Y = Math.Clamp(
                rect.Y + RowHeight,
                0,
                texture.Height - rect.Height);
        }

        __instance.sourceRect = rect;
    }

    private static void Crop_Draw_Postfix(
        Crop __instance,
        Rectangle __state)
    {
        if (trackedSeedId == null
            || __instance.netSeedIndex.Value != trackedSeedId)
        {
            return;
        }

        __instance.sourceRect = __state;
    }

    private static bool HoeDirt_PerformUseAction_Prefix(
        HoeDirt __instance,
        Vector2 tileLocation)
    {
        Crop? crop = __instance.crop;

        if (crop == null
            || crop.dead.Value
            || trackedSeedId == null
            || crop.netSeedIndex.Value != trackedSeedId)
        {
            return true;
        }

        if (!crop.forageCrop.Value
            && crop.currentPhase.Value < crop.phaseDays.Count - 1)
        {
            return true;
        }

        GameLocation location =
            __instance.Location ?? Game1.currentLocation;

        if (location == null)
            return true;

        if (!IsNightActive(crop, location, tileLocation))
        {
            Game1.addHUDMessage(
                new HUDMessage(
                    "A Lunária permanece fechada sob a luz do dia.",
                    HUDMessage.error_type));

            return false;
        }

        return true;
    }
}
