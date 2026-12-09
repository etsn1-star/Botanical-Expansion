namespace BotanicalExpansion.NPCs.Systems;

using BotanicalExpansion.NPCData;
using BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCs.Storyline;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Characters;

/// <summary>
/// Publica para o jogo tudo que descreve os NPCs: dados em Data/Characters, texturas de mundo e
/// retratos, gostos de presente e os arquivos de diálogo/agenda/eventos da pasta NPCs/.
/// Para os conteúdos em JSON, arquivo ausente ou vazio vira um asset vazio (o NPC funciona sem conteúdo ainda).
/// </summary>
public class NPCAssetManager
{
    /// <summary>Eventos compartilhados pelos NPCs. Formato: { "Local": { "ID/precondições": "script" } }.</summary>
    private const string SharedEventsFile = "NPCs/Events/Shared/SiblingEvents.json";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly NPCManager npcManager;
    private readonly SiblingsStorylineManager storyline;

    public NPCAssetManager(IModHelper helper, IMonitor monitor, NPCManager npcManager, SiblingsStorylineManager storyline)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.npcManager = npcManager;
        this.storyline = storyline;

        helper.Events.Content.AssetRequested += this.OnAssetRequested;

        helper.ConsoleCommands.Add("check_npc", "Verifica diálogo do NPC", (_, args) =>
{
    NPC npc = Game1.getCharacterFromName("BotanicalBrother");
    if (npc == null)
    {
        this.monitor.Log("NPC não encontrado no mundo!", LogLevel.Error);
        return;
    }

    this.monitor.Log($"Local: {npc.currentLocation?.Name}, Tile: {npc.Tile}, Invisible: {npc.IsInvisible}, CanSocialize: {npc.CanSocialize}", LogLevel.Info);
    this.monitor.Log($"Qtd diálogos carregados: {npc.Dialogue?.Count ?? 0}", LogLevel.Info);

    if (npc.Dialogue != null)
        foreach (var pair in npc.Dialogue)
            this.monitor.Log($"  [{pair.Key}] = {pair.Value}", LogLevel.Info);
});

    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        IAssetName name = e.NameWithoutLocale;

        if (name.IsEquivalentTo("Data/Characters"))
        {
            e.Edit(this.EditCharacters);
            return;
        }

        if (name.IsEquivalentTo("Data/NPCGiftTastes"))
        {
            e.Edit(this.EditGiftTastes);
            return;
        }

        if (name.IsEquivalentTo("Data/EngagementDialogue"))
        {
            e.Edit(this.EditEngagementDialogue);
            return;
        }

        if (name.StartsWith("Data/Events/"))
        {
            string location = name.BaseName["Data/Events/".Length..];
            e.Edit(asset => this.EditSharedEvents(asset, location));
            return;
        }

