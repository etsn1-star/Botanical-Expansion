namespace BotanicalExpansion.Abilities;

using System.Reflection;
using BotanicalExpansion.EnvironmentalEffects;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Patches visuais e de interação da Lunária.
/// A lógica de progresso e crescimento permanece em LunariaAbility;
/// o Harmony e os detalhes de desenho ficam isolados aqui.
/// </summary>
internal static class LunariaPatches
{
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
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null);

    private static string? trackedSeedId;
    private static string? trackedModId;
    private static IMonitor? monitor;
    private static Harmony? harmony;

    public static void Apply(IMonitor modMonitor, string modId, string cropSeedId)
    {
        ArgumentNullException.ThrowIfNull(modMonitor);
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("Mod ID is required.", nameof(modId));
        if (string.IsNullOrWhiteSpace(cropSeedId))
            throw new ArgumentException("Crop seed ID is required.", nameof(cropSeedId));

        if (harmony != null)
            return;

        monitor = modMonitor;
        trackedModId = modId;
        trackedSeedId = cropSeedId;

        var cropDraw = AccessTools.Method(
            typeof(Crop),
            nameof(Crop.draw),
            new[]
            {
                typeof(SpriteBatch),
                typeof(Vector2),
                typeof(Color),
                typeof(float)
            });

        var hoeDirtUse = AccessTools.Method(
            typeof(HoeDirt),
            nameof(HoeDirt.performUseAction),
            new[] { typeof(Vector2) });

        if (cropDraw == null || hoeDirtUse == null)
        {
            modMonitor.Log(
                "Não foi possível localizar todos os métodos Harmony da Lunária. " +
                "Os patches visuais/interativos não serão aplicados.",
                LogLevel.Error);
            return;
        }

        try
        {
            var patcher = new Harmony($"{modId}.Lunaria");
            patcher.Patch(
                original: cropDraw,
                prefix: new HarmonyMethod(
                    typeof(LunariaPatches),
                    nameof(Crop_Draw_Prefix)),
                postfix: new HarmonyMethod(
                    typeof(LunariaPatches),
                    nameof(Crop_Draw_Postfix)));

            patcher.Patch(
                original: hoeDirtUse,
                prefix: new HarmonyMethod(
                    typeof(LunariaPatches),
                    nameof(HoeDirt_PerformUseAction_Prefix)));

            harmony = patcher;
        }
        catch (Exception ex)
        {
            modMonitor.Log(
                $"Falha ao aplicar patches da Lunária: {ex}",
                LogLevel.Error);
        }
    }

    private static bool IsNightActive(Crop crop, GameLocation location, Vector2 tile)
    {
        return EnvironmentalEffectManager.Instance?
            .IsNightFor(crop, location, tile)
            ?? (Game1.timeOfDay >= EnvironmentalEffectManager.NightStartTime);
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
                // Tenta obter a textura que a própria instância Crop mantém.
            }
        }

        try
        {
            if (TextureProp?.GetValue(crop) is Texture2D propertyTexture)
                return propertyTexture;

            if (TextureField?.GetValue(crop) is Texture2D fieldTexture)
                return fieldTexture;

            if (GetTextureMethod?.Invoke(crop, null) is Texture2D methodTexture)
                return methodTexture;
        }
        catch (Exception ex)
        {
            monitor?.Log(
                $"Não foi possível obter a textura da Lunária: {ex.Message}",
                LogLevel.Trace);
            return null;
        }

        return null;
    }

    private static Rectangle ClampSourceRect(Rectangle rect, Texture2D texture)
    {
        int width = Math.Clamp(rect.Width, 1, texture.Width);
        int height = Math.Clamp(rect.Height, 1, texture.Height);
        int x = Math.Clamp(rect.X, 0, Math.Max(0, texture.Width - width));
        int y = Math.Clamp(rect.Y, 0, Math.Max(0, texture.Height - height));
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
        if (texture == null || texture.Width <= 0 || texture.Height <= 0)
            return;

        GameLocation? location = Game1.currentLocation;
        if (location == null)
            return;

        bool isNight = IsNightActive(__instance, location, tileLocation);
        Rectangle rect = ClampSourceRect(__instance.sourceRect, texture);

        if (!isNight && texture.Height >= RowHeight * 2 && rect.Y < RowHeight)
        {
            rect.Y = Math.Clamp(
                rect.Y + RowHeight,
                0,
                texture.Height - rect.Height);
        }

        __instance.sourceRect = rect;
    }

    private static void Crop_Draw_Postfix(Crop __instance, Rectangle __state)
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

        GameLocation? location = __instance.Location ?? Game1.currentLocation;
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
