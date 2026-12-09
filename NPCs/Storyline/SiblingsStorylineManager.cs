namespace BotanicalExpansion.NPCs.Storyline;

using BotanicalExpansion.NPCs.Definitions;
using BotanicalExpansion.NPCs.Systems;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

/// <summary>
/// Controla a sequência narrativa do Mago e dos irmãos: cartas, cenas e o momento exato
/// em que os NPCs passam a existir. As cenas em si (eventos) serão escritas depois: este gerenciador
/// só observa que elas terminaram (pelos IDs de evento abaixo) e libera a etapa seguinte.
///
/// Fluxo: conhecer o Mago → (2 a 3 dias) carta 1 → cena da semente → (dia seguinte) carta 2
/// → cena de surgimento → NPCs, aniversário e casa passam a existir.
/// </summary>
public class SiblingsStorylineManager
{
    // IDs usados pelos dados do jogo (mail, flags e eventos). Os eventos devem usar estes IDs.
    public const string FirstLetterMailId = "Expedito.BotanicalExpansion_WizardLetter1";
    public const string SecondLetterMailId = "Expedito.BotanicalExpansion_WizardLetter2";
    public const string SeedSceneEventId = "Expedito.BotanicalExpansion_WizardSeedScene";
    public const string EmergenceEventId = "Expedito.BotanicalExpansion_SiblingsEmergence";

    /// <summary>Flags de correio do anfitrião. Servem de condição para dados (eventos, NPCs, lojas).</summary>
    public const string SeedSceneDoneFlag = "Expedito.BotanicalExpansion_SeedSceneDone";
    public const string SiblingsEmergedFlag = "Expedito.BotanicalExpansion_SiblingsEmerged";

    /// <summary>Condição de existência dos NPCs (game state query padrão do jogo).</summary>
    public const string UnlockQuery = "PLAYER_HAS_MAIL Host " + SiblingsEmergedFlag;

    private const string SaveKey = "Expedito.BotanicalExpansion.SiblingsStoryline";
    private const string MailFile = "NPCs/Storyline/Mail.json";
    private const string WizardName = "Wizard";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly NPCManager npcManager;

    public SiblingsStorylineState State { get; private set; } = new();

    public bool HasEmerged => this.State.Stage == SiblingsStage.SiblingsEmerged;

    /// <summary>Disparado quando os irmãos surgem, depois do estado e das flags serem gravados.</summary>
    public event Action? SiblingsEmerged;

    public SiblingsStorylineManager(IModHelper helper, IMonitor monitor, NPCManager npcManager)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.npcManager = npcManager;

        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
        helper.Events.GameLoop.Saving += (_, _) => this.Save();
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;

