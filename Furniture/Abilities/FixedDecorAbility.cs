namespace BotanicalExpansion.Furniture.Abilities;

using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

public sealed class FixedDecorAbility : FurnitureAbility
{
    public const string FixedKey = "Expedito.BotanicalExpansion_FixedFurniture";
    public const string DecorIdKey = "Expedito.BotanicalExpansion_FixedFurnitureId";

    private static readonly Dictionary<string, string[]> MessagesById = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, int> CursorByTile = new();
    private static bool patched;

    public FixedDecorAbility(string furnitureId, params string[] messages)
    {
        if (string.IsNullOrWhiteSpace(furnitureId))
            throw new ArgumentException("Furniture ID is required.", nameof(furnitureId));

        MessagesById[furnitureId] = messages.Length > 0
            ? messages
            : new[] { "Uma peça antiga fixada ao chão. Não parece possível removê-la." };
    }

    public override void RegisterEvents(IModHelper helper, IMonitor monitor, string modId)
    {
        if (patched)
            return;

        patched = true;
        var harmony = new Harmony($"{modId}.FixedFurniture");

        harmony.Patch(
            original: AccessTools.Method(typeof(Furniture), nameof(Furniture.checkForAction)),
            prefix: new HarmonyMethod(typeof(FixedDecorAbility), nameof(Furniture_CheckForAction_Prefix))
        );

        harmony.Patch(
            original: AccessTools.Method(typeof(Furniture), nameof(Furniture.clicked)),
            prefix: new HarmonyMethod(typeof(FixedDecorAbility), nameof(Furniture_Clicked_Prefix))
        );
    }

    public static void MarkAsFixed(Furniture furniture, string furnitureId)
    {
        furniture.modData[FixedKey] = "true";
        furniture.modData[DecorIdKey] = furnitureId;
    }

    private static bool TryGetFixedId(Furniture? furniture, out string furnitureId)
    {
        furnitureId = string.Empty;
        if (furniture == null)
            return false;

        if (!furniture.modData.TryGetValue(FixedKey, out string? flag) || flag != "true")
            return false;

        furniture.modData.TryGetValue(DecorIdKey, out string? id);
        furnitureId = id ?? furniture.ItemId;
        return true;
    }

    private static bool Furniture_Clicked_Prefix(Furniture __instance, Farmer who, ref bool __result)
    {
        if (!TryGetFixedId(__instance, out string furnitureId))
            return true;

        ShowDialogue(__instance, who, furnitureId);
        __result = true;
        return false;
    }

    private static bool Furniture_CheckForAction_Prefix(
        Furniture __instance,
        Farmer who,
        bool justCheckingForActivity,
        ref bool __result)
    {
        if (!TryGetFixedId(__instance, out string furnitureId))
            return true;

        if (justCheckingForActivity)
        {
            __result = true;
            return false;
        }

        ShowDialogue(__instance, who, furnitureId);
        __result = true;
        return false;
    }

    private static void ShowDialogue(Furniture furniture, Farmer who, string furnitureId)
    {
        string[] lines = MessagesById.TryGetValue(furnitureId, out string[]? found)
            ? found
            : new[] { "Parece firmemente fixado ao chão." };

        string key = $"{who.UniqueMultiplayerID}:{furnitureId}:{furniture.TileLocation.X},{furniture.TileLocation.Y}";
        CursorByTile.TryGetValue(key, out int index);
        string line = lines[index % lines.Length];
        CursorByTile[key] = index + 1;

        Game1.drawObjectDialogue(line);
    }
}
