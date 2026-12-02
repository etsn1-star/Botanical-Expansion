namespace BotanicalExpansion.Systems;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

/// <summary>Estados visuais possíveis de uma planta animada.</summary>
public enum AnimationMode
{
    Idle,
    Walk
}

/// <summary>
/// Estado de animação de UMA entidade (direção, modo, frame e tempo acumulado).
/// Não contém lógica de movimento, colisão ou interação com o mundo.
/// </summary>
public sealed class AnimationState
{
    /// <summary>Direção visual, usando a convenção do jogo: Game1.up, right, down, left (0 a 3).</summary>
    public int Direction { get; set; } = Game1.down;

    public AnimationMode Mode { get; set; } = AnimationMode.Idle;

    public int Frame { get; set; }

    public double ElapsedMs { get; set; }
}

/// <summary>
/// Controla somente a parte visual da animação: seleção do frame, velocidade, direção
/// e alternância entre repouso e caminhada. Quem decide QUANDO e PARA ONDE a planta anda
/// é a habilidade; este gerenciador apenas recebe essas decisões e desenha.
///
/// Organização do spritesheet (células de 16x32, mesma da fase de crescimento):
///   linha 0: estágios de crescimento (coluna 5 = planta madura em repouso)
///   linha 1: caminhada para cima      (Game1.up)
///   linha 2: caminhada para a direita (Game1.right)
///   linha 3: caminhada para baixo     (Game1.down)
///   linha 4: caminhada para a esquerda(Game1.left)
/// Cada linha de caminhada tem 6 frames; o frame 0 é a pose neutra usada em repouso.
/// </summary>
public class AnimationManager
{
    public const int FrameWidth = 16;
    public const int FrameHeight = 32;
    public const int WalkFrameCount = 6;

    // Duração de cada frame (ms). Valores ligeiramente irregulares dão o aspecto orgânico.
    private static readonly double[] WalkFrameDurationsMs = { 95, 120, 90, 110, 100, 125 };

    // Linha do spritesheet por direção (índice = Game1.up, right, down, left).
    private static readonly int[] RowByDirection = { 1, 2, 3, 4 };

    public void SetIdle(AnimationState state, int? direction = null)
    {
        if (direction.HasValue)
            state.Direction = NormalizeDirection(direction.Value);

        state.Mode = AnimationMode.Idle;
        state.Frame = 0;
        state.ElapsedMs = 0;
    }

    public void SetWalking(AnimationState state, int direction)
    {
        direction = NormalizeDirection(direction);

        // Só reinicia o ciclo se houve mudança de modo ou direção (evita "tropeços" entre tiles).
        if (state.Mode == AnimationMode.Walk && state.Direction == direction)
            return;

        state.Direction = direction;
        state.Mode = AnimationMode.Walk;
        state.Frame = 0;
        state.ElapsedMs = 0;
    }

    public void Update(AnimationState state, double elapsedMs)
    {
        if (state.Mode != AnimationMode.Walk)
            return;

        state.ElapsedMs += elapsedMs;

        while (state.ElapsedMs >= WalkFrameDurationsMs[state.Frame])
        {
            state.ElapsedMs -= WalkFrameDurationsMs[state.Frame];
            state.Frame = (state.Frame + 1) % WalkFrameCount;
        }
    }

    public Rectangle GetSourceRect(AnimationState state)
    {
        int row = RowByDirection[NormalizeDirection(state.Direction)];
        int column = state.Mode == AnimationMode.Walk ? state.Frame : 0;

        return new Rectangle(column * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight);
    }

    /// <summary>
    /// Desenha o frame atual. <paramref name="tileCenter"/> é o centro do tile em coordenadas de tela;
    /// origem e escala replicam a forma como o jogo desenha cultivos (16x32, base alinhada ao fim do tile).
    /// </summary>
    public void Draw(SpriteBatch batch, Texture2D sheet, AnimationState state, Vector2 tileCenter, float layerDepth)
    {
        batch.Draw(
            sheet,
            tileCenter,
            this.GetSourceRect(state),
            Color.White,
            0f,
            new Vector2(8f, 24f),
            4f,
            SpriteEffects.None,
            layerDepth
        );
    }

    private static int NormalizeDirection(int direction)
    {
        return ((direction % 4) + 4) % 4;
    }
}
