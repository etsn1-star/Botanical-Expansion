namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Systems;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.TerrainFeatures;

public sealed class InsectivoraVisualController
{
    public const string DigestionSheetAssetSuffix = "Insectivora_digestao";

    private static string? trackedSeedId;
    private static string? trackedModId;
    private static InsectivoraVisualController? activeInstance;

    private readonly AnimationManager animationManager;
    private readonly SheetAnimationSpec mouthAndDigestionSpec;
    private readonly Dictionary<(string LocationName, Vector2 Tile), AnimationState> visualStates = new();

    private Texture2D? cachedDigestionSheet;
    private bool triedLoadingDigestionSheet;

    public InsectivoraVisualController(
        string seedId,
        AnimationManager? animationManager = null,
        SheetAnimationSpec? mouthAndDigestionSpec = null)
    {
        trackedSeedId = seedId ?? throw new ArgumentNullException(nameof(seedId));
        this.animationManager = animationManager ?? new AnimationManager();

        // 6 etapas (índices 0..5): abre até a 4ª etapa (índice 3) no hover, fecha até o índice 5 ao sair,
        // e repete os 6 passos em loop durante a digestão.
        this.mouthAndDigestionSpec = mouthAndDigestionSpec
            ?? new SheetAnimationSpec(row: 0, frameCount: 6, frameDurationMs: 110.0, openTargetFrame: 3);

        activeInstance = this;
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
    }

    public void ApplyPatches(Harmony harmony, string modId)
    {
        trackedModId = modId;

        harmony.Patch(
            original: AccessTools.Method(typeof(Crop), nameof(Crop.draw), new[]
            {
                typeof(SpriteBatch),
                typeof(Vector2),
                typeof(Color),
                typeof(float)
            }),
            prefix: new HarmonyMethod(typeof(InsectivoraVisualController), nameof(Crop_Draw_Prefix))
        );
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.visualStates.Clear();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.currentLocation == null || trackedSeedId == null)
            return;

        double elapsedMs = Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds;
        if (elapsedMs <= 0.0)
            return;

        GameLocation location = Game1.currentLocation;
        Vector2 cursorTile = Game1.currentCursorTile;
        HashSet<(string LocationName, Vector2 Tile)> seenKeys = new();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                continue;

            if (dirt.crop.netSeedIndex.Value != trackedSeedId)
                continue;

            Vector2 tile = pair.Key;
            var key = (location.NameOrUniqueName, tile);
            seenKeys.Add(key);

            bool isAdult = dirt.crop.currentPhase.Value >= Math.Max(0, dirt.crop.phaseDays.Count - 1);
            InsectivoraState state = InsectivoraState.Load(dirt.crop, isAdult);

            if (!this.visualStates.TryGetValue(key, out AnimationState? animState))
            {
                animState = new AnimationState();
                this.visualStates[key] = animState;
            }

            bool isHovered = tile == cursorTile;

            if (!isAdult || state.Stage == InsectivoraStage.ReadyForEssence)
            {
                this.animationManager.SetIdle(animState);
            }
            else if (state.Stage == InsectivoraStage.Digesting)
            {
                this.animationManager.SetLoop(animState, this.mouthAndDigestionSpec);
            }
            else if (isHovered)
            {
                this.animationManager.SetOpenHalf(animState, this.mouthAndDigestionSpec);
            }
            else if (animState.Mode == AnimationMode.OpenHalf)
            {
                this.animationManager.SetCloseRest(animState, this.mouthAndDigestionSpec);
            }

