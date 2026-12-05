namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Plants;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Controla a flor secundária do Lótus-Lunar. O fruto continua sendo colhido pelo sistema
/// normal de culturas; a flor possui um ciclo independente, abre às 18h e pode ser recolhida
/// uma vez por planta a cada noite.
/// </summary>
public class LunarLotusAbility : PlantAbility
{
    public const string FlowerHarvestedDayKey = "BotanicalExpansion.LunarLotus.FlowerHarvestedDay";

    private readonly string seedId;
    private IModHelper? helper;

    public LunarLotusAbility(string seedId)
    {
        this.seedId = seedId;
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        // O estado de coleta é armazenado com o dia em que ocorreu. Não é necessário
        // limpar modData: a mudança de dia torna o marcador anterior automaticamente obsoleto.
    }

    public override void ApplyPatches(IModHelper helper, IMonitor monitor, string modId)
    {
        LunarLotusPatches.Apply(helper, monitor, modId);
    }

    public override void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree)
            return;

        // A flor usa a interação normal (botão de ação), não o uso de ferramenta.
        if (!e.Button.IsActionButton())
            return;

        GameLocation location = Game1.currentLocation;
        Vector2 cursorTile = e.Cursor.GrabTile;

        // A cultura ocupa 16x32 px em escala 4x (dois tiles de altura).
        // Ao clicar na parte superior da flor, o cursor pode estar um tile acima do HoeDirt.
        Crop? crop = null;
        foreach (Vector2 candidate in new[] { cursorTile, cursorTile + new Vector2(0, 1) })
        {
            if (location.terrainFeatures.TryGetValue(candidate, out TerrainFeature? feature)
                && feature is HoeDirt dirt
                && dirt.crop is Crop candidateCrop
                && candidateCrop.netSeedIndex.Value == this.seedId)
            {
                crop = candidateCrop;
                break;
            }
        }

        if (crop == null)
            return;

        if (crop.netSeedIndex.Value != this.seedId
            || crop.dead.Value
            || !crop.fullyGrown.Value
            || Game1.timeOfDay < 1800
            || WasFlowerHarvestedToday(crop))
        {
            return;
        }

        // A flor tem prioridade nesta interação noturna. Se a baga também estiver madura,
        // ela continua na planta e poderá ser recolhida na próxima interação.
        this.helper?.Input.Suppress(e.Button);

        StardewValley.Object flower = ItemRegistry.Create<StardewValley.Object>(
            $"(O){LunarLotus.FlowerItemId}"
        );

        if (!Game1.player.addItemToInventoryBool(flower))
        {
            Game1.showRedMessage("Seu inventário está cheio.");
            return;
        }

        crop.modData[FlowerHarvestedDayKey] = Game1.Date.TotalDays.ToString();
        location.playSound("harvest");
        Game1.player.animateOnce(279 + Game1.player.FacingDirection);
        Game1.player.canMove = false;
    }

    internal static bool WasFlowerHarvestedToday(Crop crop)
    {
        return crop.modData.TryGetValue(FlowerHarvestedDayKey, out string? harvestedDay)
            && harvestedDay == Game1.Date.TotalDays.ToString();
    }
}

/// <summary>
/// Desenha as camadas de fruto e flor imediatamente após o sprite-base da cultura,
/// usando a mesma posição, escala e profundidade calculadas pelo próprio Crop.
/// </summary>
internal static class LunarLotusPatches
{
    private static IModHelper? helper;
    private static IMonitor? monitor;
    private static Texture2D? layerTexture;
    private static bool textureLoadFailed;
    private static Harmony? harmony;

    public static void Apply(IModHelper modHelper, IMonitor modMonitor, string modId)
    {
        if (harmony != null)
            return;

        helper = modHelper;
        monitor = modMonitor;

        try
        {
            var original = AccessTools.Method(
                typeof(Crop),
                nameof(Crop.draw),
                new[] { typeof(SpriteBatch), typeof(Vector2), typeof(Color), typeof(float) }
            );

            if (original == null)
            {
                monitor.Log(
                    "[LunarLotus] Crop.draw não foi encontrado; as camadas da flor e do fruto não serão desenhadas.",
                    LogLevel.Warn
                );
                return;
            }

            harmony = new Harmony($"{modId}.LunarLotus");
            harmony.Patch(
                original,
                postfix: new HarmonyMethod(typeof(LunarLotusPatches), nameof(DrawPostfix))
            );
        }
        catch (Exception ex)
        {
            harmony = null;
            monitor.Log($"[LunarLotus] Falha ao aplicar o patch visual: {ex}", LogLevel.Error);
        }
    }

    private static void DrawPostfix(Crop __instance, SpriteBatch __0, Vector2 __1, float __3)
    {
        if (__instance.netSeedIndex.Value != LunarLotus.SeedItemId
            || __instance.dead.Value
            || !__instance.fullyGrown.Value)
        {
            return;
        }

        Texture2D? texture = GetLayerTexture();
        if (texture == null)
            return;

        Vector2 position = Game1.GlobalToLocal(Game1.viewport, __instance.drawPosition);
        SpriteEffects effects = __instance.flip.Value
            ? SpriteEffects.FlipHorizontally
            : SpriteEffects.None;

        // A baga só aparece quando a cultura saiu do intervalo de rebrota.
        bool fruitAvailable = __instance.dayOfCurrentPhase.Value <= 0;
        if (fruitAvailable)
            DrawLayer(__0, texture, 0, position, __3, __instance.layerDepth, effects);

        bool isNight = Game1.timeOfDay >= 1800;
        bool flowerWasHarvested = LunarLotusAbility.WasFlowerHarvestedToday(__instance);

        if (!isNight)
        {
            // Durante o dia, a flor permanece fechada. O botão nunca é colhido.
            DrawLayer(__0, texture, 1, position, __3, __instance.layerDepth, effects);
        }
        else if (!flowerWasHarvested)
        {
            // A flor aberta alterna entre as duas células de animação a cada 500 ms.
            int frame = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 500.0
                + __1.X * 13 + __1.Y * 7) % 2;
            DrawLayer(__0, texture, 2 + frame, position, __3, __instance.layerDepth, effects);
        }
        // Depois da coleta noturna, a flor some até a virada do dia; a baga não é afetada.
    }

    private static void DrawLayer(
        SpriteBatch batch,
        Texture2D texture,
        int frame,
        Vector2 position,
        float rotation,
        float layerDepth,
        SpriteEffects effects)
    {
        batch.Draw(
            texture,
            position,
            new Rectangle(frame * 16, 0, 16, 32),
            Color.White,
            rotation,
            new Vector2(8f, 24f),
            4f,
            effects,
            layerDepth
        );
    }

    private static Texture2D? GetLayerTexture()
    {
        if (layerTexture != null || textureLoadFailed || helper == null)
            return layerTexture;

        try
        {
            layerTexture = helper.ModContent.Load<Texture2D>("assets/LunarLotus_camadas.png");
        }
        catch (Exception ex)
        {
            textureLoadFailed = true;
            monitor?.Log($"[LunarLotus] Não foi possível carregar LunarLotus_camadas.png: {ex.Message}", LogLevel.Error);
        }

        return layerTexture;
    }
}
