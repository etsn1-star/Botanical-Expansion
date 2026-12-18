namespace BotanicalExpansion.Abilities;

using StardewValley;
using StardewValley.TerrainFeatures;

public sealed class InsectivoraFeedingService
{
    public const string BugMeatQualifiedId = "(O)684";

    private readonly string essenceItemId;

    public InsectivoraFeedingService(string essenceItemId)
    {
        this.essenceItemId = string.IsNullOrWhiteSpace(essenceItemId)
            ? throw new ArgumentNullException(nameof(essenceItemId))
            : essenceItemId;
    }

    public bool TryFeed(Farmer player, Crop crop, HoeDirt dirt, InsectivoraState state)
    {
        int available = player.Items.CountId(BugMeatQualifiedId);
        if (available < InsectivoraState.RequiredBugMeatCount)
        {
            Game1.addHUDMessage(new HUDMessage(
                $"A Insectívora precisa de {InsectivoraState.RequiredBugMeatCount} carnes de inseto ({available}/{InsectivoraState.RequiredBugMeatCount}).",
                HUDMessage.error_type));
            return false;
        }

        player.Items.ReduceId(BugMeatQualifiedId, InsectivoraState.RequiredBugMeatCount);
        state.StartDigestion();
        state.Save(crop);

        // Mantém a planta adulta e viva sem acionar colheita/destruição.
        KeepPlantIntact(crop, dirt);

        Game1.playSound("eat");
        Game1.addHUDMessage(new HUDMessage(
            $"A Insectívora engoliu as carnes e iniciará a digestão ({InsectivoraState.DigestionDurationDays} dias).",
            HUDMessage.newQuest_type));
        return true;
    }

    public bool TryCollectEssence(Farmer player, GameLocation location, Crop crop, HoeDirt dirt, InsectivoraState state)
    {
        Item essence = ItemRegistry.Create(this.essenceItemId, 1);

        if (!player.addItemToInventoryBool(essence))
        {
            Game1.createItemDebris(essence, dirt.Tile * Game1.tileSize, -1, location);
        }

        state.ResetAfterEssenceCollected();
        state.Save(crop);

        // Garante que a planta permaneça no solo até o fim da estação ou remoção manual.
        KeepPlantIntact(crop, dirt);

        Game1.playSound("getNewSpecialItem");
        Game1.addHUDMessage(new HUDMessage(
            "Você coletou a Essência Entomológica. A Insectívora aguarda nova alimentação.",
            HUDMessage.achievement_type));
        return true;
    }

    public static void KeepPlantIntact(Crop crop, HoeDirt dirt)
    {
        int adultPhase = Math.Max(0, crop.phaseDays.Count - 1);
        crop.dead.Value = false;
        crop.forageCrop.Value = false;
        crop.currentPhase.Value = adultPhase;
        crop.dayOfCurrentPhase.Value = 1;
        dirt.crop ??= crop;
        crop.updateDrawMath(dirt.Tile);
    }
}
