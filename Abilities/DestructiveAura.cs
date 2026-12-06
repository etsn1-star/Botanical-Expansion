namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

public class DestructiveAura : PlantAbility
{
   private const string MistCounterKey =
    "BotanicalExpansion.MandrakeMistCounter";

private readonly string mandrakeSeedId;
    public DestructiveAura(string mandrakeSeedId)
    {
        this.mandrakeSeedId = mandrakeSeedId;
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        // Só ativa a aura quando a Mandrágora atingir o estágio final de crescimento
        if (crop.currentPhase.Value < crop.phaseDays.Count - 1)
            return;

        bool destroyedAny = false;

        foreach (Vector2 neighborTile in this.GetSurroundingTiles(tile, radius: 1, includeCenter: false))
        {
            if (!this.HasActiveCrop(location, neighborTile, out _, out Crop? neighborCrop))
                continue;

            // Não afeta outras Mandrágoras
            if (neighborCrop!.netSeedIndex.Value == this.mandrakeSeedId)
                continue;

            // Deixa a planta seca/murcha igual no fim da estação
            neighborCrop.Kill();
            destroyedAny = true;
        }

        if (destroyedAny)
        {
            location.playSound("cut");
        }
    }

   public override void OnUpdateTicked(
    GameLocation location,
    Vector2 tile,
    HoeDirt dirt,
    Crop crop)
{
    if (!this.IsMature(crop))
    {
        dirt.modData.Remove(MistCounterKey);
        return;
    }

    int counter = 0;

    if (dirt.modData.TryGetValue(MistCounterKey, out string? value))
        int.TryParse(value, out counter);

    counter++;

    if (counter < 18)
    {
        dirt.modData[MistCounterKey] = counter.ToString();
        return;
    }

    dirt.modData.Remove(MistCounterKey);

    foreach (Vector2 neighborTile in this.GetSurroundingTiles(
        tile,
        radius: 1,
        includeCenter: false))
    {
        this.SpawnCrimsonMist(location, neighborTile);
    }
}
   
private void SpawnCrimsonMist(GameLocation location, Vector2 tile)
{
    Rectangle smokeSourceRect = new Rectangle(372, 1956, 10, 10);

    Vector2 pixelPos = (tile * 64f) + new Vector2(
        Game1.random.Next(14, 34),
        Game1.random.Next(14, 34)
    );

    var mist = new TemporaryAnimatedSprite(
        textureName: "LooseSprites\\Cursors",
        sourceRect: smokeSourceRect,

        // Não avançar nem encerrar a animação automaticamente
        animationInterval: 999999f,
        animationLength: 1,
        numberOfLoops: 0,

        position: pixelPos,
        flicker: false,
        flipped: Game1.random.Next(2) == 0,

        layerDepth: 0.85f,

        // Desaparecimento gradual
        alphaFade: 0.006f,

        color: new Color(185, 25, 45, 110),

        scale: 3.8f,
        scaleChange: 0.003f,

        rotation: 0f,
        rotationChange: (float)(Game1.random.NextDouble() - 0.5) * 0.003f
    )
    {
        // Transparência inicial
        alpha = 0.30f,

        // Movimento delicado
        motion = new Vector2(
            (float)(Game1.random.NextDouble() - 0.5) * 0.05f,
            -0.06f
        )
    };

    location.temporarySprites.Add(mist);
}

}