namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.EnvironmentalEffects;
using BotanicalExpansion.Plants;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

/// <summary>
/// Controla a baga e a flor do Lótus-Lunar, que são produtos independentes da mesma planta.
///
/// - A baga é colhida pelo sistema normal de culturas (vanilla). Colhê-la NÃO remove a flor.
/// - A flor só pode ser colhida à noite (a partir das 18h) e só uma vez por ciclo.
/// - Quando a flor foi colhida E a baga já não está na planta, começa a rebrota de
///   <c>RegrowDays</c> dias: um novo caule cresce em quatro estágios visuais e, ao final,
///   a planta volta ao estado maduro completo (baga + flor).
///
/// Todo o estado é derivado dos campos vanilla do Crop (currentPhase, fullyGrown,
/// dayOfCurrentPhase) mais um único marcador em modData (<see cref="FlowerPickedKey"/>).
/// </summary>
public class LunarLotusAbility : PlantAbility
{
    /// <summary>Marca que a flor do ciclo atual já foi colhida. É removido quando a rebrota termina.</summary>
    public const string FlowerPickedKey = "BotanicalExpansion.LunarLotus.FlowerPicked";

    private readonly string seedId;
    private readonly int regrowDays;
    private IModHelper? helper;

    public LunarLotusAbility(string seedId, int regrowDays = 4)
    {
        this.seedId = seedId;
        this.regrowDays = regrowDays;
    }

    // ------------------------------------------------------------------
    // Estado da planta (derivado dos campos vanilla)
    // ------------------------------------------------------------------

    /// <summary>
    /// A planta atingiu a fase final de crescimento (madura). Não usar Crop.fullyGrown para isso:
    /// o jogo só o marca como verdadeiro depois da primeira colheita de uma cultura com rebrota.
    /// Mesmo critério de PlantAbility.IsMature.
    /// </summary>
    internal static bool IsRipeStage(Crop crop)
    {
        return crop.phaseDays.Count > 1 && crop.currentPhase.Value >= crop.phaseDays.Count - 1;
    }

    /// <summary>A baga está na planta: mesma condição que o jogo exige para colher uma cultura com rebrota.</summary>
    internal static bool IsFruitAvailable(Crop crop)
    {
        return IsRipeStage(crop)
            && (!crop.fullyGrown.Value || crop.dayOfCurrentPhase.Value <= 0);
    }

    /// <summary>A flor deste ciclo já foi colhida (e a rebrota ainda não terminou).</summary>
    internal static bool IsFlowerPicked(Crop crop)
    {
        return crop.modData.ContainsKey(FlowerPickedKey)
            && !(crop.fullyGrown.Value && crop.dayOfCurrentPhase.Value <= 0);
    }

    /// <summary>Flor presente na planta (aberta ou fechada, conforme o horário).</summary>
    internal static bool IsFlowerPresent(Crop crop)
    {
        return IsRipeStage(crop) && !IsFlowerPicked(crop);
    }

    /// <summary>Flor colhida e baga ausente: o novo caule está crescendo.</summary>
    internal static bool IsRegrowing(Crop crop)
    {
        return IsRipeStage(crop)
            && IsFlowerPicked(crop)
            && crop.fullyGrown.Value
            && crop.dayOfCurrentPhase.Value > 0;
    }

    /// <summary>Estágio visual da rebrota, de 0 (caule recém-brotado) a 3 (quase maduro).</summary>
    internal static int GetRegrowStage(Crop crop, int regrowDays)
    {
        int total = Math.Max(1, regrowDays);
        int elapsed = total - crop.dayOfCurrentPhase.Value;
        return Math.Clamp(elapsed * 4 / total, 0, 3);
    }

    /// <summary>
    /// Condição de "noite" para a flor: noite de verdade ou luar de um Ídolo Lunar sobre o tile.
    /// </summary>
    internal static bool IsNightAt(Crop crop, GameLocation location, Vector2 tile)
    {
        return EnvironmentalEffectManager.Instance?.IsNightFor(crop, location, tile)
            ?? Game1.timeOfDay >= EnvironmentalEffectManager.NightStartTime;
    }

