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
/// Peregrina do Sulco: depois de madura, cada dia (na primeira vez que o jogador sai da casa) ela se solta do solo,
/// caminha dentro de uma área 3x3 ao redor da posição original, limpa pedras e matos, ara e molha a terra por onde passa
/// e se replanta onde parou.
///
/// Esta classe só decide o fluxo (quando começar, para onde ir, quando parar). Colisão e alteração do mundo ficam em
/// FurrowWandererTerrain; frames e desenho ficam no AnimationManager.
///
/// Persistência: o estado que sobrevive ao salvar/carregar fica no modData do HoeDirt (dia da última atividade e âncora
/// da área 3x3). O estado transitório da caminhada vive só em memória e é sempre encerrado (planta replantada)
/// antes de trocar de mapa, de o dia acabar ou de o jogo salvar.
/// </summary>
public class FurrowWandererAbility : PlantAbility
{
    private const string LastDayKey = "BotanicalExpansion.FurrowWandererDay";
    private const string AnchorKey = "BotanicalExpansion.FurrowWandererAnchor";

    private const float TileSize = 64f;
    private const float WalkSpeedPxPerMs = 0.10f;       // ~0,64 s por tile
    private const double ThinkDelayMs = 350;
    private const double WorkDelayMs = 500;
    private const int MaxWorkAttemptsPerTile = 5;
    private const int MaxSteps = 8;
    private const double MaxLifetimeMs = 45_000;

    private enum WanderPhase
    {
        Thinking,
        Working,
        Walking
    }

    private sealed class Wanderer
    {
        public Wanderer(GameLocation location, Vector2 tile, Vector2 anchor, string dayStamp)
        {
            this.Location = location;
            this.Tile = tile;
            this.Anchor = anchor;
            this.Pixel = tile * TileSize;
            this.DayStamp = dayStamp;
        }

        public GameLocation Location { get; }
        public Vector2 Anchor { get; }
        public string DayStamp { get; }

        public Vector2 Tile { get; set; }
        public Vector2 Pixel { get; set; }
        public Vector2 Target { get; set; }

        public int Direction { get; set; } = -1;
        public HashSet<int> BlockedDirections { get; } = new();
        public List<Vector2> Trail { get; } = new();

        public WanderPhase Phase { get; set; } = WanderPhase.Thinking;
        public double Timer { get; set; } = 400;
        public int WorkAttempts { get; set; }
        public int Steps { get; set; }
        public double LifetimeMs { get; set; }

        public AnimationState Animation { get; } = new();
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

    public override void RegisterEvents(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;

        helper.Events.Player.Warped += this.HandleWarped;
        helper.Events.GameLoop.UpdateTicked += this.HandleTick;
        helper.Events.GameLoop.DayEnding += this.HandleDayEnding;
        helper.Events.GameLoop.ReturnedToTitle += this.HandleReturnedToTitle;
        helper.Events.Display.RenderedWorld += this.HandleRenderedWorld;
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        // A atividade NÃO começa ao amanhecer: ela é disparada quando o jogador sai da casa (Player.Warped).
        // Aqui só limpamos marcadores que sobraram em um tile onde há uma planta ainda imatura (ex.: replantio).
        if (!this.IsMature(crop))
        {
            dirt.modData.Remove(LastDayKey);
            dirt.modData.Remove(AnchorKey);
        }
    }

    // ------------------------------------------------------------------
    // Eventos
    // ------------------------------------------------------------------

    private void HandleWarped(object? sender, WarpedEventArgs e)
    {
        if (!Context.IsMainPlayer || !e.IsLocalPlayer)
            return;

        // Qualquer troca de mapa encerra as atividades em andamento: a planta é replantada onde está.
        if (this.active.Count > 0)
            this.FinishAll("o jogador trocou de mapa");

        // Gatilho diário: sair da casa da fazenda para a fazenda
        if (e.OldLocation is FarmHouse && e.NewLocation is Farm farm)
            this.StartDailyActivity(farm);
    }

