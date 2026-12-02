namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using xTile.Layers;

/// <summary>Situação de um tile do ponto de vista da Peregrina do Sulco.</summary>
internal enum TileStatus
{
    /// <summary>Terra arada vazia: pode ser pisada.</summary>
    Free,
    /// <summary>Mato removível.</summary>
    Weeds,
    /// <summary>Pedra comum quebrável.</summary>
    Stone,
    /// <summary>Terreno limpo que pode ser arado.</summary>
    Tillable,
    /// <summary>Qualquer outra coisa: não pisar, não modificar.</summary>
    Blocked
}

/// <summary>
/// Consulta e modifica o mundo para a Peregrina do Sulco. Concentra TODA a interação com o ambiente
/// (colisões, pedras, matos, aragem), mantendo a habilidade limitada ao fluxo de decisão.
/// Regra geral: na dúvida, o tile é Blocked e nada é alterado.
/// </summary>
internal static class FurrowWandererTerrain
{
    // Pedras comuns de fazenda. Minérios e nós que exigem ferramentas melhores são tratados como obstáculo.
    private static readonly HashSet<string> PlainStoneIds = new() { "343", "450" };

    private static Pickaxe? pickaxe;

    public static TileStatus Inspect(GameLocation location, Vector2 tile)
    {
        int x = (int)tile.X;
        int y = (int)tile.Y;

        // Limites do mapa
        if (!location.isTileOnMap(tile))
            return TileStatus.Blocked;

        // Construções (inclui a casa da fazenda)
        foreach (Building building in location.buildings)
        {
            if (x >= building.tileX.Value && x < building.tileX.Value + building.tilesWide.Value
                && y >= building.tileY.Value && y < building.tileY.Value + building.tilesHigh.Value)
                return TileStatus.Blocked;
        }

        // Camada "Buildings" do mapa (paredes, casa desenhada no mapa, cercas fixas etc.)
        Layer? buildingsLayer = location.map?.GetLayer("Buildings");
        if (buildingsLayer != null
            && x >= 0 && y >= 0 && x < buildingsLayer.LayerWidth && y < buildingsLayer.LayerHeight
            && buildingsLayer.Tiles[x, y] != null)
            return TileStatus.Blocked;

        // Arbustos e outras feições grandes
        Rectangle tileArea = new Rectangle(x * 64 + 8, y * 64 + 8, 48, 48);
        foreach (LargeTerrainFeature feature in location.largeTerrainFeatures)
        {
            if (feature.getBoundingBox().Intersects(tileArea))
                return TileStatus.Blocked;
        }

        // Troncos, pedregulhos e meteoritos grandes
        foreach (ResourceClump clump in location.resourceClumps)
        {
            if (clump.occupiesTile(x, y))
                return TileStatus.Blocked;
        }

        // Objetos: só matos e pedras comuns são removíveis; todo o resto (inclusive o que o jogador colocou) é obstáculo
        if (location.objects.TryGetValue(tile, out StardewValley.Object? obj))
        {
            if (obj.IsWeeds())
                return TileStatus.Weeds;

            if (obj.IsBreakableStone() && PlainStoneIds.Contains(obj.ItemId))
                return TileStatus.Stone;

            return TileStatus.Blocked;
        }

        // Feições do terreno: só terra arada SEM cultivo é aceita. Cultivos (vivos ou mortos), árvores, grama, pisos etc. bloqueiam.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? terrain))
        {
            return terrain is HoeDirt dirt && dirt.crop == null
                ? TileStatus.Free
                : TileStatus.Blocked;
        }

        // Terreno limpo: só pode ser arado se o mapa permitir (propriedade Diggable)
        return location.doesTileHaveProperty(x, y, "Diggable", "Back") != null
            ? TileStatus.Tillable
            : TileStatus.Blocked;
    }

    /// <summary>
    /// Remove mato ou quebra pedra comum usando uma picareta de verdade (Tool.DoFunction),
    /// o mesmo mecanismo que o jogo usa quando o jogador acerta o tile.
    /// </summary>
    public static void ClearObstacle(GameLocation location, Vector2 tile)
    {
        pickaxe ??= new Pickaxe();

        Vector2 pixel = (tile * 64f) + new Vector2(32f, 32f);
        pickaxe.DoFunction(location, (int)pixel.X, (int)pixel.Y, 0, Game1.player);
    }

    /// <summary>
    /// Ara o tile pelo mecanismo do jogo (makeHoeDirt, que valida "Diggable" e ocupação) e o deixa molhado.
    /// Só atua em tile que Inspect classificou como Tillable.
    /// </summary>
    public static bool TillAndWater(GameLocation location, Vector2 tile)
    {
        if (Inspect(location, tile) != TileStatus.Tillable)
            return false;

        location.makeHoeDirt(tile);

        if (!location.terrainFeatures.TryGetValue(tile, out TerrainFeature? terrain) || terrain is not HoeDirt dirt)
            return false;

        dirt.state.Value = HoeDirt.watered;
        location.playSound("hoeHit");
        return true;
    }
}
