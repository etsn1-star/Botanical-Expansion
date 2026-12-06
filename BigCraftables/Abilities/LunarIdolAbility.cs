namespace BotanicalExpansion.BigCraftables.Abilities;

using Microsoft.Xna.Framework;

/// <summary>
/// Habilidade do Ídolo Lunar: emite uma aura de luar ao seu redor.
///
/// A aura é um quadrado inclinado (losango) centrado no ídolo, com os vértices alinhados
/// horizontal e verticalmente a ele: um tile é coberto quando |dx| + |dy| ≤ AuraRadius.
/// Com o raio 4 os vértices ficam 4 tiles acima, abaixo, à esquerda e à direita,
/// ou seja, 8 tiles de diagonal a diagonal.
///
/// Esta classe só define a forma da aura. Quem aplica o efeito às plantas é o
/// MoonlightEffect (EnvironmentalEffects/Effects).
/// </summary>
public class LunarIdolAbility : BigCraftableAbility
{
    /// <summary>Distância, em tiles, do ídolo até cada vértice do losango.</summary>
    public const int AuraRadius = 4;

    /// <summary>Indica se <paramref name="tile"/> está dentro da aura de um ídolo em <paramref name="idolTile"/>.</summary>
    public static bool IsInsideAura(Vector2 idolTile, Vector2 tile)
    {
        return ManhattanDistance(idolTile, tile) <= AuraRadius;
    }

    /// <summary>Distância "em quarteirões" entre dois tiles (|dx| + |dy|).</summary>
    public static int ManhattanDistance(Vector2 a, Vector2 b)
    {
        return (int)(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y));
    }
}
