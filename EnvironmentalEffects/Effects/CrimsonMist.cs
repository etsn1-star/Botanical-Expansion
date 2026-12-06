
namespace BotanicalExpansion.EnvironmentalEffects.Effects;

using BotanicalExpansion.EnvironmentalEffects.Rendering;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

public class CrimsonMist
{
    private const string MistCounterKey =
        "BotanicalExpansion.MandrakeMistCounter";

    private const int EmissionInterval = 18;

    private readonly CrimsonMistRenderer renderer;

    public CrimsonMist(CrimsonMistRenderer renderer)
    {
        this.renderer = renderer;
    }

    public void Update(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        if (crop.currentPhase.Value < crop.phaseDays.Count - 1)
        {
            dirt.modData.Remove(MistCounterKey);
            return;
        }

        int counter = 0;

        if (dirt.modData.TryGetValue(MistCounterKey, out string? value))
            int.TryParse(value, out counter);

        counter++;

        if (counter < EmissionInterval)
        {
            dirt.modData[MistCounterKey] = counter.ToString();
            return;
        }

        dirt.modData.Remove(MistCounterKey);

        foreach (Vector2 neighborTile in this.GetSurroundingTiles(tile))
        {
            this.renderer.Spawn(location, neighborTile);
        }
    }

    private IEnumerable<Vector2> GetSurroundingTiles(Vector2 center)
    {
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                yield return center + new Vector2(dx, dy);
            }
        }
    }
}
