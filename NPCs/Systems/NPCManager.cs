namespace BotanicalExpansion.NPCs.Systems;

using BotanicalExpansion.NPCs.Characters;
using BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCs.Residences;

/// <summary>Registra e consulta os NPCs do mod. Para adicionar um NPC, registre-o em <see cref="RegisterNPCs"/>.</summary>
public class NPCManager
{
    private readonly List<BotanicalNPC> npcs = new();
    private readonly Dictionary<string, BotanicalNPC> npcsById =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<BotanicalNPC> NPCs => this.npcs;

    /// <summary>Residências usadas pelos NPCs (cada uma é um local próprio no jogo).</summary>
    public IReadOnlyList<ResidenceDefinition> Residences { get; } = new[] { SiblingsHouse.Definition };

    public string HouseLocationName => SiblingsHouse.LocationName;

    public NPCManager()
    {
        this.RegisterNPCs();
    }

    private void RegisterNPCs()
    {
        this.AddNPC(new Brother());
        this.AddNPC(new Sister());
    }

    private void AddNPC(BotanicalNPC npc)
    {
        ArgumentNullException.ThrowIfNull(npc);

        if (!this.npcsById.TryAdd(npc.Id, npc))
            throw new InvalidOperationException($"Já existe um NPC registrado com o ID '{npc.Id}'.");

        this.npcs.Add(npc);
    }

    public bool TryGetNPC(string? id, out BotanicalNPC? npc)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            npc = null;
            return false;
        }

        return this.npcsById.TryGetValue(id, out npc);
    }
}
