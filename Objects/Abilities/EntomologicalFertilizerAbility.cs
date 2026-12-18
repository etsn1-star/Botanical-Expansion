namespace BotanicalExpansion.Objects.Abilities;

using BotanicalExpansion.Objects.Definitions;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Objects;

/// <summary>
/// Aplica o adubo à terra e executa seus efeitos após uma colheita bem-sucedida.
/// O EventManager encaminha ButtonPressed; o patch Harmony observa Crop.harvest.
/// </summary>
public sealed class EntomologicalFertilizerAbility : ObjectAbility
{
    public const string AppliedModDataKey =
        "Expedito.BotanicalExpansion_EntomologicalFertilizerApplied";

    public override void ApplyPatches(IMonitor monitor, string modId)
    {
        EntomologicalFertilizerHarvestPatch.Apply(monitor, modId);
    }

    public override bool OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree
            || Game1.activeClickableMenu != null
            || !e.Button.IsUseToolButton())
        {
            return false;
        }

        Farmer player = Game1.player;
        StardewValley.Object? held = player.ActiveObject;
        if (held == null || held.QualifiedItemId != $"(O){EntomologicalFertilizer.ObjectId}")
            return false;

        // GrabTile respeita o alvo de interação do controle, inclusive quando o cursor
        // lógico está limitado à distância de alcance do jogador.
        Vector2 tile = e.Cursor.GrabTile;

        GameLocation location = Game1.currentLocation;
        if (!TryGetHoeDirt(location, tile, out HoeDirt? dirt) || dirt == null)
            return false;
        // O item é tratado por esta habilidade, não pelo fluxo vanilla de fertilizantes.
        if (dirt.modData.ContainsKey(AppliedModDataKey))
        {
            Game1.addHUDMessage(new HUDMessage(
                "Este solo já possui Adubo Entomológico aplicado.",
                HUDMessage.error_type));
            return true;
        }

        // A propriedade fica na terra, não apenas na Crop, para também valer quando
        // o adubo é aplicado antes do plantio e para persistir entre colheitas de rebrota.
        dirt.modData[AppliedModDataKey] = "true";
        player.reduceActiveItemByOne();

        location.playSound("dirtyHit");
        Game1.addHUDMessage(new HUDMessage(
            "Adubo Entomológico aplicado! A próxima colheita pode render itens extras.",
            HUDMessage.newQuest_type));
        return true;
    }

    private static bool TryGetHoeDirt(GameLocation location, Vector2 tile, out HoeDirt? dirt)
    {
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature)
            && feature is HoeDirt groundDirt)
        {
            dirt = groundDirt;
            return true;
        }

        // Vasos de jardim guardam sua própria instância de HoeDirt dentro do objeto.
        if (location.objects.TryGetValue(tile, out StardewValley.Object? placedObject)
            && placedObject is IndoorPot pot)
        {
            dirt = pot.hoeDirt.Value;
            return dirt != null;
        }

        dirt = null;
        return false;
    }


}