            this.animationManager.Update(animState, elapsedMs);
        }

        List<(string LocationName, Vector2 Tile)> toRemove = this.visualStates.Keys
            .Where(k => k.LocationName == location.NameOrUniqueName && !seenKeys.Contains(k))
            .ToList();

        foreach (var staleKey in toRemove)
        {
            this.visualStates.Remove(staleKey);
        }
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.currentLocation == null || trackedSeedId == null)
            return;

        GameLocation location = Game1.currentLocation;
        SpriteBatch batch = e.SpriteBatch;

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in location.terrainFeatures.Pairs)
        {
            if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                continue;

            if (dirt.crop.netSeedIndex.Value != trackedSeedId)
                continue;

            bool isAdult = dirt.crop.currentPhase.Value >= Math.Max(0, dirt.crop.phaseDays.Count - 1);
            if (!isAdult)
                continue;

            InsectivoraState state = InsectivoraState.Load(dirt.crop, isAdult);
            if (state.Stage is not (InsectivoraStage.AwaitingFeeding or InsectivoraStage.ReadyForEssence))
                continue;

            Vector2 worldPos = new Vector2(
                (pair.Key.X * Game1.tileSize) + (Game1.tileSize / 2f),
                (pair.Key.Y * Game1.tileSize) - (Game1.tileSize * 0.85f));

            Vector2 screenPos = Game1.GlobalToLocal(Game1.viewport, worldPos);
            float pulse = (float)Math.Sin(Game1.currentGameTime.TotalGameTime.TotalSeconds * 4.0) * 3f;
            screenPos.Y += pulse;

            this.DrawSpeechBubble(batch, screenPos, state, dirt.crop);
        }
    }

    private void DrawSpeechBubble(SpriteBatch batch, Vector2 anchorPos, InsectivoraState state, Crop crop)
    {
        const int bubbleWidth = 76;
        const int bubbleHeight = 40;

        Rectangle boxRect = new Rectangle(
            (int)(anchorPos.X - (bubbleWidth / 2f)),
            (int)(anchorPos.Y - bubbleHeight),
            bubbleWidth,
            bubbleHeight);

        batch.Draw(Game1.staminaRect, boxRect, new Color(36, 22, 16, 235));
        batch.Draw(Game1.staminaRect, new Rectangle(boxRect.X, boxRect.Y, boxRect.Width, 2), new Color(224, 186, 120));
        batch.Draw(Game1.staminaRect, new Rectangle(boxRect.X, boxRect.Bottom - 2, boxRect.Width, 2), new Color(224, 186, 120));
        batch.Draw(Game1.staminaRect, new Rectangle(boxRect.X, boxRect.Y, 2, boxRect.Height), new Color(224, 186, 120));
        batch.Draw(Game1.staminaRect, new Rectangle(boxRect.Right - 2, boxRect.Y, 2, boxRect.Height), new Color(224, 186, 120));

        string iconItemId = state.Stage == InsectivoraStage.ReadyForEssence
            ? crop.indexOfHarvest.Value
            : InsectivoraFeedingService.BugMeatQualifiedId;

        string label = state.Stage == InsectivoraStage.ReadyForEssence
            ? "1"
            : InsectivoraState.RequiredBugMeatCount.ToString();

        ParsedItemData? itemData = ItemRegistry.GetDataOrErrorItem(iconItemId);
        if (itemData?.GetTexture() != null)
        {
            Rectangle iconSrc = itemData.GetSourceRect();
            Vector2 iconPos = new Vector2(boxRect.X + 8, boxRect.Y + 4);
            batch.Draw(
                itemData.GetTexture(),
                iconPos,
                iconSrc,
                Color.White,
                0f,
                Vector2.Zero,
                2f,
                SpriteEffects.None,
                0.99f);
        }

        Vector2 textSize = Game1.smallFont.MeasureString(label);
        Vector2 textPos = new Vector2(
            boxRect.Right - textSize.X - 10,
            boxRect.Y + ((boxRect.Height - textSize.Y) / 2f));

        Utility.drawTextWithShadow(batch, label, Game1.smallFont, textPos, Color.White);
    }

    private Texture2D? GetDigestionSheet()
    {
        if (this.triedLoadingDigestionSheet)
            return this.cachedDigestionSheet;

        this.triedLoadingDigestionSheet = true;

        if (!string.IsNullOrWhiteSpace(trackedModId))
        {
            try
            {
                this.cachedDigestionSheet = Game1.content.Load<Texture2D>($"{trackedModId}/{DigestionSheetAssetSuffix}");
                return this.cachedDigestionSheet;
            }
            catch
            {
                // Se não houver asset separado de digestão, retorna null para manter o desenho padrão.
            }
        }

        return null;
    }

    private static bool Crop_Draw_Prefix(
        Crop __instance,
        SpriteBatch b,
        Vector2 tileLocation,
        Color toTint,
        float rotation)
    {
        if (activeInstance == null || trackedSeedId == null || __instance.netSeedIndex.Value != trackedSeedId)
            return true;

        bool isAdult = __instance.currentPhase.Value >= Math.Max(0, __instance.phaseDays.Count - 1);
        if (!isAdult)
            return true;

        GameLocation? location = Game1.currentLocation;
        if (location == null)
            return true;

        var key = (location.NameOrUniqueName, tileLocation);
        if (!activeInstance.visualStates.TryGetValue(key, out AnimationState? animState))
            return true;

        bool shouldUseSheetAnimation = animState.Mode is AnimationMode.OpenHalf or AnimationMode.CloseRest or AnimationMode.Loop;
        if (!shouldUseSheetAnimation)
            return true;

        Texture2D? sheet = activeInstance.GetDigestionSheet();
        if (sheet == null || sheet.Width <= 0 || sheet.Height <= 0)
            return true;

        Vector2 worldCenter = new Vector2(
            (tileLocation.X * Game1.tileSize) + (Game1.tileSize / 2f),
            (tileLocation.Y * Game1.tileSize) + (Game1.tileSize / 2f));

        Vector2 screenCenter = Game1.GlobalToLocal(Game1.viewport, worldCenter);
        float layerDepth = ((tileLocation.Y + 1f) * Game1.tileSize) / 10000f;

        activeInstance.animationManager.Draw(b, sheet, animState, screenCenter, layerDepth);
        return false;
    }
}