    // ------------------------------------------------------------------
    // Eventos
    // ------------------------------------------------------------------

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        // O contador de rebrota é decrementado pelo próprio jogo. Quando chega a zero a planta
        // está madura de novo: o marcador é limpo para que a nova flor possa ser colhida.
        if (crop.modData.ContainsKey(FlowerPickedKey)
            && crop.fullyGrown.Value
            && crop.dayOfCurrentPhase.Value <= 0)
        {
            crop.modData.Remove(FlowerPickedKey);
        }
    }

    public override void ApplyPatches(IModHelper helper, IMonitor monitor, string modId)
    {
        LunarLotusPatches.Apply(helper, monitor, modId, this.regrowDays);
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
        Vector2 cropTile = cursorTile;
        foreach (Vector2 candidate in new[] { cursorTile, cursorTile + new Vector2(0, 1) })
        {
            if (location.terrainFeatures.TryGetValue(candidate, out TerrainFeature? feature)
                && feature is HoeDirt dirt
                && dirt.crop is Crop candidateCrop
                && candidateCrop.netSeedIndex.Value == this.seedId)
            {
                crop = candidateCrop;
                cropTile = candidate;
                break;
            }
        }

        if (crop == null)
            return;

        // A flor só existe na planta madura (não exige mais que a baga já tenha sido colhida)
        // e só pode ser colhida com a flor aberta, ou seja, a partir das 18h.
        if (crop.dead.Value
            || !IsNightAt(crop, location, cropTile)
            || !IsFlowerPresent(crop))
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

        crop.modData[FlowerPickedKey] = "1";

        // Baga já colhida antes: o contador vanilla de rebrota (que a colheita da baga iniciou)
        // é reiniciado para que o ciclo de quatro dias comece agora, junto com a flor ausente.
        // Se a baga ainda está na planta, a rebrota começa quando ela for colhida: o próprio
        // jogo zera o contador para RegrowDays nesse momento.
        if (crop.fullyGrown.Value && crop.dayOfCurrentPhase.Value > 0)
            crop.dayOfCurrentPhase.Value = this.regrowDays;

        location.playSound("harvest");
        Game1.player.animateOnce(279 + Game1.player.FacingDirection);
        Game1.player.canMove = false;
    }
}

/// <summary>
/// Desenha a planta madura do Lótus-Lunar por camadas independentes:
/// caule-base (coluna 6 do spritesheet) + baga + flor, ou os quatro quadros de rebrota.
///
/// O desenho vanilla é substituído (prefixo) somente para o lótus vivo na fase madura. O quadro
/// vanilla da coluna 7 (usado pelo jogo depois da colheita) não é mais mostrado, e o estado
/// visual passa a depender de baga/flor separadamente.
/// </summary>
internal static class LunarLotusPatches
{
    private const int BaseMatureColumn = 6;
    private const int FruitFrame = 0;
    private const int ClosedFlowerFrame = 1;
    private const int OpenFlowerFirstFrame = 2;

    private static IModHelper? helper;
    private static IMonitor? monitor;
    private static int regrowDays = 4;
    private static Harmony? harmony;

    private static Texture2D? plantTexture;
    private static Texture2D? layerTexture;
    private static Texture2D? regrowTexture;
    private static bool texturesFailed;

