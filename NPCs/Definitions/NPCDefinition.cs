namespace BotanicalExpansion.NPCs.Definitions;

using BotanicalExpansion.NPCData;

public class NPCDefinition
{
    public NPCIdentityData Identity { get; }
    public NPCSpawnData Spawn { get; }
    public NPCContentData Content { get; }
    public NPCUnlockData Unlock { get; }
    public NPCGiftData Gifts { get; }

    public NPCDefinition(
        NPCIdentityData identity,
        NPCSpawnData spawn,
        NPCContentData content,
        NPCUnlockData? unlock = null,
        NPCGiftData? gifts = null)
    {
        this.Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        this.Spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
        this.Content = content ?? throw new ArgumentNullException(nameof(content));
        this.Unlock = unlock ?? new NPCUnlockData();
        this.Gifts = gifts ?? new NPCGiftData();
    }
}
