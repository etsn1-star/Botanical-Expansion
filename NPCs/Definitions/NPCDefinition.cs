namespace BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCData;
public class NPCDefinition
{
    public NPCIdentityData Identity { get; }
    public NPCSpawnData Spawn { get; }
    public NPCGiftData Gifts { get; }

    public NPCDefinition(
        NPCIdentityData identity,
        NPCSpawnData spawn,
        NPCGiftData? gifts = null)
    {
        this.Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        this.Spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
        this.Gifts = gifts ?? new NPCGiftData();
    }
}