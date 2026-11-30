namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

public class DestructiveAura : PlantAbility
{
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

    public override void OnUpdateTicked(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        // Só exibe a névoa depois que a planta estiver madura
        if (crop.currentPhase.Value < crop.phaseDays.Count - 1)
            return;

        foreach (Vector2 neighborTile in this.GetSurroundingTiles(tile, radius: 1, includeCenter: false))
        {
            this.SpawnCrimsonMist(location, neighborTile);
        }
    }

    private void SpawnCrimsonMist(GameLocation location, Vector2 tile)
    {
        // Sprite nativo de fumaça/névoa em LooseSprites/Cursors
        Rectangle smokeSourceRect = new Rectangle(372, 1956, 10, 10);

        // Centraliza próximo ao meio do tile (64x64) para evitar saltos nas bordas
        Vector2 pixelPos = (tile * 64f) + new Vector2(
            Game1.random.Next(14, 34),
            Game1.random.Next(14, 34)
        );

        var mist = new TemporaryAnimatedSprite(
            textureName: "LooseSprites\\Cursors",
            sourceRect: smokeSourceRect,
            animationInterval: 120f,
            animationLength: 1,
            numberOfLoops: 1,
            position: pixelPos,
            flicker: false,
            flipped: Game1.random.Next(2) == 0,
            layerDepth: 0.85f,
            alphaFade: 0.004f,
            color: new Color(185, 25, 45, 115),
            scale: 4.8f,
            scaleChange: 0.01f,
            rotation: 0f,
            rotationChange: (float)(Game1.random.NextDouble() - 0.5) * 0.004f
        )
        {
            motion = new Vector2(
                (float)(Game1.random.NextDouble() - 0.5) * 0.08f,
                -0.08f
            )
        };

        location.temporarySprites.Add(mist);
    }
}