namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.EnvironmentalEffects;
using BotanicalExpansion.Plants;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Desenha a planta madura do Lótus-Lunar por camadas independentes:
/// caule-base (coluna 6 do spritesheet) + baga + flor, ou os quatro quadros de rebrota.
///
/// O desenho vanilla é substituído (prefixo) somente para o lótus vivo na fase madura. O quadro
/// vanilla da coluna 7 (usado pelo jogo depois da colheita) não é mais mostrado, e o estado
/// visual passa a depender de baga/flor separadamente.
/// </summary>
internal static class LunarLotusPatches
{
    private const int BaseMatureColumn = 6;
    private const int FruitFrame = 0;
    private const int ClosedFlowerFrame = 1;
    private const int OpenFlowerFirstFrame = 2;

    private static string? modId;
    private static IMonitor? monitor;
    private static int regrowDays = 4;
    private static Harmony? harmony;

    private static Texture2D? plantTexture;
    private static Texture2D? layerTexture;
    private static Texture2D? regrowTexture;
    private static bool texturesFailed;

    public static void Apply(IMonitor modMonitor, string assetModId, int regrow)
    {
        if (harmony != null)
            return;

        modId = assetModId;
        monitor = modMonitor;
        regrowDays = regrow;

        try
        {
            var original = AccessTools.Method(
                typeof(Crop),
                nameof(Crop.draw),
                new[] { typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float) }
            );

            if (original == null)
            {
                monitor.Log(
                    "[LunarLotus] Crop.draw não foi encontrado; a baga, a flor e a rebrota não serão desenhadas.",
                    LogLevel.Warn
                );
                return;
            }

            harmony = new Harmony($"{modId}.LunarLotus");
            harmony.Patch(
                original,
                prefix: new HarmonyMethod(typeof(LunarLotusPatches), nameof(DrawPrefix))
            );
        }
        catch (Exception ex)
        {
            harmony = null;
            monitor.Log($"[LunarLotus] Falha ao aplicar o patch visual: {ex}", LogLevel.Error);
        }
    }

    /// <returns>false quando o desenho vanilla deve ser pulado.</returns>
    private static bool DrawPrefix(Crop __instance, SpriteBatch __0, Vector2 __1, Color __2, float __3)
    {
        try
        {
            return DrawPrefixCore(__instance, __0, __1, __2, __3);
        }
        catch (Exception ex)
        {
            monitor?.Log($"[LunarLotus] Erro ao desenhar; usando o desenho padrão: {ex.Message}", LogLevel.Error);
            return true;
        }
    }

    private static bool DrawPrefixCore(Crop __instance, SpriteBatch __0, Vector2 __1, Color __2, float __3)
    {
        if (__instance.netSeedIndex.Value != LunarLotus.SeedItemId
            || __instance.dead.Value
            || !LunarLotusAbility.IsRipeStage(__instance))
        {
            return true; // fases de crescimento e planta morta: desenho vanilla
        }

        if (!LoadTextures())
            return true; // sem texturas: mantém o desenho vanilla em vez de sumir com a planta

        // Garante drawPosition/layerDepth atualizados para este tile antes de desenhar.
        __instance.updateDrawMath(__1);

        Vector2 position = Game1.GlobalToLocal(Game1.viewport, __instance.drawPosition);
        SpriteEffects effects = __instance.flip.Value
            ? SpriteEffects.FlipHorizontally
            : SpriteEffects.None;
        float depth = __instance.layerDepth;

        if (LunarLotusAbility.IsRegrowing(__instance))
        {
            // Rebrota: um quadro de caule por dia; baga e flor ainda não existem.
            int stage = LunarLotusAbility.GetRegrowStage(__instance, regrowDays);
            DrawFrame(__0, regrowTexture!, stage, position, __2, __3, depth, effects);
            return false;
        }

        // Planta madura: caule-base + baga (independente) + flor (independente).
        DrawFrame(__0, plantTexture!, BaseMatureColumn, position, __2, __3, depth, effects);

        if (LunarLotusAbility.IsFruitAvailable(__instance))
            DrawFrame(__0, layerTexture!, FruitFrame, position, __2, __3, depth, effects);

        if (LunarLotusAbility.IsFlowerPresent(__instance))
        {
            if (!LunarLotusAbility.IsNightAt(__instance, Game1.currentLocation, __1))
            {
                // Durante o dia (fora do luar) a flor permanece fechada.
                DrawFrame(__0, layerTexture!, ClosedFlowerFrame, position, __2, __3, depth, effects);
            }
            else
            {
                // A flor aberta alterna entre as duas células de animação a cada 500 ms.
                int frame = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 500.0
                    + __1.X * 13 + __1.Y * 7) % 2;
                DrawFrame(__0, layerTexture!, OpenFlowerFirstFrame + frame, position, __2, __3, depth, effects);
            }
        }

        return false;
    }

    private static void DrawFrame(
        SpriteBatch batch,
        Texture2D texture,
        int frame,
        Vector2 position,
        Color tint,
        float rotation,
        float layerDepth,
        SpriteEffects effects)
    {
        batch.Draw(
            texture,
            position,
            new Rectangle(frame * 16, 0, 16, 32),
            tint,
            rotation,
            new Vector2(8f, 24f),
            4f,
            effects,
            layerDepth
        );
    }

    private static bool LoadTextures()
    {
        if (plantTexture != null && layerTexture != null && regrowTexture != null)
            return true;

        if (texturesFailed)
            return false;

        try
        {
            if (string.IsNullOrWhiteSpace(modId))
                return false;

            plantTexture ??= Game1.content.Load<Texture2D>($"{modId}/LunarLotus_planta");
            layerTexture ??= Game1.content.Load<Texture2D>($"{modId}/LunarLotus_camadas");
            regrowTexture ??= Game1.content.Load<Texture2D>($"{modId}/LunarLotus_rebrota");
            return true;
        }
        catch (Exception ex)
        {
            texturesFailed = true;
            monitor?.Log($"[LunarLotus] Não foi possível carregar as texturas do Lótus-Lunar: {ex.Message}", LogLevel.Error);
            return false;
        }
    }
}
