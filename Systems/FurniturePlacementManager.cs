namespace BotanicalExpansion.Systems;

using System.Globalization;
using BotanicalExpansion.Furniture;
using BotanicalExpansion.Furniture.Abilities;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

/// <summary>
/// Registra o comando de cutscene usado para instanciar Furniture real no mundo.
/// A colocação é separada do catálogo (FurnitureManager) e da interação (FurnitureInteractionManager).
/// </summary>
public sealed class FurniturePlacementManager
{
    private const string EventCommandName = "botanicalAddFurniture";

    private readonly FurnitureManager furnitureManager;
    private readonly IMonitor monitor;
    private bool eventCommandRegistered;

    public FurniturePlacementManager(FurnitureManager furnitureManager, IMonitor monitor)
    {
        this.furnitureManager = furnitureManager
            ?? throw new ArgumentNullException(nameof(furnitureManager));
        this.monitor = monitor
            ?? throw new ArgumentNullException(nameof(monitor));
    }

    /// <summary>Registra o comando customizado usado nos scripts de eventos.</summary>
    public void RegisterEventCommands()
    {
        if (this.eventCommandRegistered)
            return;

        Event.RegisterCommand(EventCommandName, this.AddFurnitureFromEvent);
        this.eventCommandRegistered = true;

        this.monitor.Log(
            $"Comando de evento '{EventCommandName}' registrado.",
            LogLevel.Trace);
    }

    /// <summary>
    /// Sintaxe no evento:
    /// <c>botanicalAddFurniture &lt;x&gt; &lt;y&gt; (F)&lt;FurnitureId&gt;</c>
    /// Exemplo:
    /// <c>botanicalAddFurniture 5 14 (F)Expedito.BotanicalExpansion_WizardSeedPotDecor</c>
    /// </summary>
    private void AddFurnitureFromEvent(Event @event, string[] args, EventContext context)
    {
        if (args.Length < 4
            || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int requestedX)
            || !int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int requestedY))
        {
            context.LogErrorAndSkip(
                $"Uso inválido de {EventCommandName}. Sintaxe: {EventCommandName} <x> <y> (F)<FurnitureId>.");
            return;
        }

        string qualifiedFurnitureId = args[3];
        const string furnitureTypePrefix = "(F)";

        if (!qualifiedFurnitureId.StartsWith(furnitureTypePrefix, StringComparison.Ordinal))
        {
            context.LogErrorAndSkip(
                $"O ID '{qualifiedFurnitureId}' não é um Furniture qualificado. Use o prefixo (F).");
            return;
        }

        string furnitureId = qualifiedFurnitureId[furnitureTypePrefix.Length..];

        if (!this.furnitureManager.TryGetFurniture(furnitureId, out BotanicalFurniture? definition)
            || definition is null)
        {
            context.LogErrorAndSkip(
                $"O Furniture '{furnitureId}' não está registrado no FurnitureManager.");
            return;
        }

        if (definition.Ability is not FixedDecorAbility)
        {
            context.LogErrorAndSkip(
                $"O Furniture '{furnitureId}' não possui uma FixedDecorAbility e não pode ser colocado por este comando de cena.");
            return;
        }

        // Respeita os deslocamentos de tiles aplicados pelo Event, como os comandos nativos.
        int tileX = @event.OffsetTileX(requestedX);
        int tileY = @event.OffsetTileY(requestedY);
        var targetTile = new Microsoft.Xna.Framework.Vector2(tileX, tileY);

        // Evita duplicação caso o mesmo evento seja disparado novamente durante testes.
        Furniture? existingFurniture = context.Location.furniture.FirstOrDefault(furniture =>
            string.Equals(furniture.ItemId, furnitureId, StringComparison.OrdinalIgnoreCase)
            && furniture.TileLocation == targetTile);

        if (existingFurniture is not null)
        {
            FurnitureInteractionManager.MarkAsFixed(existingFurniture, furnitureId);
            @event.CurrentCommand++;
            return;
        }

        try
        {
            Furniture furniture = ItemRegistry.Create<Furniture>(qualifiedFurnitureId);
            furniture.SetPlacement(tileX, tileY, 0);

            context.Location.furniture.Add(furniture);
            FurnitureInteractionManager.MarkAsFixed(furniture, furnitureId);

            this.monitor.Log(
                $"Furniture '{furnitureId}' colocado em {context.Location.NameOrUniqueName} ({tileX}, {tileY}).",
                LogLevel.Debug);

            @event.CurrentCommand++;
        }
        catch (Exception ex)
        {
            this.monitor.Log(
                $"Falha ao colocar o Furniture '{furnitureId}' na cutscene: {ex}",
                LogLevel.Error);
            context.LogErrorAndSkip(
                $"Não foi possível colocar o Furniture '{furnitureId}'. Consulte o log do SMAPI.");
        }
    }
}
