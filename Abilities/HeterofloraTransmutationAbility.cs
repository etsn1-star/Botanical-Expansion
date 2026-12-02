namespace BotanicalExpansion.Abilities;

using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Crops;
using StardewValley.TerrainFeatures;

public class HeterofloraTransmutationAbility : PlantAbility
{
    private const string ReadyToTransmuteKey = "BotanicalExpansion.HeterofloraReady";

    private readonly string heterofloraSeedId;

    private sealed record RollOutcome(
        string Label,
        int DurationMs,
        int IconIndex,
        bool IsDebuff,
        Action<Farmer, BuffEffects> Apply
    );

    private static readonly List<RollOutcome> Outcomes = new List<RollOutcome>
    {
        // --- ATRIBUTOS POSITIVOS (EXPLORAÇÃO, HABILIDADES E COMBATE) ---
        new RollOutcome("Velocidade +2", 180_000, 9, false, (_, e) => e.Speed.Value = 2),
        new RollOutcome("Sorte +3", 180_000, 4, false, (_, e) => e.LuckLevel.Value = 3),
        new RollOutcome("Cultivo +3", 180_000, 0, false, (_, e) => e.FarmingLevel.Value = 3),
        new RollOutcome("Mineração +3", 180_000, 2, false, (_, e) => e.MiningLevel.Value = 3),
        new RollOutcome("Pesca +3", 180_000, 1, false, (_, e) => e.FishingLevel.Value = 3),
        new RollOutcome("Coleta +3", 180_000, 5, false, (_, e) => e.ForagingLevel.Value = 3),
        new RollOutcome("Ataque +3 / Defesa +2", 180_000, 11, false, (_, e) =>
        {
            e.Attack.Value = 3;
            e.Defense.Value = 2;
        }),
        new RollOutcome("Energia Máxima +40 / Imã +64", 180_000, 3, false, (_, e) =>
        {
            e.MaxStamina.Value = 40;
            e.MagneticRadius.Value = 64;
        }),
        new RollOutcome("Cura +25 HP / Imunidade +3", 180_000, 10, false, (player, e) =>
        {
            player.health = Math.Min(player.maxHealth, player.health + 25);
            e.Immunity.Value = 3;
        }),
        new RollOutcome("Bônus de Ataque +0.25 / Velocidade de Arma +1", 180_000, 11, false, (_, e) =>
        {
            e.AttackMultiplier.Value = 0.25f;
            e.WeaponSpeedMultiplier.Value = 1f;
        }),
        new RollOutcome("Crítico +0.15 / Dano Crítico +0.25", 180_000, 11, false, (_, e) =>
        {
            e.CriticalChanceMultiplier.Value = 0.15f;
            e.CriticalPowerMultiplier.Value = 0.25f;
        }),

        // --- EFEITOS INSTANTÂNEOS POSITIVOS ---
        new RollOutcome("Surto Vital: +35 HP e +50 Energia", 0, 10, false, (player, _) =>
        {
            player.health = Math.Min(player.maxHealth, player.health + 35);
            player.Stamina = Math.Min(player.MaxStamina, player.Stamina + 50f);
            Game1.playSound("healSound");
        }),

        // --- ATRIBUTOS NEGATIVOS (DEBUFFS) ---
        new RollOutcome("Fraqueza: Ataque -10", 60_000, 11, true, (_, e) => e.Attack.Value = -10),
        new RollOutcome("Lentidão: Velocidade -2", 60_000, 9, true, (_, e) => e.Speed.Value = -2),
        new RollOutcome("Azar: Sorte -2 / Defesa -2", 90_000, 4, true, (_, e) =>
        {
            e.LuckLevel.Value = -2;
            e.Defense.Value = -2;
        }),
        new RollOutcome("Arma Pesada: Velocidade de Arma -1", 60_000, 11, true, (_, e) =>
        {
            e.WeaponSpeedMultiplier.Value = -1f;
        }),
        new RollOutcome("Dreno de Raio Magnético: -64", 60_000, 3, true, (_, e) =>
        {
            e.MagneticRadius.Value = -64;
        }),

        // --- EFEITOS INSTANTÂNEOS NEGATIVOS ---
        new RollOutcome("Choque Tóxico: -20 HP e -35 Energia", 0, 10, true, (player, _) =>
        {
            player.health = Math.Max(1, player.health - 20);
            player.Stamina = Math.Max(0f, player.Stamina - 35f);
            Game1.playSound("ow");
        }),

        // --- BUFFS NATIVOS ESPECIAIS E NEUTROS/PECULIARES ---
        new RollOutcome("Almíscar de Monstro (Dobra monstros)", 0, 12, false, (player, _) =>
        {
            player.applyBuff(new Buff("monster_musk"));
        }),
        new RollOutcome("Óleo de Alho (Espanta enxames)", 0, 13, false, (player, _) =>
        {
            player.applyBuff(new Buff("oil_of_garlic"));
        }),
        new RollOutcome("Tinta de Lula (Bloqueia debuffs)", 0, 10, false, (player, _) =>
        {
            player.applyBuff(new Buff(Buff.squidInkRavioli));
        }),
        new RollOutcome("Embriagado / Tonto (Tipsy)", 0, 6, true, (player, _) =>
        {
            player.applyBuff(new Buff(Buff.tipsy));
        })
    };

