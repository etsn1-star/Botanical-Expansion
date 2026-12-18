namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Objects;
using BotanicalExpansion.Plants;
using StardewModdingAPI;

/// <summary>
/// Instala os patches Harmony das habilidades do mod.
/// Não registra eventos SMAPI nem carrega assets; apenas coordena os patches.
/// </summary>
public sealed class AbilityPatchManager
{
    private readonly PlantManager plantManager;
    private readonly ObjectManager objectManager;
    private readonly FurnitureInteractionManager furnitureInteractionManager;
    private bool patchesApplied;

    public AbilityPatchManager(
        PlantManager plantManager,
        ObjectManager objectManager,
        FurnitureInteractionManager furnitureInteractionManager)
    {
        this.plantManager = plantManager
            ?? throw new ArgumentNullException(nameof(plantManager));
        this.objectManager = objectManager
            ?? throw new ArgumentNullException(nameof(objectManager));
        this.furnitureInteractionManager = furnitureInteractionManager
            ?? throw new ArgumentNullException(nameof(furnitureInteractionManager));
    }

    public void ApplyPatches(IModHelper helper, IMonitor monitor, string modId)
    {
        ArgumentNullException.ThrowIfNull(helper);
        ArgumentNullException.ThrowIfNull(monitor);
        if (string.IsNullOrWhiteSpace(modId))
            throw new ArgumentException("Mod ID is required.", nameof(modId));

        if (this.patchesApplied)
            return;

        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            try
            {
                plant.Ability?.ApplyPatches(helper, monitor, modId);
            }
            catch (Exception ex)
            {
                monitor.Log(
                    $"Falha ao instalar os patches da planta '{plant.Id}': {ex}",
                    LogLevel.Error);
            }
        }

        foreach (BotanicalObject botanicalObject in this.objectManager.Objects)
        {
            try
            {
                botanicalObject.Ability?.ApplyPatches(monitor, modId);
            }
            catch (Exception ex)
            {
                monitor.Log(
                    $"Falha ao instalar os patches do objeto '{botanicalObject.Id}': {ex}",
                    LogLevel.Error);
            }
        }

        try
        {
            this.furnitureInteractionManager.ApplyPatches(monitor, modId);
        }
        catch (Exception ex)
        {
            monitor.Log(
                $"Falha ao instalar os patches dos móveis: {ex}",
                LogLevel.Error);
        }

        this.patchesApplied = true;
    }
}