        this.RegisterCommands();
    }

    // ------------------------------------------------------------------
    // Cartas (Data/Mail)
    // ------------------------------------------------------------------

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Mail"))
            return;

        e.Edit(asset =>
        {
            Dictionary<string, string>? letters = null;
            try
            {
                letters = this.helper.Data.ReadJsonFile<Dictionary<string, string>>(MailFile);
            }
            catch (Exception ex)
            {
                this.monitor.Log($"[Storyline] Não foi possível ler {MailFile}: {ex.Message}", LogLevel.Warn);
            }

            if (letters == null)
                return;

            var mail = asset.AsDictionary<string, string>().Data;
            foreach ((string id, string text) in letters)
                mail[id] = text;
        });
    }

    // ------------------------------------------------------------------
    // Persistência
    // ------------------------------------------------------------------

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.State = this.helper.Data.ReadSaveData<SiblingsStorylineState>(SaveKey) ?? new SiblingsStorylineState();

        if (this.HasEmerged)
        {
            // Os dados de NPC, de local e o mapa externo são lidos antes do estado do save existir:
            // refaz a leitura agora que o estado é conhecido.
            this.helper.GameContent.InvalidateCache("Data/Characters");
            this.helper.GameContent.InvalidateCache("Data/Locations");
            this.helper.GameContent.InvalidateCache($"Maps/{this.npcManager.HouseLocationName}");
            this.helper.GameContent.InvalidateCache("Maps/Forest");
        }
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.State = new SiblingsStorylineState();
    }

    /// <summary>Grava o estado no save. Só o anfitrião mantém o progresso da narrativa.</summary>
    public void Save()
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        this.helper.Data.WriteSaveData(SaveKey, this.State);
    }

    // ------------------------------------------------------------------
    // Progressão diária
    // ------------------------------------------------------------------

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        // Registrar no fim do dia faz a contagem partir do dia em que o Mago foi realmente conhecido.
        this.ObserveWizardMeeting();
        this.Save();
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        int today = Game1.Date.TotalDays;

        this.ObserveWizardMeeting();

        if (this.State.Stage == SiblingsStage.AwaitingFirstLetter && today >= this.State.FirstLetterDay)
        {
            this.DeliverLetter(FirstLetterMailId);
            this.State.Stage = SiblingsStage.FirstLetterSent;
        }
        else if (this.State.Stage == SiblingsStage.SeedSceneCompleted && today >= this.State.SeedSceneDay + 1)
        {
            this.DeliverLetter(SecondLetterMailId);
            this.State.Stage = SiblingsStage.SecondLetterSent;
        }

        this.Save();
    }

    /// <summary>Detecta que o jogador conheceu o Mago (cena padrão do jogo, que não é alterada) e agenda a carta.</summary>
    private void ObserveWizardMeeting()
    {
        if (this.State.Stage != SiblingsStage.WizardNotMet)
            return;

        if (!Game1.player.friendshipData.ContainsKey(WizardName))
            return;

        int today = Game1.Date.TotalDays;
        this.State.WizardMetDay = today;
        this.State.FirstLetterDay = today + Game1.random.Next(2, 4); // 2 ou 3 dias depois
        this.State.Stage = SiblingsStage.AwaitingFirstLetter;
        this.monitor.Log($"[Storyline] Mago conhecido no dia {today}; primeira carta no dia {this.State.FirstLetterDay}.", LogLevel.Debug);
    }

    private void DeliverLetter(string mailId)
    {
        Farmer player = Game1.player;
        if (!player.mailReceived.Contains(mailId) && !player.mailbox.Contains(mailId))
            player.mailbox.Add(mailId);

        this.monitor.Log($"[Storyline] Carta '{mailId}' enviada.", LogLevel.Debug);
    }

    // ------------------------------------------------------------------
    // Conclusão das cenas
    // ------------------------------------------------------------------

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!e.IsMultipleOf(30) || !Context.IsWorldReady || !Context.IsMainPlayer || Game1.CurrentEvent != null)
            return;

        // A cena terminou quando o jogador a viu e não há mais nenhum evento em andamento.
        if (this.State.Stage == SiblingsStage.FirstLetterSent && Game1.player.eventsSeen.Contains(SeedSceneEventId))
            this.CompleteSeedScene();
        else if (this.State.Stage == SiblingsStage.SecondLetterSent && Game1.player.eventsSeen.Contains(EmergenceEventId))
            this.CompleteEmergence();
    }

    /// <summary>Registra o fim da cena da semente e libera a segunda carta (no dia seguinte).</summary>
    public bool CompleteSeedScene()
    {
        if (this.State.Stage != SiblingsStage.FirstLetterSent)
            return false;

        this.State.SeedSceneDay = Game1.Date.TotalDays;
        this.State.Stage = SiblingsStage.SeedSceneCompleted;
        Game1.player.mailReceived.Add(SeedSceneDoneFlag);
        this.Save();

        this.monitor.Log("[Storyline] Cena da semente concluída; segunda carta amanhã.", LogLevel.Info);
        return true;
    }

    /// <summary>
    /// Registra o fim da cena de surgimento: é o momento exato em que os NPCs passam a existir.
    /// Grava a data (que se torna o aniversário dos dois), libera a condição de existência,
    /// atualiza os dados e pede ao jogo que crie os NPCs.
    /// </summary>
   
