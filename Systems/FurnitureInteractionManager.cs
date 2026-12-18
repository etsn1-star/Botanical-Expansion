namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Furniture.Abilities;
using HarmonyLib;
using System.Diagnostics.CodeAnalysis;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;

/// <summary>
/// Controla a interação em runtime dos móveis do mod.
/// As definições de móveis não registram eventos nem aplicam patches diretamente.
/// </summary>
public sealed class FurnitureInteractionManager
{
    public const string FixedKey = "Expedito.BotanicalExpansion_FixedFurniture";
    public const string FurnitureIdKey = "Expedito.BotanicalExpansion_FixedFurnitureId";

    private static FurnitureInteractionManager? activeInstance;

    private readonly FurnitureManager furnitureManager;
    private readonly Dictionary<string, int> dialogueCursorByFurniture = new();
    private bool eventsRegistered;
    private bool patchesRegistered;

    public FurnitureInteractionManager(FurnitureManager furnitureManager)
    {
        this.furnitureManager = furnitureManager
            ?? throw new ArgumentNullException(nameof(furnitureManager));
    }

    public void RegisterEvents(IModHelper helper)
    {
        ArgumentNullException.ThrowIfNull(helper);
        activeInstance = this;

        if (this.eventsRegistered)
            return;

        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        this.eventsRegistered = true;
    }

    public void ApplyPatches(IMonitor monitor, string modId)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("Mod ID is required.", nameof(modId));

        activeInstance = this;
        if (this.patchesRegistered)
            return;

        var canBeRemoved = AccessTools.Method(
            typeof(Furniture),
            "canBeRemoved",
            new[] { typeof(Farmer) });
        var checkForAction = AccessTools.Method(
            typeof(Furniture),
            nameof(Furniture.checkForAction),
            new[] { typeof(Farmer), typeof(bool) });

        if (canBeRemoved == null || checkForAction == null)
        {
            monitor.Log(
                "Não foi possível localizar os métodos de interação de Furniture. " +
                "Os móveis fixos continuarão registrados, mas a proteção/interação não será aplicada.",
                LogLevel.Error);
            return;
        }

        var harmony = new Harmony($"{modId}.FurnitureInteractions");
        harmony.Patch(
            original: canBeRemoved,
            prefix: new HarmonyMethod(
                typeof(FurnitureInteractionManager),
                nameof(Furniture_CanBeRemoved_Prefix)));
        harmony.Patch(
            original: checkForAction,
            prefix: new HarmonyMethod(
                typeof(FurnitureInteractionManager),
                nameof(Furniture_CheckForAction_Prefix)));

        this.patchesRegistered = true;
        monitor.Log("Interações de móveis botânicos registradas.", LogLevel.Debug);
    }

    /// <summary>Marca uma instância colocada no mundo como decorativo fixo.</summary>
    public static void MarkAsFixed(Furniture furniture, string furnitureId)
    {
        ArgumentNullException.ThrowIfNull(furniture);
        if (string.IsNullOrWhiteSpace(furnitureId))
            throw new ArgumentException("Furniture ID is required.", nameof(furnitureId));

        furniture.modData[FixedKey] = "true";
        furniture.modData[FurnitureIdKey] = furnitureId;
    }

    private static bool Furniture_CanBeRemoved_Prefix(
        Furniture __instance,
        Farmer who,
        ref bool __result)
    {
        if (!TryGetFixedAbility(__instance, out _))
            return true;

        __result = false;
        return false;
    }

    private static bool Furniture_CheckForAction_Prefix(
        Furniture __instance,
        Farmer who,
        bool justCheckingForActivity,
        ref bool __result)
    {
        if (!TryGetFixedAbility(__instance, out FixedDecorAbility? ability))
            return true;

        if (justCheckingForActivity)
        {
            __result = true;
            return false;
        }

        activeInstance?.ShowDialogue(__instance, who, ability);
        __result = true;
        return false;
    }

    private static bool TryGetFixedAbility(
        Furniture furniture,
        [NotNullWhen(true)] out FixedDecorAbility? ability)
    {
        ability = null;
        if (activeInstance == null
            || !furniture.modData.TryGetValue(FixedKey, out string? isFixed)
            || !string.Equals(isFixed, "true", StringComparison.Ordinal))
        {
            return false;
        }

        furniture.modData.TryGetValue(FurnitureIdKey, out string? furnitureId);
        furnitureId ??= furniture.ItemId;

        if (!activeInstance.furnitureManager.TryGetFurniture(
            furnitureId,
            out var definition))
        {
            return false;
        }

        ability = definition?.Ability as FixedDecorAbility;
        return ability != null;
    }

    private void ShowDialogue(
        Furniture furniture,
        Farmer who,
        FixedDecorAbility ability)
    {
        string locationName = Game1.currentLocation?.NameOrUniqueName ?? "UnknownLocation";
        string key = $"{who.UniqueMultiplayerID}:{locationName}:{furniture.ItemId}:" +
            $"{(int)furniture.TileLocation.X},{(int)furniture.TileLocation.Y}";

        this.dialogueCursorByFurniture.TryGetValue(key, out int index);
        string message = ability.Messages[index % ability.Messages.Count];
        this.dialogueCursorByFurniture[key] = index + 1;

        Game1.drawObjectDialogue(message);
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.dialogueCursorByFurniture.Clear();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.dialogueCursorByFurniture.Clear();
    }
}
