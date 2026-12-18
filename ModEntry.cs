namespace BotanicalExpansion;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.EnvironmentalEffects;
using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.NPCs.Systems;
using BotanicalExpansion.Objects;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Shops;
using BotanicalExpansion.Systems;
using StardewModdingAPI;

public class ModEntry : Mod
{
    private PlantManager plantManager = null!;
    private EventManager eventManager = null!;
    private AbilityPatchManager abilityPatchManager = null!;
    private ConsoleManager consoleManager = null!;

    private AssetManager assetManager = null!;
    private BigCraftableManager bigCraftableManager = null!;
    private ObjectManager objectManager = null!;
    private FurnitureManager furnitureManager = null!;
    private FurnitureInteractionManager furnitureInteractionManager = null!;
    private FurniturePlacementManager furniturePlacementManager = null!;
    private ShopManager shopManager = null!;
    private ShopActionManager shopActionManager = null!;
    private BarterManager barterManager = null!;
    private ShopMenuBarterIntegration shopMenuBarterIntegration = null!;
    private AquaticSoilManager aquaticSoilManager = null!;
    private EnvironmentalEffectManager environmentalEffectManager = null!;

    private NPCManager npcManager = null!;
    private NPCConsoleManager npcConsoleManager = null!;
    private SiblingsStorylineManager siblingsStorylineManager = null!;
    private EntomologicalFertilizerQuestManager entomologicalFertilizerQuestManager = null!;
    private NPCAssetManager npcAssetManager = null!;
    private NPCResidenceManager npcResidenceManager = null!;

    private HeterofloraShippingManager heterofloraShippingManager = null!;
    private HeterofloraConsumptionManager heterofloraConsumptionManager = null!;

    private EffectManager effectManager = null!;

    public override void Entry(IModHelper helper)
    {
        // Gerenciamento central das plantas e catálogos
        this.plantManager = new PlantManager();
        this.bigCraftableManager = new BigCraftableManager();
        this.objectManager = new ObjectManager();
        this.furnitureManager = new FurnitureManager();
        this.furnitureInteractionManager = new FurnitureInteractionManager(this.furnitureManager);
        this.furniturePlacementManager = new FurniturePlacementManager(this.furnitureManager, this.Monitor);
        this.furniturePlacementManager.RegisterEventCommands();
        this.abilityPatchManager = new AbilityPatchManager(
            this.plantManager,
            this.objectManager,
            this.furnitureInteractionManager);

        this.shopManager = new ShopManager(
            new NightSeedShop(startX: 4, endX: 6, y: 17)
        );
        this.shopActionManager = new ShopActionManager(this.shopManager, this.Monitor);

        // Gerenciamento dos efeitos e seus registros
        this.effectManager = new EffectManager(this.ModManifest.UniqueID);

        // Gerenciadores principais
        this.assetManager = new AssetManager(
            helper,
            this.ModManifest,
            this.plantManager,
            this.bigCraftableManager,
            this.objectManager,
            this.furnitureManager,
            this.shopManager,
            this.effectManager.Effects
        );

        // Escambo sequencial: máquina de estados (lógica) separada da integração com o ShopMenu (apresentação)
        this.barterManager = new BarterManager(
            this.plantManager,
            new BarterProgressStore(this.ModManifest.UniqueID),
            this.Monitor
        );

        this.shopMenuBarterIntegration = new ShopMenuBarterIntegration(
            this.barterManager,
            this.shopManager,
            this.Monitor
        );

        this.consoleManager = new ConsoleManager(
            this.plantManager,
            this.barterManager
        );

        this.aquaticSoilManager = new AquaticSoilManager(
            this.plantManager
        );

        this.environmentalEffectManager = new EnvironmentalEffectManager(
            this.plantManager,
            this.bigCraftableManager
        );

        // NPCs: registro, narrativa de desbloqueio, assets e residências
        this.npcManager = new NPCManager();
        this.npcConsoleManager = new NPCConsoleManager(this.npcManager);

        this.siblingsStorylineManager = new SiblingsStorylineManager(
            helper,
            this.Monitor,
            this.npcManager
        );

        // A progressão da receita depende da amizade e da existência de Silas.
        // O EventManager coordena os eventos transversais; cada subsistema mantém
        // os eventos especializados sob responsabilidade do seu próprio manager.
        this.entomologicalFertilizerQuestManager = new EntomologicalFertilizerQuestManager(
            this.siblingsStorylineManager,
            this.Monitor
        );

        this.eventManager = new EventManager(
            this.plantManager,
            this.objectManager,
            this.furnitureInteractionManager,
            this.entomologicalFertilizerQuestManager
        );

        this.npcAssetManager = new NPCAssetManager(
            helper,
            this.Monitor,
            this.npcManager,
            this.siblingsStorylineManager
        );

        this.npcResidenceManager = new NPCResidenceManager(
            helper,
            this.Monitor,
            this.npcManager,
            this.siblingsStorylineManager
        );

        // Gerenciadores específicos da Heteroflora
        if (this.plantManager.TryGetPlant(
            "HeterofloraSeeds",
            out BotanicalPlant? plant)
            && plant?.Ability is HeterofloraTransmutationAbility ability)
        {
            this.heterofloraConsumptionManager =
                new HeterofloraConsumptionManager(ability);
        }

        this.heterofloraShippingManager = new HeterofloraShippingManager();

        // Patches Harmony e eventos SMAPI têm ciclos de inicialização separados.
        this.abilityPatchManager.ApplyPatches(
            helper,
            this.Monitor,
            this.ModManifest.UniqueID);

        // Registro dos eventos e comandos
        this.eventManager.RegisterEvents(helper);
        this.shopActionManager.RegisterEvents(helper);

        this.shopMenuBarterIntegration.PurchaseHookActive =
            ShopMenuBarterPatches.Apply(
                this.ModManifest.UniqueID,
                this.Monitor,
                this.shopMenuBarterIntegration
            );

        this.shopMenuBarterIntegration.RegisterEvents(helper);

        this.consoleManager.RegisterCommands(
            helper,
            this.Monitor
        );
        this.npcConsoleManager.RegisterCommands(helper, this.Monitor);

        this.aquaticSoilManager.RegisterEvents(
            helper,
            this.Monitor,
            this.ModManifest.UniqueID
        );

        this.environmentalEffectManager.RegisterEvents(
            helper,
            this.Monitor
        );

        this.heterofloraShippingManager.RegisterEvents(helper);

        this.heterofloraConsumptionManager?.RegisterEvents(helper);

        // Registro dos eventos dos efeitos
        this.effectManager.RegisterEvents(helper);
    }
}
