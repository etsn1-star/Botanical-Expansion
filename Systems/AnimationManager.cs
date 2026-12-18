namespace BotanicalExpansion.Systems;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

/// <summary>Estados visuais possíveis de uma planta animada.</summary>
public enum AnimationMode
{
    Idle,
    Walk,
    /// <summary>Avança até o frame alvo configurado (ex.: abrir boca ao passar o mouse) e para.</summary>
    OpenHalf,
    /// <summary>Avança após o frame alvo até o último frame configurado (ex.: fechar boca ao tirar o mouse) e para.</summary>
    CloseRest,
    /// <summary>Cicla continuamente por todos os frames configurados (ex.: digestão).</summary>
    Loop
}

/// <summary>Configuração de uma faixa/linha de animação em um spritesheet de células 16x32.</summary>
public sealed class SheetAnimationSpec
{
    public int Row { get; }
    public int FrameCount { get; }
    public double FrameDurationMs { get; }
    public int OpenTargetFrame { get; }

    /// <summary>Índice inicial da segunda etapa/fechamento (0-based).</summary>
    public int SecondHalfStartIndex => Math.Clamp(this.OpenTargetFrame + 1, 0, Math.Max(0, this.FrameCount - 1));

    public SheetAnimationSpec(
        int row,
        int frameCount,
        double frameDurationMs = 110.0,
        int? openTargetFrame = null)
    {
        if (row < 0)
            throw new ArgumentOutOfRangeException(nameof(row));
        if (frameCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        if (frameDurationMs <= 0)
            throw new ArgumentOutOfRangeException(nameof(frameDurationMs));

        this.Row = row;
        this.FrameCount = frameCount;
        this.FrameDurationMs = frameDurationMs;

        int defaultTarget = Math.Max(0, (frameCount / 2) - 1);
        this.OpenTargetFrame = Math.Clamp(openTargetFrame ?? defaultTarget, 0, frameCount - 1);
    }
}

/// <summary>
/// Estado de animação de UMA entidade (direção, modo, frame, faixa ativa e tempo acumulado).
/// Não contém lógica de movimento, colisão ou interação com o mundo.
/// </summary>
public sealed class AnimationState
{
    /// <summary>Direção visual, usando a convenção do jogo: Game1.up, right, down, left (0 a 3).</summary>
    public int Direction { get; set; } = Game1.down;

    public AnimationMode Mode { get; set; } = AnimationMode.Idle;

    public int Frame { get; set; }

    public double ElapsedMs { get; set; }

