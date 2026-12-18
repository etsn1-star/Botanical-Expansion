namespace BotanicalExpansion.NPCs.Systems;

using StardewModdingAPI;
using StardewValley;

/// <summary>Registra comandos de diagnóstico dos NPCs; não participa do carregamento de assets.</summary>
public sealed class NPCConsoleManager
{
    private readonly NPCManager npcManager;

    public NPCConsoleManager(NPCManager npcManager)
    {
        this.npcManager = npcManager ?? throw new ArgumentNullException(nameof(npcManager));
    }

    public void RegisterCommands(IModHelper helper, IMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(helper);
        ArgumentNullException.ThrowIfNull(monitor);

        helper.ConsoleCommands.Add(
            "check_npc",
            "Verifica o estado e os diálogos carregados de um NPC do mod.",
            (_, args) =>
            {
                string npcName = args.Length > 0
                    ? args[0]
                    : this.npcManager.NPCs.FirstOrDefault()?.Id ?? "BotanicalBrother";

                NPC? npc = Game1.getCharacterFromName(npcName);
                if (npc == null)
                {
                    monitor.Log($"NPC '{npcName}' não encontrado no mundo.", LogLevel.Error);
                    return;
                }

                monitor.Log(
                    $"Local: {npc.currentLocation?.Name}, Tile: {npc.Tile}, " +
                    $"Invisible: {npc.IsInvisible}, CanSocialize: {npc.CanSocialize}",
                    LogLevel.Info);
                monitor.Log($"Qtd. diálogos carregados: {npc.Dialogue?.Count ?? 0}", LogLevel.Info);

                if (npc.Dialogue == null)
                    return;

                foreach (var pair in npc.Dialogue)
                    monitor.Log($"  [{pair.Key}] = {pair.Value}", LogLevel.Info);
            });
    }
}
