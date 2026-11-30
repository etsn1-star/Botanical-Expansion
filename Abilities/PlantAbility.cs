namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

public abstract class PlantAbility
{


    /// <summary>
    /// Retorna os tiles ao redor de um centro dentro de um raio (ex.: radius = 1 gera uma área 3x3).
    /// Por padrão, exclui o próprio tile central.
    /// </summary>
    protected IEnumerable<Vector2> GetSurroundingTiles(Vector2 center, int radius = 1, bool includeCenter = false)
    {
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (!includeCenter && dx == 0 && dy == 0)
                    continue;

                yield return new Vector2(center.X + dx, center.Y + dy);
            }
        }
    }

    /// <summary>
    /// Tenta obter o HoeDirt de um tile específico em uma localização.
    /// </summary>
    protected bool TryGetHoeDirt(GameLocation location, Vector2 tile, out HoeDirt? dirt)
    {
        dirt = null;
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) && feature is HoeDirt hoeDirt)
        {
            dirt = hoeDirt;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Verifica se o tile contém uma plantação ativa (não nula e não morta).
    /// </summary>
    protected bool HasActiveCrop(GameLocation location, Vector2 tile, out HoeDirt? dirt, out Crop? crop)
    {
        crop = null;
        if (this.TryGetHoeDirt(location, tile, out dirt) && dirt?.crop != null && !dirt.crop.dead.Value)
        {
            crop = dirt.crop;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Executa a habilidade quando o dia começa na posição onde esta planta está plantada.
    /// </summary>
    public abstract void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop);
    public virtual void OnUpdateTicked(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
{
}
}


