namespace BotanicalExpansion.NPCData;

/// <summary>
/// Onde ficam os arquivos de conteúdo do NPC no mod. Os caminhos seguem a estrutura já existente
/// em NPCs/Dialogues, NPCs/Schedules e assets/.
/// </summary>
public sealed class NPCContentData
{
    /// <summary>Nome da pasta do NPC dentro de Dialogues/Characters e Schedules/Characters (ex.: "Brother").</summary>
    public string Folder { get; }

    public NPCContentData(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("A pasta de conteúdo do NPC não pode ser vazia.", nameof(folder));

        this.Folder = folder;
    }

    public string DefaultDialoguePath => $"NPCs/Dialogues/Characters/{this.Folder}/Default.json";
    public string MarriageDialoguePath => $"NPCs/Dialogues/Characters/{this.Folder}/Marriage.json";
    public string EngagementDialoguePath => $"NPCs/Dialogues/Characters/{this.Folder}/Engagement.json";
    public string SchedulePath => $"NPCs/Schedules/Characters/{this.Folder}.json";

    /// <summary>Caminho do spritesheet de mundo do NPC (convenção: assets/{id}_sprites.png).</summary>
    public static string SpritesPath(string npcId) => $"assets/{npcId}_sprites.png";

    /// <summary>Caminho dos retratos do NPC (convenção: assets/{id}_retratos.png).</summary>
    public static string PortraitsPath(string npcId) => $"assets/{npcId}_retratos.png";
}