    public SheetAnimationSpec? ActiveSheetSpec { get; set; }
}

/// <summary>
/// Controla somente a parte visual da animação: seleção do frame, velocidade, direção,
/// modos direcionais (caminhada/repouso) e modos por faixa de spritesheet (abrir até o frame alvo,
/// fechar até o fim e loop contínuo) reutilizáveis entre plantas.
///
/// Organização padrão do spritesheet de caminhada (células de 16x32):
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
        state.ActiveSheetSpec = null;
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
        state.ActiveSheetSpec = null;
    }

    /// <summary>
    /// Inicia ou mantém a animação de abertura até <see cref="SheetAnimationSpec.OpenTargetFrame"/> (sem loop).
    /// Se a planta já estiver na segunda etapa (fechando), reinicia do frame 0; caso contrário, continua do frame atual.
    /// </summary>
    public void SetOpenHalf(AnimationState state, SheetAnimationSpec spec)
    {
        state.ActiveSheetSpec = spec ?? throw new ArgumentNullException(nameof(spec));

        if (state.Mode == AnimationMode.OpenHalf)
            return;

        if (state.Mode == AnimationMode.CloseRest && state.Frame >= spec.SecondHalfStartIndex)
        {
            state.Frame = 0;
            state.ElapsedMs = 0;
        }
        else
        {
            state.Frame = Math.Clamp(state.Frame, 0, spec.OpenTargetFrame);
            state.ElapsedMs = 0;
        }

        state.Mode = AnimationMode.OpenHalf;
    }

    /// <summary>
    /// Inicia a animação de fechamento após <see cref="SheetAnimationSpec.OpenTargetFrame"/> até o último frame (sem loop).
    /// </summary>
    public void SetCloseRest(AnimationState state, SheetAnimationSpec spec)
    {
        state.ActiveSheetSpec = spec ?? throw new ArgumentNullException(nameof(spec));

        if (state.Mode == AnimationMode.CloseRest)
            return;

        int startFrame = Math.Max(state.Frame, spec.SecondHalfStartIndex);
        state.Frame = Math.Clamp(startFrame, 0, spec.FrameCount - 1);
        state.ElapsedMs = 0;
        state.Mode = AnimationMode.CloseRest;
    }

    /// <summary>
    /// Inicia animação em loop contínuo por todos os frames da faixa especificada.
    /// </summary>
    public void SetLoop(AnimationState state, SheetAnimationSpec spec)
    {
        state.ActiveSheetSpec = spec ?? throw new ArgumentNullException(nameof(spec));

        if (state.Mode == AnimationMode.Loop)
            return;

        state.Frame = Math.Clamp(state.Frame, 0, spec.FrameCount - 1);
        state.ElapsedMs = 0;
        state.Mode = AnimationMode.Loop;
    }

    public void Update(AnimationState state, double elapsedMs)
    {
        if (elapsedMs <= 0)
            return;

        // Estados ociosos não acumulam tempo nem mantêm uma faixa de spritesheet ativa.
        if (state.Mode == AnimationMode.Idle)
        {
            state.ElapsedMs = 0;
            state.ActiveSheetSpec = null;
            return;
        }

        if (state.Mode == AnimationMode.Walk)
        {
            state.ElapsedMs += elapsedMs;

            while (state.ElapsedMs >= WalkFrameDurationsMs[state.Frame])
            {
                state.ElapsedMs -= WalkFrameDurationsMs[state.Frame];
                state.Frame = (state.Frame + 1) % WalkFrameCount;
            }

            return;
        }

        if (state.ActiveSheetSpec == null)
            return;

        SheetAnimationSpec spec = state.ActiveSheetSpec;
        state.ElapsedMs += elapsedMs;

        switch (state.Mode)
        {
            case AnimationMode.OpenHalf:
                {
                    int targetFrame = spec.OpenTargetFrame;
                    state.Frame = Math.Clamp(state.Frame, 0, targetFrame);

                    while (state.Frame < targetFrame && state.ElapsedMs >= spec.FrameDurationMs)
                    {
                        state.ElapsedMs -= spec.FrameDurationMs;
                        state.Frame++;
                    }

                    if (state.Frame >= targetFrame)
                    {
                        state.Frame = targetFrame;
                        state.ElapsedMs = 0;
                    }
                    break;
                }

            case AnimationMode.CloseRest:
                {
                    int lastFrame = spec.FrameCount - 1;
                    state.Frame = Math.Clamp(state.Frame, 0, lastFrame);

                    while (state.Frame < lastFrame && state.ElapsedMs >= spec.FrameDurationMs)
                    {
                        state.ElapsedMs -= spec.FrameDurationMs;
                        state.Frame++;
                    }

                    if (state.Frame >= lastFrame)
                    {
                        // A pose fechada volta a ser desenhada pelo sprite base vanilla.
                        // Reiniciar o frame permite que um próximo hover abra a boca desde o início.
                        state.Frame = 0;
                        state.ElapsedMs = 0;
                        state.ActiveSheetSpec = null;
                        state.Mode = AnimationMode.Idle;
                    }
                    break;
                }

            case AnimationMode.Loop:
                {
                    while (state.ElapsedMs >= spec.FrameDurationMs)
                    {
                        state.ElapsedMs -= spec.FrameDurationMs;
                        state.Frame = (state.Frame + 1) % spec.FrameCount;
                    }
                    break;
                }
        }
    }

    public Rectangle GetSourceRect(AnimationState state)
    {
        if (state.ActiveSheetSpec != null && state.Mode is AnimationMode.OpenHalf or AnimationMode.CloseRest or AnimationMode.Loop)
        {
            int column = Math.Clamp(state.Frame, 0, state.ActiveSheetSpec.FrameCount - 1);
            return new Rectangle(column * FrameWidth, state.ActiveSheetSpec.Row * FrameHeight, FrameWidth, FrameHeight);
        }

        int row = RowByDirection[NormalizeDirection(state.Direction)];
        int columnWalk = state.Mode == AnimationMode.Walk ? state.Frame : 0;

        return new Rectangle(columnWalk * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight);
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