public bool CompleteEmergence()
{
    // Permite executar novamente para reparar um desbloqueio incompleto.
    if (!this.HasEmerged && this.State.Stage != SiblingsStage.SecondLetterSent)
        return false;

    if (!this.HasEmerged)
    {
        this.State.Stage = SiblingsStage.SiblingsEmerged;
        this.State.EmergenceDay = Game1.Date.TotalDays;
    }

    // Recupera o aniversário caso tenha ficado indefinido.
    if (this.State.BirthSeason == null || this.State.BirthDay < 1)
    {
        this.State.BirthSeason = Game1.season;
        this.State.BirthDay = Game1.dayOfMonth;
    }

    Game1.player.mailReceived.Add(SiblingsEmergedFlag);

    this.Save();

    this.helper.GameContent.InvalidateCache("Data/Characters");
    this.helper.GameContent.InvalidateCache("Data/Locations");

    // Dispara novamente a tentativa de posicionamento da residência.
    this.SiblingsEmerged?.Invoke();

    foreach (BotanicalNPC npc in this.npcManager.NPCs)
    {
        Game1.AddCharacterIfNecessary(npc.Id, false);

        if (Game1.getCharacterFromName(npc.Id) == null)
        {
            this.monitor.Log(
                $"[Storyline] O NPC '{npc.Id}' não foi criado.",
                LogLevel.Error
            );
        }
    }

    this.monitor.Log(
        $"Irmãos desbloqueados! Aniversário: {this.State.BirthSeason} {this.State.BirthDay}.",
        LogLevel.Info
    );

    return true;
}

    // ------------------------------------------------------------------
    // Depuração
    // ------------------------------------------------------------------

    private void RegisterCommands()
    {
        this.helper.ConsoleCommands.Add(
            "botanical_story",
            "Narrativa dos irmãos. Uso: botanical_story status | scene1 (conclui a cena da semente) | scene2 (conclui o surgimento) | day (avança o relógio da narrativa para hoje)",
            this.OnCommand
        );
    }

    private void OnCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.monitor.Log("Carregue um save primeiro!", LogLevel.Warn);
            return;
        }

        switch (args.FirstOrDefault()?.ToLowerInvariant())
        {
            case "scene1":
                this.monitor.Log(this.CompleteSeedScene() ? "Cena da semente concluída." : $"Etapa atual ({this.State.Stage}) não permite.", LogLevel.Info);
                break;
            case "scene2":
                this.monitor.Log(this.CompleteEmergence() ? "Irmãos surgiram." : $"Etapa atual ({this.State.Stage}) não permite.", LogLevel.Info);
                break;
            case "day":
                this.OnDayStarted(null, null!);
                this.monitor.Log($"Etapa: {this.State.Stage}", LogLevel.Info);
                break;

case "unlock":
    if (!this.HasEmerged)
        this.State.Stage = SiblingsStage.SecondLetterSent;

    bool success = this.CompleteEmergence();

    this.monitor.Log(
        success
            ? "Desbloqueio executado. Aniversário e residência foram processados."
            : "Não foi possível desbloquear os irmãos.",
        success ? LogLevel.Info : LogLevel.Error
    );

    break;
            default:
                this.monitor.Log(
                    $"Etapa: {this.State.Stage} | Mago conhecido no dia {this.State.WizardMetDay} | carta 1 no dia {this.State.FirstLetterDay} | "
                    + $"aniversário: {(this.State.BirthSeason?.ToString() ?? "indefinido")} {this.State.BirthDay} | "
                    + $"casa: {(this.State.HouseSiteChosen ? $"{this.State.HouseSiteX},{this.State.HouseSiteY}" : "não escolhida")}",
                    LogLevel.Info
                );
                break;
        }
    }
}