    public HeterofloraTransmutationAbility(string heterofloraSeedId)
    {
        this.heterofloraSeedId = heterofloraSeedId;
    }

    public override void OnDayStarted(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop)
    {
        if (!this.IsMature(crop))
        {
            dirt.modData.Remove(ReadyToTransmuteKey);
            return;
        }

        // Primeira manhã madura: permite colher durante o dia sem transmutar ainda
        if (!dirt.modData.ContainsKey(ReadyToTransmuteKey))
        {
            dirt.modData[ReadyToTransmuteKey] = "true";
            return;
        }

        // Segunda manhã madura (não colhida ontem): transmuta
        dirt.modData.Remove(ReadyToTransmuteKey);

        Season currentSeason = location.GetSeason();
        string? randomSeedId = this.PickRandomCropSeedForSeason(currentSeason);

        if (string.IsNullOrWhiteSpace(randomSeedId))
            return;

        Crop transformedCrop = new Crop(randomSeedId, (int)tile.X, (int)tile.Y, location);

        if (transformedCrop.phaseDays.Count > 0)
        {
            transformedCrop.currentPhase.Value = transformedCrop.phaseDays.Count - 1;
            transformedCrop.dayOfCurrentPhase.Value = 0;
        }

        dirt.crop = transformedCrop;

        if (dirt.isWatered())
        {
            dirt.state.Value = HoeDirt.watered;
        }

        location.playSound("wand");
        location.temporarySprites.Add(new TemporaryAnimatedSprite(
            textureName: "LooseSprites\\Cursors",
            sourceRect: new Rectangle(372, 1956, 10, 10),
            animationInterval: 90f,
            animationLength: 1,
            numberOfLoops: 1,
            position: (tile * 64f) + new Vector2(16f, 16f),
            flicker: false,
            flipped: false,
            layerDepth: 1f,
            alphaFade: 0.01f,
            color: new Color(180, 110, 255, 210),
            scale: 4f,
            scaleChange: 0.02f,
            rotation: 0f,
            rotationChange: 0.01f
        ));
    }

    public void ApplyRandomEatEffect(Farmer player, StardewValley.Object eatenFruit)
    {
        // Sorteia a comestibilidade individual da unidade consumida (-50 a 200)
        eatenFruit.Edibility = Game1.random.Next(-50, 201);

        RollOutcome chosen = Outcomes[Game1.random.Next(Outcomes.Count)];
        BuffEffects effects = new();

        chosen.Apply(player, effects);

        if (chosen.DurationMs > 0)
        {
            Buff buff = new Buff(
                id: "BotanicalExpansion.HeterofloraEffect",
                displayName: "Essência da Heterofruta",
                description: chosen.Label,
                duration: chosen.DurationMs,
                iconTexture: Game1.buffsIcons,
                iconSheetIndex: chosen.IconIndex,
                effects: effects
            );

            if (chosen.IsDebuff)
            {
                buff.glow = Color.DarkViolet;
            }

            player.applyBuff(buff);
        }

        Game1.addHUDMessage(new HUDMessage(
            $"Heteroflora: {chosen.Label}",
            chosen.IsDebuff ? HUDMessage.error_type : HUDMessage.newQuest_type
        ));
    }

    private string? PickRandomCropSeedForSeason(Season season)
    {
        IDictionary<string, CropData>? allCrops = Game1.cropData;
        if (allCrops == null || allCrops.Count == 0)
            return null;

        List<string> candidates = new List<string>();

        foreach (KeyValuePair<string, CropData> entry in allCrops)
        {
            string seedId = entry.Key;
            CropData data = entry.Value;

            if (seedId == this.heterofloraSeedId || string.IsNullOrWhiteSpace(data.HarvestItemId))
                continue;

            if (data.Seasons != null && data.Seasons.Contains(season))
            {
                candidates.Add(seedId);
            }
        }

        if (candidates.Count == 0)
            return null;

        return candidates[Game1.random.Next(candidates.Count)];
    }
}