    private void HandleTick(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || this.active.Count == 0 || !Context.IsPlayerFree)
            return;

        double elapsedMs = Game1.currentGameTime?.ElapsedGameTime.TotalMilliseconds ?? 16.67;

        foreach (Wanderer wanderer in this.active.ToList())
            this.UpdateWanderer(wanderer, elapsedMs);
    }

    private void HandleDayEnding(object? sender, DayEndingEventArgs e)
    {
        // Garante que nenhuma planta fique "solta" quando o jogo salvar
        this.FinishAll("fim do dia");
    }

    private void HandleReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        // O mundo foi descartado; não há o que replantar
        this.active.Clear();
    }

    private void HandleRenderedWorld(object? sender, RenderedWorldEventArgs e)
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

            Vector2 center = Game1.GlobalToLocal(Game1.viewport, wanderer.Pixel + new Vector2(32f, 32f));
            float depth = Math.Max(0f, (wanderer.Pixel.Y + TileSize) / 10000f);

            this.animation.Draw(e.SpriteBatch, texture, wanderer.Animation, center, depth);
        }
    }

    // ------------------------------------------------------------------
    // Início e fim da atividade
    // ------------------------------------------------------------------

    private void StartDailyActivity(Farm farm)
    {
        string today = Game1.Date.TotalDays.ToString();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in farm.terrainFeatures.Pairs.ToList())
        {
            if (pair.Value is not HoeDirt dirt || dirt.crop == null || dirt.crop.dead.Value)
                continue;

            if (dirt.crop.netSeedIndex.Value != this.seedId || !this.IsMature(dirt.crop))
                continue;

            // Uma atividade por dia, por instância (o marcador acompanha a planta e é salvo com o jogo)
            if (dirt.modData.TryGetValue(LastDayKey, out string? lastDay) && lastDay == today)
                continue;

            this.Begin(farm, pair.Key, dirt, today);
        }
    }

    private void Begin(GameLocation location, Vector2 tile, HoeDirt dirt, string today)
    {
        Vector2 anchor = this.ReadAnchor(dirt, tile);

        // A planta se solta do solo: o tile original deixa de ter cultivo e a AnimationManager passa a desenhá-la.
        // Os marcadores saem do tile antigo para não "contaminar" uma futura planta; seguem com a planta ao replantar.
        dirt.modData.Remove(LastDayKey);
        dirt.modData.Remove(AnchorKey);
        dirt.crop = null;

        Wanderer wanderer = new Wanderer(location, tile, anchor, today);
        this.animation.SetIdle(wanderer.Animation, Game1.down);
        this.active.Add(wanderer);

        this.monitor?.Log($"[FurrowWanderer] Atividade iniciada em {tile} (âncora {anchor}).", LogLevel.Debug);
    }

    private Vector2 ReadAnchor(HoeDirt dirt, Vector2 currentTile)
    {
        if (dirt.modData.TryGetValue(AnchorKey, out string? raw) && raw != null)
        {
            string[] parts = raw.Split(',');
            if (parts.Length == 2
                && int.TryParse(parts[0], out int ax)
                && int.TryParse(parts[1], out int ay)
                && Math.Abs(ax - currentTile.X) <= 1
                && Math.Abs(ay - currentTile.Y) <= 1)
            {
                return new Vector2(ax, ay);
            }
        }

        return currentTile;
    }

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
            this.monitor?.Log($"[FurrowWanderer] Atividade encerrada ({reason}); replantada em {wanderer.Tile}.", LogLevel.Debug);
        }
        else
        {
            this.monitor?.Log($"[FurrowWanderer] Não foi possível replantar a planta em {wanderer.Tile} ({reason}).", LogLevel.Error);
        }
    }

    /// <summary>Replanta no tile atual; se ele não servir, volta pelo caminho percorrido até achar terra arada livre.</summary>
    private bool TryReplant(Wanderer wanderer)
    {
        List<Vector2> candidates = new() { wanderer.Tile };
        for (int i = wanderer.Trail.Count - 1; i >= 0; i--)
            candidates.Add(wanderer.Trail[i]);

        foreach (Vector2 tile in candidates)
        {
            if (!this.TryGetHoeDirt(wanderer.Location, tile, out HoeDirt? dirt) || dirt == null || dirt.crop != null)
                continue;

            if (wanderer.Location.objects.ContainsKey(tile))
                continue;

            // Mesmo padrão usado na Heteroflora: nova instância de Crop colocada direto no estágio final
            Crop crop = new Crop(this.seedId, (int)tile.X, (int)tile.Y, wanderer.Location);
            if (crop.phaseDays.Count > 0)
            {
                crop.currentPhase.Value = crop.phaseDays.Count - 1;
                crop.dayOfCurrentPhase.Value = 0;
            }

            dirt.crop = crop;
            dirt.modData[LastDayKey] = wanderer.DayStamp;
            dirt.modData[AnchorKey] = $"{(int)wanderer.Anchor.X},{(int)wanderer.Anchor.Y}";

            wanderer.Tile = tile;
            return true;
        }

        return false;
    }

    // ------------------------------------------------------------------
    // Máquina de estados da caminhada
    // ------------------------------------------------------------------

    private void UpdateWanderer(Wanderer wanderer, double elapsedMs)
    {
        wanderer.LifetimeMs += elapsedMs;

        if (wanderer.LifetimeMs > MaxLifetimeMs)
        {
            this.Finish(wanderer, "tempo limite");
            return;
        }

        if (Game1.currentLocation != wanderer.Location)
        {
            this.Finish(wanderer, "o jogador saiu do mapa");
            return;
        }

        this.animation.Update(wanderer.Animation, elapsedMs);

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

    private void Plan(Wanderer wanderer)
    {
        if (wanderer.Steps >= MaxSteps)
        {
            this.Finish(wanderer, "limite de passos");
            return;
        }

        if (wanderer.Direction < 0 || wanderer.BlockedDirections.Contains(wanderer.Direction))
        {
            if (!this.PickDirection(wanderer))
            {
                this.Finish(wanderer, "todas as direções bloqueadas");
                return;
            }

            wanderer.WorkAttempts = 0;
        }

        Vector2 target = wanderer.Tile + DirectionToVector(wanderer.Direction);
        TileStatus status = this.Evaluate(wanderer, target);

        switch (status)
        {
            case TileStatus.Free:
                wanderer.Target = target;
                wanderer.Phase = WanderPhase.Walking;
                this.animation.SetWalking(wanderer.Animation, wanderer.Direction);
                break;

            case TileStatus.Blocked:
                this.animation.SetIdle(wanderer.Animation, wanderer.Direction);
                this.BlockCurrentDirection(wanderer);
                wanderer.Timer = ThinkDelayMs;
                break;

            default: // Weeds, Stone ou Tillable
                this.animation.SetIdle(wanderer.Animation, wanderer.Direction);

                if (wanderer.WorkAttempts >= MaxWorkAttemptsPerTile)
                {
                    this.BlockCurrentDirection(wanderer);
                    wanderer.Timer = ThinkDelayMs;
                    break;
                }

                wanderer.Target = target;
                wanderer.Phase = WanderPhase.Working;
                wanderer.Timer = WorkDelayMs;
                break;
        }
    }

    private void PerformWork(Wanderer wanderer)
    {
        // Reinspeciona imediatamente antes de agir: o mundo pode ter mudado desde o planejamento
        TileStatus status = this.Evaluate(wanderer, wanderer.Target);

        switch (status)
        {
            case TileStatus.Weeds:
            case TileStatus.Stone:
                FurrowWandererTerrain.ClearObstacle(wanderer.Location, wanderer.Target);
                wanderer.WorkAttempts++;
                break;

            case TileStatus.Tillable:
                FurrowWandererTerrain.TillAndWater(wanderer.Location, wanderer.Target);
                wanderer.WorkAttempts++;
                break;

            case TileStatus.Blocked:
                this.BlockCurrentDirection(wanderer);
                break;
        }

        wanderer.Phase = WanderPhase.Thinking;
        wanderer.Timer = 150;
    }

    private void Walk(Wanderer wanderer, double elapsedMs)
    {
        Vector2 destination = wanderer.Target * TileSize;
        Vector2 delta = destination - wanderer.Pixel;
        float distance = delta.Length();
        float step = WalkSpeedPxPerMs * (float)elapsedMs;

        if (distance > step)
        {
            wanderer.Pixel += delta / distance * step;
            return;
        }

        // Chegou. O destino pode ter mudado durante o passo (ex.: o jogador plantou ali): se não está mais livre, recua.
        if (this.Evaluate(wanderer, wanderer.Target) != TileStatus.Free)
        {
            wanderer.Pixel = wanderer.Tile * TileSize;
            this.animation.SetIdle(wanderer.Animation, wanderer.Direction);
            this.BlockCurrentDirection(wanderer);
            wanderer.Phase = WanderPhase.Thinking;
            wanderer.Timer = ThinkDelayMs;
            return;
        }

        wanderer.Trail.Add(wanderer.Tile);
        wanderer.Tile = wanderer.Target;
        wanderer.Pixel = destination;
        wanderer.Steps++;
        wanderer.WorkAttempts = 0;

        // Continua na mesma direção até encontrar um bloqueio
        wanderer.Phase = WanderPhase.Thinking;
        wanderer.Timer = 0;
    }

    // ------------------------------------------------------------------
    // Decisões auxiliares
    // ------------------------------------------------------------------

    private TileStatus Evaluate(Wanderer wanderer, Vector2 target)
    {
        // Área 3x3 ao redor da posição original (âncora)
        if (Math.Abs(target.X - wanderer.Anchor.X) > 1 || Math.Abs(target.Y - wanderer.Anchor.Y) > 1)
            return TileStatus.Blocked;

        // Outras Peregrinas ativas contam como obstáculo
        foreach (Wanderer other in this.active)
        {
            if (other == wanderer || other.Location != wanderer.Location)
                continue;

            if (other.Tile == target || (other.Phase == WanderPhase.Walking && other.Target == target))
                return TileStatus.Blocked;
        }

        return FurrowWandererTerrain.Inspect(wanderer.Location, target);
    }

    private bool PickDirection(Wanderer wanderer)
    {
        List<int> options = new();
        for (int direction = 0; direction < 4; direction++)
        {
            if (!wanderer.BlockedDirections.Contains(direction))
                options.Add(direction);
        }

        if (options.Count == 0)
            return false;

        wanderer.Direction = options[Game1.random.Next(options.Count)];
        return true;
    }

    private void BlockCurrentDirection(Wanderer wanderer)
    {
        if (wanderer.Direction >= 0)
        {
            wanderer.BlockedDirections.Add(wanderer.Direction);
            this.monitor?.Log($"[FurrowWanderer] Direção {wanderer.Direction} bloqueada em {wanderer.Tile}.", LogLevel.Trace);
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

    private Texture2D? GetSheet()
    {
        if (this.sheet == null && !this.sheetFailed && this.helper != null)
        {
            try
            {
                this.sheet = this.helper.ModContent.Load<Texture2D>($"assets/{this.plantId}_planta.png");
            }
            catch (Exception ex)
            {
                this.sheetFailed = true;
                this.monitor?.Log($"[FurrowWanderer] Falha ao carregar o spritesheet: {ex.Message}", LogLevel.Error);
            }
        }

        return this.sheet;
    }
}
