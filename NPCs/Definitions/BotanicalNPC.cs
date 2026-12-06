namespace BotanicalExpansion.NPCs.Definitions;

public abstract class BotanicalNPC
{
    public string Id { get; }
    public NPCDefinition Definition { get; }

    public string DisplayName => this.Definition.Identity.DisplayName;

    protected BotanicalNPC(string id, NPCDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("O ID do NPC não pode ser vazio.", nameof(id));

        this.Id = id;
        this.Definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }
}