
namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.EnvironmentalEffects.Effects;
using BotanicalExpansion.EnvironmentalEffects.Rendering;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

public class DestructiveAura : PlantAbility
{
    private readonly string mandrakeSeedId;
    private readonly CrimsonMist crimsonMist;

    public DestructiveAura(string mandrakeSeedId)
    {
        this.mandrakeSeedId = mandrakeSeedId;

        this.crimsonMist = new CrimsonMist(
            new CrimsonMistRenderer()
        );
    }

    public override void OnDayStarted(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        if (crop.currentPhase.Value < crop.phaseDays.Count - 1)
            return;

        bool destroyedAny = false;

        foreach (Vector2 neighborTile in this.GetSurroundingTiles(
            tile, radius: 1, includeCenter: false))
        {
            if (!this.HasActiveCrop(
                location, neighborTile, out _, out Crop? neighborCrop))
                continue;

            if (neighborCrop!.netSeedIndex.Value == this.mandrakeSeedId)
                continue;

            neighborCrop.Kill();
            destroyedAny = true;
        }

        if (destroyedAny)
            location.playSound("cut");
    }

    public override void OnUpdateTicked(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        this.crimsonMist.Update(location, tile, dirt, crop);
    }
}
