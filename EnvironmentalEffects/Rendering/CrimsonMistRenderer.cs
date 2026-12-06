
namespace BotanicalExpansion.EnvironmentalEffects.Rendering;

using Microsoft.Xna.Framework;
using StardewValley;

public class CrimsonMistRenderer
{
    public void Spawn(GameLocation location, Vector2 tile)
    {
        Rectangle smokeSourceRect = new Rectangle(372, 1956, 10, 10);

        Vector2 pixelPos = (tile * 64f) + new Vector2(
            Game1.random.Next(14, 34),
            Game1.random.Next(14, 34)
        );

        var mist = new TemporaryAnimatedSprite(
            textureName: "LooseSprites\\Cursors",
            sourceRect: smokeSourceRect,
            animationInterval: 999999f,
            animationLength: 1,
            numberOfLoops: 0,
            position: pixelPos,
            flicker: false,
            flipped: Game1.random.Next(2) == 0,
            layerDepth: 0.85f,
            alphaFade: 0.006f,
            color: new Color(185, 25, 45, 110),
            scale: 3.8f,
            scaleChange: 0.003f,
            rotation: 0f,
            rotationChange: (float)(Game1.random.NextDouble() - 0.5) * 0.003f
        )
        {
            alpha = 0.30f,
            motion = new Vector2(
                (float)(Game1.random.NextDouble() - 0.5) * 0.05f,
                -0.06f
            )
        };

        location.temporarySprites.Add(mist);
    }
}
