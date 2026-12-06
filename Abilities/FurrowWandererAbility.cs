
namespace BotanicalExpansion.Abilities;

using BotanicalExpansion.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;
using StardewValley.TerrainFeatures;

/// <summary>
/// Peregrina do Sulco.
///
/// Depois de madura, a planta se desprende do solo quando o jogador sai
/// da casa da fazenda. Ela explora a fazenda aleatoriamente por até
/// 16 passos, priorizando tiles ainda não visitados.
///
/// Durante a exploração:
/// - Remove matos, pedras pequenas e galhos pequenos.
/// - Ara e rega os terrenos apropriados.
/// - Respeita construções, cultivos, objetos do jogador e obstáculos grandes.
///
/// Ao terminar, replanta-se no último terreno arado válido do percurso.
/// </summary>
public class FurrowWandererAbility : PlantAbility
{
    private const string LastDayKey =
        "BotanicalExpansion.FurrowWandererDay";

    // Chave antiga: removida para migrar saves anteriores.
    private const string LegacyAnchorKey =
        "BotanicalExpansion.FurrowWandererAnchor";

    private const float TileSize = 64f;

    private const float WalkSpeedPxPerMs = 0.10f;

    private const double ThinkDelayMs = 350;
    private const double WorkDelayMs = 500;

    private const int MaxWorkAttemptsPerTile = 5;
    private const int MaxSteps = 16;

    private const double MaxLifetimeMs = 45_000;

    private enum WanderPhase
    {
        Thinking,
        Working,
        Walking
    }

    private sealed class Wanderer
    {
        public Wanderer(
            GameLocation location,
            Vector2 tile,
            string dayStamp)
        {
            this.Location = location;
            this.Tile = tile;
             this.OriginTile = tile;
            this.Pixel = tile * TileSize;
            this.DayStamp = dayStamp;

            this.VisitedTiles.Add(tile);
        }

        public GameLocation Location { get; }

        public string DayStamp { get; }

        public Vector2 Tile { get; set; }

        public Vector2 Pixel { get; set; }

        public Vector2 Target { get; set; }

        public Vector2? PreviousTile { get; set; }

        public HashSet<Vector2> VisitedTiles { get; } = new();

        public HashSet<int> BlockedDirections { get; } = new();

        // Histórico utilizado para escolher onde replantar.
        public List<Vector2> Trail { get; } = new();

        public int Direction { get; set; } = -1;

        public WanderPhase Phase { get; set; } =
            WanderPhase.Thinking;

        public double Timer { get; set; } = 400;

        public double LifetimeMs { get; set; }

        public int WorkAttempts { get; set; }

        public int Steps { get; set; }

        public AnimationState Animation { get; } = new();

        public Vector2 OriginTile { get; }
    }

    private readonly string seedId;
    private readonly string plantId;

    private readonly AnimationManager animation = new();

    private readonly List<Wanderer> active = new();

    private IModHelper? helper;
    private IMonitor? monitor;

    private Texture2D? sheet;
    private bool sheetFailed;

    public FurrowWandererAbility(string seedId, string plantId)
    {
        this.seedId = seedId;
        this.plantId = plantId;
    }

    // ------------------------------------------------------------
    // Registro de eventos
    // ------------------------------------------------------------

    public override void RegisterEvents(
        IModHelper helper,
        IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;

        helper.Events.Player.Warped += this.HandleWarped;

        helper.Events.GameLoop.UpdateTicked += this.HandleTick;

        helper.Events.GameLoop.DayEnding += this.HandleDayEnding;

        helper.Events.GameLoop.ReturnedToTitle +=
            this.HandleReturnedToTitle;

        helper.Events.Display.RenderedWorld +=
            this.HandleRenderedWorld;
    }

    public override void OnDayStarted(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        Crop crop)
    {
        // Remove marcadores antigos de saves anteriores.
        dirt.modData.Remove(LegacyAnchorKey);

        // Se a planta ainda não amadureceu, limpa o marcador diário.
        if (!this.IsMature(crop))
            dirt.modData.Remove(LastDayKey);
    }

    // ------------------------------------------------------------
    // Eventos
    // ------------------------------------------------------------

