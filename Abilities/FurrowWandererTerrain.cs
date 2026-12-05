
namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Systems;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using xTile.Layers;

/// <summary>
/// Situação de um tile do ponto de vista da Peregrina do Sulco.
/// </summary>
internal enum TileStatus
{
    /// <summary>Tile caminhável, sem necessidade de preparação.</summary>
    Free,

    /// <summary>Terra arada vazia: pode ser regada e atravessada.</summary>
    HoeDirt,

    /// <summary>Mato removível.</summary>
    Weeds,

    /// <summary>Pedra pequena quebrável.</summary>
    Stone,

    /// <summary>Galho pequeno removível.</summary>
    Twig,

    /// <summary>Grama removível.</summary>
    Grass,

    /// <summary>Terreno limpo que pode ser arado.</summary>
    Tillable,

    /// <summary>Obstáculo intransponível ou protegido.</summary>
    Blocked
}

/// <summary>
/// Concentra toda a interação da Peregrina com o terreno.
/// Não modifica plantações, objetos do jogador ou obstáculos grandes.
/// </summary>
internal static class FurrowWandererTerrain
{
    private static readonly HashSet<string> PlainStoneIds = new()
    {
        "343",
        "450"
    };

    private static readonly HashSet<string> TwigIds = new()
    {
        "294",
        "295"
    };

    private static Pickaxe? pickaxe;
    private static Axe? axe;

    /// <summary>
    /// Inspeciona um tile e determina o que a Peregrina pode fazer nele.
    /// </summary>
    public static TileStatus Inspect(GameLocation location, Vector2 tile)
    {
        int x = (int)tile.X;
        int y = (int)tile.Y;

        // Limites do mapa.
        if (!location.isTileOnMap(tile))
            return TileStatus.Blocked;

        // Construções.
        foreach (Building building in location.buildings)
        {
            if (x >= building.tileX.Value
                && x < building.tileX.Value + building.tilesWide.Value
                && y >= building.tileY.Value
                && y < building.tileY.Value + building.tilesHigh.Value)
            {
                return TileStatus.Blocked;
            }
        }

        // Estruturas fixas do mapa.
        Layer? buildingsLayer = location.map?.GetLayer("Buildings");

        if (buildingsLayer != null
            && x >= 0
            && y >= 0
            && x < buildingsLayer.LayerWidth
            && y < buildingsLayer.LayerHeight
            && buildingsLayer.Tiles[x, y] != null)
        {
            return TileStatus.Blocked;
        }

        // Arbustos e outras feições grandes.
        Rectangle tileArea = new(
            x * 64 + 8,
            y * 64 + 8,
            48,
            48
        );

        foreach (LargeTerrainFeature feature in location.largeTerrainFeatures)
        {
            if (feature.getBoundingBox().Intersects(tileArea))
                return TileStatus.Blocked;
        }

        // Pedregulhos, troncos grandes e outros ResourceClumps.
        foreach (ResourceClump clump in location.resourceClumps)
        {
            if (clump.occupiesTile(x, y))
                return TileStatus.Blocked;
        }

        // Objetos existentes no tile.
        if (location.objects.TryGetValue(tile, out StardewValley.Object? obj))
        {
            // Somente objetos gerados pelo próprio jogo podem ser removidos.
            // Objetos colocados pelo jogador são preservados.
            if (!obj.isSpawnedObject.Value)
                return TileStatus.Blocked;

            if (obj.IsWeeds())
                return TileStatus.Weeds;

            if (obj.IsBreakableStone() && PlainStoneIds.Contains(obj.ItemId))
                return TileStatus.Stone;

            if (obj.IsTwig() || TwigIds.Contains(obj.ItemId))
                return TileStatus.Twig;

            return TileStatus.Blocked;
        }

        // Feições do terreno.
        if (location.terrainFeatures.TryGetValue(
            tile,
            out TerrainFeature? terrain))
        {
            if (terrain is HoeDirt dirt)
            {
                // Qualquer cultivo existente é protegido.
                if (dirt.crop != null)
                    return TileStatus.Blocked;

                // A Peregrina não deve percorrer nem replantar sobre o solo reservado às plantas Aquatic.
                if (AquaticSoilManager.IsAquaticSoil(dirt))
                    return TileStatus.Blocked;

                return TileStatus.HoeDirt;
            }

            if (terrain is Grass)
                return TileStatus.Grass;

            // Árvores, troncos e demais feições são protegidos.
            return TileStatus.Blocked;
        }

        // Terreno limpo e arável.
        if (location.doesTileHaveProperty(x, y, "Diggable", "Back") != null)
            return TileStatus.Tillable;

        // Terreno não arável, mas caminhável.
        bool passable = location.isTilePassable(
            new xTile.Dimensions.Location(x, y),
            Game1.viewport
        );

        return passable
            ? TileStatus.Free
            : TileStatus.Blocked;
    }

    /// <summary>
    /// Remove exclusivamente obstáculos pequenos e permitidos.
    /// Retorna true quando a operação efetivamente removeu o obstáculo.
    /// </summary>
    public static bool ClearObstacle(GameLocation location, Vector2 tile)
    {
        TileStatus status = Inspect(location, tile);

        if (status == TileStatus.Grass)
        {
            location.terrainFeatures.Remove(tile);
            location.playSound("cut");

            return Inspect(location, tile) != TileStatus.Grass;
        }

        Vector2 pixel = tile * 64f + new Vector2(32f, 32f);

        if (status == TileStatus.Twig)
        {
            axe ??= new Axe();

            axe.DoFunction(
                location,
                (int)pixel.X,
                (int)pixel.Y,
                0,
                Game1.player
            );
        }
        else if (status == TileStatus.Weeds || status == TileStatus.Stone)
        {
            pickaxe ??= new Pickaxe();

            pickaxe.DoFunction(
                location,
                (int)pixel.X,
                (int)pixel.Y,
                0,
                Game1.player
            );
        }
        else
        {
            return false;
        }

        TileStatus after = Inspect(location, tile);

        return after != status;
    }

    /// <summary>
    /// Ara e rega um terreno arável.
    /// </summary>
    public static bool TillAndWater(GameLocation location, Vector2 tile)
    {
        if (Inspect(location, tile) != TileStatus.Tillable)
            return false;

        location.makeHoeDirt(tile);

        return WaterHoeDirt(location, tile);
    }

    /// <summary>
    /// Rega uma terra já arada e vazia.
    /// </summary>
    public static bool WaterHoeDirt(GameLocation location, Vector2 tile)
    {
        if (!location.terrainFeatures.TryGetValue(
            tile,
            out TerrainFeature? terrain))
        {
            return false;
        }

        if (terrain is not HoeDirt dirt || dirt.crop != null)
            return false;

        dirt.state.Value = HoeDirt.watered;

        return true;
    }
}
