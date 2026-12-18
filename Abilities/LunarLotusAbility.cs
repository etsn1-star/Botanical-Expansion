namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.EnvironmentalEffects;
using BotanicalExpansion.Plants;
using Microsoft.Xna.Framework;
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
        LunarLotusPatches.Apply(monitor, modId, this.regrowDays);
    }

    public override bool OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree)
            return false;

        // A flor usa a interação normal (botão de ação), não o uso de ferramenta.
        if (!e.Button.IsActionButton())
            return false;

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
            return false;

        // A flor só existe na planta madura (não exige mais que a baga já tenha sido colhida)
        // e só pode ser colhida com a flor aberta, ou seja, a partir das 18h.
        if (crop.dead.Value
            || !IsNightAt(crop, location, cropTile)
            || !IsFlowerPresent(crop))
        {
            return false;
        }

        // A flor tem prioridade nesta interação noturna. Se a baga também estiver madura,
        // ela continua na planta e poderá ser recolhida na próxima interação.
        StardewValley.Object flower = ItemRegistry.Create<StardewValley.Object>(
            $"(O){LunarLotus.FlowerItemId}"
        );

        if (!Game1.player.addItemToInventoryBool(flower))
        {
            Game1.showRedMessage("Seu inventário está cheio.");
            return true;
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
        return true;
    }
}