    private void HandleWarped(object? sender, WarpedEventArgs e)
    {
        if (!Context.IsMainPlayer || !e.IsLocalPlayer)
            return;

        // Uma mudança de mapa encerra as atividades existentes.
        if (this.active.Count > 0)
            this.FinishAll("o jogador trocou de mapa");

        // O jogador saiu da casa para a fazenda.
        if (e.OldLocation is FarmHouse && e.NewLocation is Farm farm)
            this.StartDailyActivity(farm);
    }

    private void HandleTick(
        object? sender,
        UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady
            || this.active.Count == 0
            || !Context.IsPlayerFree)
        {
            return;
        }

        double elapsedMs =
            Game1.currentGameTime?.ElapsedGameTime.TotalMilliseconds
            ?? 16.67;

        foreach (Wanderer wanderer in this.active.ToList())
        {
            this.UpdateWanderer(wanderer, elapsedMs);
        }
    }

    private void HandleDayEnding(
        object? sender,
        DayEndingEventArgs e)
    {
        this.FinishAll("fim do dia");
    }

    private void HandleReturnedToTitle(
    object? sender,
    ReturnedToTitleEventArgs e)
{
    this.FinishAll("retorno ao título");
    this.active.Clear();
}

    private void HandleRenderedWorld(
        object? sender,
        RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || this.active.Count == 0)
            return;

        Texture2D? texture = this.GetSheet();

        if (texture == null)
            return;

        foreach (Wanderer wanderer in this.active)
        {
            if (wanderer.Location != Game1.currentLocation)
                continue;

            Vector2 center = Game1.GlobalToLocal(
                Game1.viewport,
                wanderer.Pixel + new Vector2(32f, 32f)
            );

            float depth = Math.Max(
                0f,
                (wanderer.Pixel.Y + TileSize) / 10000f
            );

            this.animation.Draw(
                e.SpriteBatch,
                texture,
                wanderer.Animation,
                center,
                depth
            );
        }
    }

    // ------------------------------------------------------------
    // Início da atividade
    // ------------------------------------------------------------

    private void StartDailyActivity(Farm farm)
    {
        string today = Game1.Date.TotalDays.ToString();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair
            in farm.terrainFeatures.Pairs.ToList())
        {
            if (pair.Value is not HoeDirt dirt
                || dirt.crop == null
                || dirt.crop.dead.Value)
            {
                continue;
            }

            if (dirt.crop.netSeedIndex.Value != this.seedId
                || !this.IsMature(dirt.crop))
            {
                continue;
            }

            // Uma atividade por planta por dia.
            if (dirt.modData.TryGetValue(
                LastDayKey,
                out string? lastDay)
                && lastDay == today)
            {
                continue;
            }

            this.Begin(farm, pair.Key, dirt, today);
        }
    }

    private void Begin(
        GameLocation location,
        Vector2 tile,
        HoeDirt dirt,
        string today)
    {
        // A terra de origem também fica regada.
        dirt.state.Value = HoeDirt.watered;

        // Remove os marcadores antigos.
        dirt.modData.Remove(LastDayKey);
        dirt.modData.Remove(LegacyAnchorKey);

        // A planta se desprende do solo.
        dirt.crop = null;

        Wanderer wanderer = new Wanderer(
            location,
            tile,
            today
        );

        this.animation.SetIdle(
            wanderer.Animation,
            Game1.down
        );

        this.active.Add(wanderer);

        this.monitor?.Log(
            $"[FurrowWanderer] Atividade iniciada em {tile}.",
            LogLevel.Debug
        );
    }

    // ------------------------------------------------------------
    // Finalização e replantação
    // ------------------------------------------------------------

    private void FinishAll(string reason)
    {
        foreach (Wanderer wanderer in this.active.ToList())
            this.Finish(wanderer, reason);
    }

    private void Finish(Wanderer wanderer, string reason)
    {
        this.active.Remove(wanderer);

        if (this.TryReplant(wanderer))
        {
            this.monitor?.Log(
                $"[FurrowWanderer] Atividade encerrada ({reason}); "
                + $"replantada em {wanderer.Tile}.",
                LogLevel.Debug
            );
        }
        else
        {
            this.monitor?.Log(
                $"[FurrowWanderer] Não foi possível replantar "
                + $"a planta ({reason}).",
                LogLevel.Error
            );
        }
    }

    /// <summary>
    /// Tenta replantar no tile atual.
    /// Caso não seja possível, procura os tiles anteriores,
    /// começando pelo mais recente.
    /// </summary>
    private bool TryReplant(Wanderer wanderer)
    {
        List<Vector2> candidates = new()
        {
            wanderer.Tile,
             wanderer.OriginTile
        };

        for (int i = wanderer.Trail.Count - 1; i >= 0; i--)
        {
            candidates.Add(wanderer.Trail[i]);
        }

        foreach (Vector2 tile in candidates.Distinct())
        {
            if (!this.TryGetHoeDirt(
                wanderer.Location,
                tile,
                out HoeDirt? dirt)
                || dirt == null
                || dirt.crop != null)
            {
                continue;
            }

            if (wanderer.Location.objects.ContainsKey(tile))
                continue;

            Crop crop = new Crop(
                this.seedId,
                (int)tile.X,
                (int)tile.Y,
                wanderer.Location
            );

            // Replantação diretamente no estágio maduro.
            if (crop.phaseDays.Count > 0)
            {
                crop.currentPhase.Value =
                    crop.phaseDays.Count - 1;

                crop.dayOfCurrentPhase.Value = 0;
            }

            dirt.crop = crop;

            // Mantém o controle de atividade diária.
            dirt.modData[LastDayKey] = wanderer.DayStamp;

            // A terra continua regada.
            dirt.state.Value = HoeDirt.watered;

            wanderer.Tile = tile;

            return true;
        }

        return false;
    }

    // ------------------------------------------------------------
    // Máquina de estados
    // ------------------------------------------------------------

    private void UpdateWanderer(
        Wanderer wanderer,
        double elapsedMs)
    {
        wanderer.LifetimeMs += elapsedMs;

        if (wanderer.LifetimeMs > MaxLifetimeMs)
        {
            this.Finish(wanderer, "tempo limite");
            return;
        }

        if (Game1.currentLocation != wanderer.Location)
        {
            this.Finish(wanderer, "jogador saiu do mapa");
            return;
        }

        this.animation.Update(
            wanderer.Animation,
            elapsedMs
        );

        switch (wanderer.Phase)
        {
            case WanderPhase.Thinking:

                wanderer.Timer -= elapsedMs;

                if (wanderer.Timer <= 0)
                    this.Plan(wanderer);

                break;

            case WanderPhase.Working:

                wanderer.Timer -= elapsedMs;

                if (wanderer.Timer <= 0)
                    this.PerformWork(wanderer);

                break;

            case WanderPhase.Walking:

                this.Walk(wanderer, elapsedMs);

                break;
        }
    }

    // ------------------------------------------------------------
    // Planejamento do próximo passo
    // ------------------------------------------------------------

    private void Plan(Wanderer wanderer)
    {
        // Cada deslocamento concluído conta como um passo.
        if (wanderer.Steps >= MaxSteps)
        {
            this.Finish(wanderer, "limite de 16 passos");
            return;
        }

        // Escolhe uma nova direção quando necessário.
        if (wanderer.Direction < 0
            || wanderer.BlockedDirections.Contains(
                wanderer.Direction))
        {
            if (!this.PickDirection(wanderer))
            {
                this.Finish(
                    wanderer,
                    "não existem direções acessíveis"
                );

                return;
            }

            wanderer.WorkAttempts = 0;
        }

        Vector2 target =
            wanderer.Tile
            + DirectionToVector(wanderer.Direction);

        TileStatus status = this.Evaluate(
            wanderer,
            target
        );

        switch (status)
        {
            case TileStatus.Free:

                this.StartWalking(wanderer, target);

                break;

            case TileStatus.Blocked:

                this.animation.SetIdle(
                    wanderer.Animation,
                    wanderer.Direction
                );

                this.BlockCurrentDirection(wanderer);

                wanderer.Timer = ThinkDelayMs;

                break;

            default:

                // Obstáculos, terra arável e HoeDirt
                // precisam ser processados antes da caminhada.
                if (wanderer.WorkAttempts
                    >= MaxWorkAttemptsPerTile)
                {
                    this.BlockCurrentDirection(wanderer);

                    wanderer.Timer = ThinkDelayMs;

                    break;
                }

                this.animation.SetIdle(
                    wanderer.Animation,
                    wanderer.Direction
                );

                wanderer.Target = target;

                wanderer.Phase = WanderPhase.Working;

                wanderer.Timer = WorkDelayMs;

                break;
        }
    }

    /// <summary>
    /// Executa a operação necessária no tile de destino.
    /// </summary>
    private void PerformWork(Wanderer wanderer)
    {
        TileStatus status = this.Evaluate(
            wanderer,
            wanderer.Target
        );

        switch (status)
        {
            case TileStatus.Weeds:
            case TileStatus.Stone:
            case TileStatus.Twig:
            case TileStatus.Grass:

                FurrowWandererTerrain.ClearObstacle(
                    wanderer.Location,
                    wanderer.Target
                );

                break;

            case TileStatus.Tillable:

                if (FurrowWandererTerrain.TillAndWater(
                    wanderer.Location,
                    wanderer.Target))
                {
                    wanderer.WorkAttempts = 0;

                    this.StartWalking(
                        wanderer,
                        wanderer.Target
                    );

                    return;
                }

                break;

            case TileStatus.HoeDirt:

                if (FurrowWandererTerrain.WaterHoeDirt(
                    wanderer.Location,
                    wanderer.Target))
                {
                    wanderer.WorkAttempts = 0;

                    this.StartWalking(
                        wanderer,
                        wanderer.Target
                    );

                    return;
                }

                break;

            case TileStatus.Blocked:

                this.BlockCurrentDirection(wanderer);

                wanderer.Timer = ThinkDelayMs;

                return;

            case TileStatus.Free:

                this.StartWalking(
                    wanderer,
                    wanderer.Target
                );

                return;
        }

        // Verifica o resultado da operação.
        TileStatus after = this.Evaluate(
            wanderer,
            wanderer.Target
        );

        if (after == TileStatus.Blocked)
        {
            this.BlockCurrentDirection(wanderer);

            wanderer.Timer = ThinkDelayMs;

            return;
        }

        // Se o obstáculo desapareceu, o planejamento
        // continua no mesmo destino.
        if (after == TileStatus.Free
            || after == TileStatus.HoeDirt
            || after == TileStatus.Tillable)
        {
            wanderer.WorkAttempts = 0;
        }
        else
        {
            wanderer.WorkAttempts++;
        }

        wanderer.Phase = WanderPhase.Thinking;

        wanderer.Timer = 150;
    }

    // ------------------------------------------------------------
    // Movimentação
    // ------------------------------------------------------------

    private void StartWalking(
        Wanderer wanderer,
        Vector2 target)
    {
        wanderer.Target = target;

        wanderer.Phase = WanderPhase.Walking;

        this.animation.SetWalking(
            wanderer.Animation,
            wanderer.Direction
        );
    }

    private void Walk(
        Wanderer wanderer,
        double elapsedMs)
    {
        Vector2 destination =
            wanderer.Target * TileSize;

        Vector2 delta =
            destination - wanderer.Pixel;

        float distance = delta.Length();

        float step =
            WalkSpeedPxPerMs * (float)elapsedMs;

        if (distance > step)
        {
            wanderer.Pixel +=
                delta / distance * step;

            return;
        }

        // Aceita tanto terreno comum caminhável
        // quanto HoeDirt vazio.
        TileStatus finalStatus = this.Evaluate(
            wanderer,
            wanderer.Target
        );

        if (finalStatus != TileStatus.Free
            && finalStatus != TileStatus.HoeDirt)
        {
            // O destino ficou ocupado durante a caminhada.
            wanderer.Pixel = wanderer.Tile * TileSize;

            this.animation.SetIdle(
                wanderer.Animation,
                wanderer.Direction
            );

            this.BlockCurrentDirection(wanderer);

            wanderer.Timer = ThinkDelayMs;

            return;
        }

        // Registra a posição anterior.
        wanderer.Trail.Add(wanderer.Tile);

        wanderer.PreviousTile = wanderer.Tile;

        // Atualiza a posição.
        wanderer.Tile = wanderer.Target;

        wanderer.Pixel = destination;

        // Registra a exploração.
        wanderer.VisitedTiles.Add(wanderer.Tile);

        // Um passo concluído.
        wanderer.Steps++;

        wanderer.WorkAttempts = 0;

        // A cada chegada, a Peregrina escolhe
        // novamente uma direção aleatória.
        wanderer.BlockedDirections.Clear();

        wanderer.Direction = -1;

        wanderer.Phase = WanderPhase.Thinking;

        wanderer.Timer = 0;
    }

    // ------------------------------------------------------------
    // Avaliação de colisões
    // ------------------------------------------------------------

    private TileStatus Evaluate(
        Wanderer wanderer,
        Vector2 target)
    {
        // Outras Peregrinas nunca podem ser atravessadas.
        foreach (Wanderer other in this.active)
        {
            if (other == wanderer
                || other.Location != wanderer.Location)
            {
                continue;
            }

            if (other.Tile == target)
                return TileStatus.Blocked;

            // Também reserva o destino de quem está andando
            // ou trabalhando, evitando disputas pelo mesmo tile.
            if ((other.Phase == WanderPhase.Walking
                || other.Phase == WanderPhase.Working)
                && other.Target == target)
            {
                return TileStatus.Blocked;
            }
        }

        return FurrowWandererTerrain.Inspect(
            wanderer.Location,
            target
        );
    }

    // ------------------------------------------------------------
    // Escolha aleatória de direção
    // ------------------------------------------------------------

    private bool PickDirection(Wanderer wanderer)
    {
        List<int> options = new();

        List<int> unvisitedOptions = new();

        List<int> alternativesToPrevious = new();

        for (int direction = 0; direction < 4; direction++)
        {
            if (wanderer.BlockedDirections.Contains(direction))
                continue;

            Vector2 target =
                wanderer.Tile
                + DirectionToVector(direction);

            if (this.Evaluate(wanderer, target)
                == TileStatus.Blocked)
            {
                continue;
            }

            options.Add(direction);

            // Prioriza tiles que ainda não foram explorados.
            if (!wanderer.VisitedTiles.Contains(target))
                unvisitedOptions.Add(direction);

            // Evita voltar imediatamente ao tile anterior.
            if (wanderer.PreviousTile != target)
                alternativesToPrevious.Add(direction);
        }

        if (unvisitedOptions.Count > 0)
        {
            options = unvisitedOptions;
        }
        else if (alternativesToPrevious.Count > 0)
        {
            options = alternativesToPrevious;
        }

        if (options.Count == 0)
            return false;

        // Escolha aleatória entre as opções disponíveis.
        wanderer.Direction =
            options[Game1.random.Next(options.Count)];

        return true;
    }

    private void BlockCurrentDirection(Wanderer wanderer)
    {
        if (wanderer.Direction >= 0)
        {
            wanderer.BlockedDirections.Add(
                wanderer.Direction
            );

            this.monitor?.Log(
                $"[FurrowWanderer] Direção "
                + $"{wanderer.Direction} bloqueada em "
                + $"{wanderer.Tile}.",
                LogLevel.Trace
            );
        }

        wanderer.Direction = -1;

        wanderer.WorkAttempts = 0;

        wanderer.Phase = WanderPhase.Thinking;
    }

    private static Vector2 DirectionToVector(int direction)
    {
        return direction switch
        {
            Game1.up => new Vector2(0, -1),

            Game1.right => new Vector2(1, 0),

            Game1.down => new Vector2(0, 1),

            _ => new Vector2(-1, 0)
        };
    }

    // ------------------------------------------------------------
    // Spritesheet
    // ------------------------------------------------------------

    private Texture2D? GetSheet()
    {
        if (this.sheet == null
            && !this.sheetFailed
            && this.helper != null)
        {
            try
            {
                this.sheet = this.helper.ModContent.Load<Texture2D>(
                    $"assets/{this.plantId}_planta.png"
                );
            }
            catch (Exception ex)
            {
                this.sheetFailed = true;

                this.monitor?.Log(
                    $"[FurrowWanderer] Falha ao carregar "
                    + $"o spritesheet: {ex.Message}",
                    LogLevel.Error
                );
            }
        }

        return this.sheet;
    }
}