    public static void Apply(IModHelper modHelper, IMonitor modMonitor, string modId, int regrow)
    {
        if (harmony != null)
            return;

        helper = modHelper;
        monitor = modMonitor;
        regrowDays = regrow;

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
                    "[LunarLotus] Crop.draw não foi encontrado; a baga, a flor e a rebrota não serão desenhadas.",
                    LogLevel.Warn
                );
                return;
            }

            harmony = new Harmony($"{modId}.LunarLotus");
            harmony.Patch(
                original,
                prefix: new HarmonyMethod(typeof(LunarLotusPatches), nameof(DrawPrefix))
            );
        }
        catch (Exception ex)
        {
            harmony = null;
            monitor.Log($"[LunarLotus] Falha ao aplicar o patch visual: {ex}", LogLevel.Error);
        }
    }

    /// <returns>false quando o desenho vanilla deve ser pulado.</returns>
    private static bool DrawPrefix(Crop __instance, SpriteBatch __0, Vector2 __1, Color __2, float __3)
    {
        try
        {
            return DrawPrefixCore(__instance, __0, __1, __2, __3);
        }
        catch (Exception ex)
        {
            monitor?.Log($"[LunarLotus] Erro ao desenhar; usando o desenho padrão: {ex.Message}", LogLevel.Error);
            return true;
        }
    }

    private static bool DrawPrefixCore(Crop __instance, SpriteBatch __0, Vector2 __1, Color __2, float __3)
    {
        if (__instance.netSeedIndex.Value != LunarLotus.SeedItemId
            || __instance.dead.Value
            || !LunarLotusAbility.IsRipeStage(__instance))
        {
            return true; // fases de crescimento e planta morta: desenho vanilla
        }

        if (!LoadTextures())
            return true; // sem texturas: mantém o desenho vanilla em vez de sumir com a planta

        // Garante drawPosition/layerDepth atualizados para este tile antes de desenhar.
        __instance.updateDrawMath(__1);

        Vector2 position = Game1.GlobalToLocal(Game1.viewport, __instance.drawPosition);
        SpriteEffects effects = __instance.flip.Value
            ? SpriteEffects.FlipHorizontally
            : SpriteEffects.None;
        float depth = __instance.layerDepth;

        if (LunarLotusAbility.IsRegrowing(__instance))
        {
            // Rebrota: um quadro de caule por dia; baga e flor ainda não existem.
            int stage = LunarLotusAbility.GetRegrowStage(__instance, regrowDays);
            DrawFrame(__0, regrowTexture!, stage, position, __2, __3, depth, effects);
            return false;
        }

        // Planta madura: caule-base + baga (independente) + flor (independente).
        DrawFrame(__0, plantTexture!, BaseMatureColumn, position, __2, __3, depth, effects);

        if (LunarLotusAbility.IsFruitAvailable(__instance))
            DrawFrame(__0, layerTexture!, FruitFrame, position, __2, __3, depth, effects);

        if (LunarLotusAbility.IsFlowerPresent(__instance))
        {
            if (!LunarLotusAbility.IsNightAt(__instance, Game1.currentLocation, __1))
            {
                // Durante o dia (fora do luar) a flor permanece fechada.
                DrawFrame(__0, layerTexture!, ClosedFlowerFrame, position, __2, __3, depth, effects);
            }
            else
            {
                // A flor aberta alterna entre as duas células de animação a cada 500 ms.
                int frame = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 500.0
                    + __1.X * 13 + __1.Y * 7) % 2;
                DrawFrame(__0, layerTexture!, OpenFlowerFirstFrame + frame, position, __2, __3, depth, effects);
            }
        }

        return false;
    }

    private static void DrawFrame(
        SpriteBatch batch,
        Texture2D texture,
        int frame,
        Vector2 position,
        Color tint,
        float rotation,
        float layerDepth,
        SpriteEffects effects)
    {
        batch.Draw(
            texture,
            position,
            new Rectangle(frame * 16, 0, 16, 32),
            tint,
            rotation,
            new Vector2(8f, 24f),
            4f,
            effects,
            layerDepth
        );
    }

    private static bool LoadTextures()
    {
        if (plantTexture != null && layerTexture != null && regrowTexture != null)
            return true;

        if (texturesFailed || helper == null)
            return false;

        try
        {
            plantTexture ??= helper.ModContent.Load<Texture2D>("assets/LunarLotus_planta.png");
            layerTexture ??= helper.ModContent.Load<Texture2D>("assets/LunarLotus_camadas.png");
            regrowTexture ??= helper.ModContent.Load<Texture2D>("assets/LunarLotus_rebrota.png");
            return true;
        }
        catch (Exception ex)
        {
            texturesFailed = true;
            monitor?.Log($"[LunarLotus] Não foi possível carregar as texturas do Lótus-Lunar: {ex.Message}", LogLevel.Error);
            return false;
        }
    }
}
