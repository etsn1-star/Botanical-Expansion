namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Quando a planta está madura e não foi colhida, tem chance de se espalhar
/// para uma terra arada livre ao redor (3x3), gerando no máximo uma cópia por dia.
/// O limite diário é garantido porque a habilidade roda uma única vez por planta em DayStarted;
/// nenhum estado próprio precisa ser salvo (o mundo salvo já contém os cultivos criados).
/// </summary>
public class Propagation : PlantAbility
{
    private readonly string seedId;
    private readonly IReadOnlyCollection<Season> allowedSeasons;
    private readonly double chance;

    public Propagation(string seedId, IReadOnlyCollection<Season> allowedSeasons, double chance = 0.25)
    {
        this.seedId = seedId;
        this.allowedSeasons = allowedSeasons;
        this.chance = chance;
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        if (!this.IsMature(crop))
            return;

        // Uma única rolagem por dia => no máximo uma cópia por instância
        if (Game1.random.NextDouble() >= this.chance)
            return;

        List<Vector2> candidates = this.GetSurroundingTiles(tile, radius: 1, includeCenter: false).ToList();

        // Embaralha para escolher um vizinho válido aleatório
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = Game1.random.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        foreach (Vector2 candidate in candidates)
        {
            if (this.TryPlantNewCrop(location, candidate, this.seedId, this.allowedSeasons))
                break;
        }
    }
}
