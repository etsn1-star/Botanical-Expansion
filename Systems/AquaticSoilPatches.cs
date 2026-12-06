namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Categories;
using BotanicalExpansion.Plants;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Patches relacionados ao solo aquático:
/// - oculta a terra do HoeDirt criado sobre água;
/// - usa a regra de plantio aquático para o indicador nativo verde/vermelho das sementes Aquatic.
/// </summary>
internal static class AquaticSoilPatches
{
    private static PlantManager? plantManager;

    public static void Apply(string modId, IMonitor monitor, PlantManager plantManager)
    {
        AquaticSoilPatches.plantManager = plantManager;

        try
        {
            Harmony harmony = new Harmony(modId);

            var drawSoil = AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.draw), new[] { typeof(SpriteBatch) });
            if (drawSoil == null)
            {
                monitor.Log("[AquaticSoil] HoeDirt.draw(SpriteBatch) não encontrado; a terra ficará visível sobre a água.", LogLevel.Warn);
            }
            else
            {
                harmony.Patch(drawSoil, prefix: new HarmonyMethod(typeof(AquaticSoilPatches), nameof(DrawSoilPrefix)));
            }

            // Stardew desenha o quadrado verde/vermelho em Object.drawPlacementBounds.
            // Interceptamos somente sementes registradas como Aquatic e mantemos os mesmos sprites
            // e parâmetros visuais usados pelo método original do jogo.
            var drawPlacementBounds = AccessTools.Method(
                typeof(StardewValley.Object),
                nameof(StardewValley.Object.drawPlacementBounds),
                new[] { typeof(SpriteBatch), typeof(GameLocation) }
            );

            if (drawPlacementBounds == null)
            {
                monitor.Log("[AquaticSoil] Object.drawPlacementBounds(SpriteBatch, GameLocation) não encontrado; a prévia das sementes Aquatic ficará usando a regra padrão.", LogLevel.Warn);
            }
            else
            {
                harmony.Patch(
                    drawPlacementBounds,
                    prefix: new HarmonyMethod(typeof(AquaticSoilPatches), nameof(DrawPlacementBoundsPrefix))
                );
            }
        }
        catch (Exception ex)
        {
            monitor.Log($"[AquaticSoil] Falha ao aplicar os patches: {ex}", LogLevel.Error);
        }
    }

    private static bool DrawSoilPrefix(HoeDirt __instance, SpriteBatch __0)
    {
        if (!AquaticSoilManager.IsAquaticSoil(__instance))
            return true; // solo comum: desenho original

        // Solo aquático: não desenha a terra, apenas a planta.
        __instance.crop?.draw(__0, __instance.Tile, Color.White, 0f);
        return false;
    }

    private static bool DrawPlacementBoundsPrefix(
        StardewValley.Object __instance,
        SpriteBatch __0,
        GameLocation __1
    )
    {
        PlantManager? manager = AquaticSoilPatches.plantManager;
        if (manager == null
            || __instance.Category != -74
            || !manager.TryGetPlant(__instance.ItemId, out BotanicalPlant? plant)
            || plant == null
            || plant.Category != PlantCategory.Aquatic)
        {
            // Todas as sementes e objetos não aquáticos continuam usando o código vanilla.
            return true;
        }

        // Mesmo tile-alvo usado pelo clique de plantio (AquaticSoilManager.GetTargetTile).
        Vector2 tile = AquaticSoilManager.GetTargetTile();
        bool canPlant = AquaticSoilManager.CanPlantAquaticAt(__1, tile, plant);

        // Reutiliza o indicador original: retângulo verde (194,388) ou vermelho (210,388).
        __0.Draw(
            Game1.mouseCursors,
            new Vector2(tile.X * Game1.tileSize - Game1.viewport.X, tile.Y * Game1.tileSize - Game1.viewport.Y),
            new Rectangle(canPlant ? 194 : 210, 388, 16, 16),
            Color.White,
            0f,
            Vector2.Zero,
            4f,
            SpriteEffects.None,
            0.01f
        );

        // Não executa a validação genérica de objetos: ela não conhece o solo aquático.
        return false;
    }
}
