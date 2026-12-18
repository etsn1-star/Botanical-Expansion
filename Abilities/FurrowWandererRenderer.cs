namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

/// <summary>Snapshot mínimo usado pelo renderizador para desenhar uma Peregrina ativa.</summary>
internal readonly record struct FurrowWandererRenderState(
    GameLocation Location,
    Vector2 Pixel,
    AnimationState Animation);

/// <summary>
/// Responsabilidade visual da Peregrina do Sulco: carregar/cachear a textura
/// e desenhar cada instância usando o AnimationManager compartilhado.
/// </summary>
internal sealed class FurrowWandererRenderer
{
    private readonly AnimationManager animationManager;
    private IMonitor? monitor;
    private string? textureAssetName;
    private Texture2D? sheet;
    private bool sheetFailed;

    public FurrowWandererRenderer(AnimationManager animationManager)
    {
        this.animationManager = animationManager
            ?? throw new ArgumentNullException(nameof(animationManager));
    }

    public void Configure(IMonitor monitor, string modId, string plantId)
    {
        this.monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("Mod ID is required.", nameof(modId));
        if (string.IsNullOrWhiteSpace(plantId))
            throw new ArgumentException("Plant ID is required.", nameof(plantId));

        this.textureAssetName = $"{modId}/{plantId}_planta";
        this.sheet = null;
        this.sheetFailed = false;
    }

    public void Draw(
        RenderedWorldEventArgs e,
        GameLocation? currentLocation,
        IReadOnlyList<FurrowWandererRenderState> states)
    {
        if (currentLocation == null || states.Count == 0)
            return;

        Texture2D? texture = this.GetSheet();
        if (texture == null)
            return;

        foreach (FurrowWandererRenderState state in states)
        {
            if (state.Location != currentLocation)
                continue;

            Vector2 center = Game1.GlobalToLocal(
                Game1.viewport,
                state.Pixel + new Vector2(32f, 32f));

            float depth = Math.Max(0f, (state.Pixel.Y + 64f) / 10000f);

            this.animationManager.Draw(
                e.SpriteBatch,
                texture,
                state.Animation,
                center,
                depth);
        }
    }

    private Texture2D? GetSheet()
    {
        if (this.sheet != null || this.sheetFailed)
            return this.sheet;

        if (string.IsNullOrWhiteSpace(this.textureAssetName))
            return null;

        try
        {
            this.sheet = Game1.content.Load<Texture2D>(this.textureAssetName);
        }
        catch (Exception ex)
        {
            this.sheetFailed = true;
            this.monitor?.Log(
                $"[FurrowWanderer] Falha ao carregar o spritesheet: {ex.Message}",
                LogLevel.Error);
        }

        return this.sheet;
    }
}
