namespace BotanicalExpansion.EnvironmentalEffects.Rendering;

using BotanicalExpansion.BigCraftables.Abilities;
using BotanicalExpansion.EnvironmentalEffects.Effects;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

/// <summary>
/// Desenha um véu muito sutil de luar sobre os tiles cobertos pela aura dos Ídolos Lunares.
/// É apenas indicação visual da área: a mudança de aparência das plantas noturnas
/// é feita pelo próprio desenho de cada planta (ver LunarLotusPatches).
/// </summary>
public class MoonlightRenderer
{
    private const int TileSize = 64;

    private static readonly Color MoonColor = new(110, 130, 255);

    // Opacidade do véu (0 a 1). Aumente para o efeito ficar mais visível, diminua para ficar mais discreto.
    private const float BaseAlpha = 0.24f;
    private const float PulseAlpha = 0.10f;
    private const float EdgeMultiplier = 1.35f;

    private readonly MoonlightEffect moonlight;
    private readonly HashSet<Point> coveredTiles = new();

    public MoonlightRenderer(MoonlightEffect moonlight)
    {
        this.moonlight = moonlight;
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.currentLocation == null || Game1.eventUp)
            return;

        IReadOnlyList<Vector2> idols = this.moonlight.GetIdolTiles(Game1.currentLocation);
        if (idols.Count == 0)
            return;

        const int radius = LunarIdolAbility.AuraRadius;

        this.coveredTiles.Clear();
        foreach (Vector2 idol in idols)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int rest = radius - Math.Abs(dx);
                for (int dy = -rest; dy <= rest; dy++)
                    this.coveredTiles.Add(new Point((int)idol.X + dx, (int)idol.Y + dy));
            }
        }

        // Pulsação lenta: mantém o efeito discreto.
        double t = Game1.currentGameTime.TotalGameTime.TotalSeconds;
        float pulse = 0.5f + 0.5f * (float)Math.Sin(t * 1.2);
        float alpha = BaseAlpha + PulseAlpha * pulse;

        foreach (Point tile in this.coveredTiles)
        {
            // As bordas da aura ficam mais intensas, para o contorno do losango ser legível.
            int distance = idols.Min(idol => LunarIdolAbility.ManhattanDistance(idol, new Vector2(tile.X, tile.Y)));
            float edge = distance >= radius ? EdgeMultiplier : 1f;

            Rectangle area = Game1.GlobalToLocal(
                Game1.viewport,
                new Rectangle(tile.X * TileSize, tile.Y * TileSize, TileSize, TileSize)
            );

            if (area.Right < 0 || area.Bottom < 0 || area.X > Game1.viewport.Width || area.Y > Game1.viewport.Height)
                continue;

            e.SpriteBatch.Draw(Game1.staminaRect, area, MoonColor * (alpha * edge));
        }
    }
}