        foreach (BotanicalNPC npc in this.npcManager.NPCs)
        {
            NPCContentData content = npc.Definition.Content;

            if (name.IsEquivalentTo($"Characters/{npc.Id}"))
                e.LoadFromModFile<Texture2D>(NPCContentData.SpritesPath(npc.Id), AssetLoadPriority.Medium);
            else if (name.IsEquivalentTo($"Portraits/{npc.Id}"))
                e.LoadFromModFile<Texture2D>(NPCContentData.PortraitsPath(npc.Id), AssetLoadPriority.Medium);
            else if (name.IsEquivalentTo($"Characters/Dialogue/{npc.Id}"))
                e.LoadFrom(() => this.ReadDictionary(content.DefaultDialoguePath), AssetLoadPriority.Medium);
            else if (name.IsEquivalentTo($"Characters/Dialogue/MarriageDialogue{npc.Id}"))
                e.LoadFrom(() => this.ReadDictionary(content.MarriageDialoguePath), AssetLoadPriority.Medium);
            else if (name.IsEquivalentTo($"Characters/schedules/{npc.Id}"))
                e.LoadFrom(() => this.ReadDictionary(content.SchedulePath), AssetLoadPriority.Medium);
            else
                continue;

            return;
        }
        
    }

    // ------------------------------------------------------------------
    // Data/Characters
    // ------------------------------------------------------------------

    private void EditCharacters(IAssetData asset)
    {
        var characters = asset.AsDictionary<string, CharacterData>().Data;

        foreach (BotanicalNPC npc in this.npcManager.NPCs)
        {
            NPCIdentityData identity = npc.Definition.Identity;
            NPCSpawnData spawn = npc.Definition.Spawn;
            (Season season, int day) = this.ResolveBirthday(identity);

            characters[npc.Id] = new CharacterData
            {
                DisplayName = identity.DisplayName,
                BirthSeason = season,
                BirthDay = day,
                HomeRegion = "Other",
                Gender = identity.Gender,
                CanBeRomanced = identity.CanBeRomanced,
                IntroductionsQuest = false,

                // Condição de existência: o jogo só cria o NPC quando a narrativa a libera.
                UnlockConditions = npc.Definition.Unlock.Condition,
                SpawnIfMissing = true,

                Home = new List<CharacterHomeData>
                {
                    new CharacterHomeData
                    {
                        Id = "Default",
                        Location = spawn.Location,
                        Tile = spawn.Tile,
                        Direction = spawn.Direction
                    }
                }
            };
        }
    }

    /// <summary>
    /// Aniversário fixo, ou (regra OnUnlock) a data em que a narrativa fez o NPC surgir.
    /// Antes do surgimento o NPC não existe: o valor provisório nunca é exibido.
    /// </summary>
    private (Season Season, int Day) ResolveBirthday(NPCIdentityData identity)
    {
        if (identity.BirthdayRule == NPCBirthdayRule.Fixed)
            return (identity.BirthSeason!.Value, identity.BirthDay!.Value);

        SiblingsStorylineState state = this.storyline.State;
        if (state.BirthSeason != null && state.BirthDay >= 1)
            return (state.BirthSeason.Value, state.BirthDay);

        return (Season.Spring, 1);
    }

    // ------------------------------------------------------------------
    // Presentes, diálogos de noivado e eventos
    // ------------------------------------------------------------------

    private void EditGiftTastes(IAssetData asset)
    {
        var tastes = asset.AsDictionary<string, string>().Data;

        foreach (BotanicalNPC npc in this.npcManager.NPCs)
        {
            NPCGiftData gifts = npc.Definition.Gifts;
            bool hasAny = new[] { gifts.Love, gifts.Like, gifts.Dislike, gifts.Hate, gifts.Neutral }
                .Any(list => !string.IsNullOrWhiteSpace(list));

            if (!hasAny)
                continue; // sem preferências definidas, vale o comportamento padrão do jogo

            // Formato do jogo: texto/itens para amado, gostado, não gostado, odiado e neutro. Textos vazios usam o padrão.
            tastes[npc.Id] = $"/{gifts.Love}//{gifts.Like}//{gifts.Dislike}//{gifts.Hate}//{gifts.Neutral}";
        }
    }

    private void EditEngagementDialogue(IAssetData asset)
    {
        var engagement = asset.AsDictionary<string, string>().Data;

        foreach (BotanicalNPC npc in this.npcManager.NPCs)
        {
            foreach ((string key, string text) in this.ReadDictionary(npc.Definition.Content.EngagementDialoguePath))
                engagement[key] = text;
        }
    }

    private void EditSharedEvents(IAssetData asset, string location)
    {
        Dictionary<string, Dictionary<string, string>>? byLocation = this.ReadJson<Dictionary<string, Dictionary<string, string>>>(SharedEventsFile);
        if (byLocation == null || !byLocation.TryGetValue(location, out Dictionary<string, string>? events))
            return;

        var data = asset.AsDictionary<string, string>().Data;
        foreach ((string key, string script) in events)
            data[key] = script;
    }

    // ------------------------------------------------------------------
    // Leitura de JSON
    // ------------------------------------------------------------------

    private Dictionary<string, string> ReadDictionary(string path)
    {
        return this.ReadJson<Dictionary<string, string>>(path) ?? new Dictionary<string, string>();
    }

      private T? ReadJson<T>(string path) where T : class
    {
        string fullPath = Path.Combine(this.helper.DirectoryPath, path);
        if (!File.Exists(fullPath))
        {
            this.monitor.Log($"[NPC] Arquivo NÃO ENCONTRADO: {fullPath}", LogLevel.Warn);
            return null;
        }

        try
        {
            return this.helper.Data.ReadJsonFile<T>(path);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"[NPC] Erro de sintaxe em '{path}': {ex.Message}", LogLevel.Warn);
            return null;
        }
    }


    
}
