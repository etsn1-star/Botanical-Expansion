namespace BotanicalExpansion.Abilities;

using System.Globalization;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>Responsabilidade visual exclusiva da Xadrezal: desenhar o fruto sorteado na planta madura.</summary>
internal static class XadrezalPatches
{
    private const int FrameWidth = 16;
    private const int FrameHeight = 32;
    private const int FrameCount = 6;
    // Colunas de Xadrezal_planta.png reaproveitadas durante a rebrota.
    private const int RegrowBudColumn = 5;
    private const int RegrowRipeningColumn = 6;

    private static string? seedId;
    private static string? matureTextureAssetName;
    private static IMonitor? monitor;
    private static Texture2D? matureTexture;
    private static bool textureLoadFailed;
    private static string? growthTextureAssetName;

    public static void Apply(
        IMonitor modMonitor,
        string modId,
        string cropSeedId,
        string textureName)
    {
        monitor = modMonitor;
        seedId = cropSeedId;
        matureTextureAssetName = $"{modId}/{textureName}";
        growthTextureAssetName = $"{modId}/Xadrezal_planta";

        var target = AccessTools.Method(
            typeof(Crop),
            nameof(Crop.draw),
            new[]
            {
                typeof(SpriteBatch),
                typeof(Vector2),
                typeof(Color),
                typeof(float)
            });

        if (target == null)
        {
            modMonitor.Log(
                "Não foi possível localizar Crop.draw(SpriteBatch, Vector2, Color, float). A aparência variável da Xadrezal ficará desativada.",
                LogLevel.Error);
            return;
        }

        var harmony = new Harmony($"{modId}.Xadrezal");
        harmony.Patch(
            original: target,
            prefix: new HarmonyMethod(
                typeof(XadrezalPatches),
                nameof(Crop_Draw_Prefix)));
    }

    /// <summary>
    /// Substitui o desenho da Xadrezal na fase final: peça pronta ou rebrota. O desenho
    /// vanilla usaria a coluna 7 na rebrota, que está vazia em Xadrezal_planta.png.
    /// </summary>
    private static bool Crop_Draw_Prefix(
        Crop __instance,
        SpriteBatch b,
        Vector2 tileLocation,
        Color toTint,
        float rotation)
    {
        try
        {
            return Crop_Draw_PrefixCore(
                __instance,
                b,
                tileLocation,
                toTint,
                rotation);
        }
        catch (Exception ex)
        {
            monitor?.Log(
                $"Erro ao desenhar a Xadrezal; o jogo usará o desenho padrão da cultura: {ex.Message}",
                LogLevel.Error);
            return true;
        }
    }

    private static bool Crop_Draw_PrefixCore(
        Crop __instance,
        SpriteBatch b,
        Vector2 tileLocation,
        Color toTint,
        float rotation)
    {
        if (seedId == null
            || __instance.netSeedIndex.Value != seedId
            || __instance.dead.Value
            || !XadrezalAbility.IsRipeStage(__instance))
        {
            return true;
        }

        Texture2D? texture;
        int frame;

        if (XadrezalAbility.IsHarvestReady(__instance))
        {
            if (!__instance.modData.TryGetValue(
                    XadrezalAbility.MatureFrameKey,
                    out string? rawFrame)
                || !int.TryParse(rawFrame, NumberStyles.Integer, CultureInfo.InvariantCulture, out frame)
                || frame < 0
                || frame >= FrameCount)
            {
                return true;
            }

            texture = GetMatureTexture();
        }
        else
        {
            // No último dia da rebrota o botão já aparece "quase maduro".
            frame = __instance.dayOfCurrentPhase.Value > 1
                ? RegrowBudColumn
                : RegrowRipeningColumn;

            // O próprio content manager mantém o asset em cache.
            texture = Game1.content.Load<Texture2D>(growthTextureAssetName!);
        }

        if (texture == null
            || texture.Width < FrameWidth * (frame + 1)
            || texture.Height < FrameHeight)
        {
            return true;
        }

        // Crop.draw atualiza esses valores antes de desenhar. Como este prefixo
        // substitui o método vanilla, precisamos atualizar a posição explicitamente.
        __instance.updateDrawMath(tileLocation);

        Rectangle sourceRect = new(
            frame * FrameWidth,
            0,
            FrameWidth,
            FrameHeight);

        Vector2 position = Game1.GlobalToLocal(
            Game1.viewport,
            __instance.drawPosition);

        SpriteEffects effects = __instance.flip.Value
            ? SpriteEffects.FlipHorizontally
            : SpriteEffects.None;

        b.Draw(
            texture,
            position,
            sourceRect,
            toTint,
            rotation,
            new Vector2(8f, 24f),
            4f,
            effects,
            __instance.layerDepth);

        // Não executa Crop.draw para não desenhar por cima a textura genérica da cultura.
        return false;
    }

    private static Texture2D? GetMatureTexture()
    {
        if (matureTexture != null)
            return matureTexture;

        if (textureLoadFailed || string.IsNullOrWhiteSpace(matureTextureAssetName))
            return null;

        try
        {
            matureTexture = Game1.content.Load<Texture2D>(matureTextureAssetName);
            return matureTexture;
        }
        catch (Exception ex)
        {
            textureLoadFailed = true;
            monitor?.Log(
                $"Não foi possível carregar o spritesheet maduro da Xadrezal '{matureTextureAssetName}': {ex.Message}",
                LogLevel.Error);
            return null;
        }
    }
}
