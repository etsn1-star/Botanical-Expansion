
namespace BotanicalExpansion;

using BotanicalExpansion.Abilities;
using BotanicalExpansion.EnvironmentalEffects;
using BotanicalExpansion.NPCs.Storyline;
using BotanicalExpansion.NPCs.Systems;
using BotanicalExpansion.Plants;
using BotanicalExpansion.Systems;
using StardewModdingAPI;

public class ModEntry : Mod
{
    private PlantManager plantManager = null!;
    private EventManager eventManager = null!;
    private ConsoleManager consoleManager = null!;

    private AssetManager assetManager = null!;
    private BigCraftableManager bigCraftableManager = null!;
    private AquaticSoilManager aquaticSoilManager = null!;
    private EnvironmentalEffectManager environmentalEffectManager = null!;

    private NPCManager npcManager = null!;
    private SiblingsStorylineManager siblingsStorylineManager = null!;
    private NPCAssetManager npcAssetManager = null!;
    private NPCResidenceManager npcResidenceManager = null!;

    private HeterofloraShippingManager heterofloraShippingManager = null!;
    private HeterofloraConsumptionManager heterofloraConsumptionManager = null!;

    public override void Entry(IModHelper helper)
    {
        // Gerenciamento central das plantas
        this.plantManager = new PlantManager();

        // Gerenciadores principais
        this.bigCraftableManager = new BigCraftableManager();

        this.assetManager = new AssetManager(
            helper,
            this.ModManifest,
            this.plantManager,
            this.bigCraftableManager
        );

        this.eventManager = new EventManager(this.plantManager);
        this.consoleManager = new ConsoleManager(this.plantManager);
        this.aquaticSoilManager = new AquaticSoilManager(this.plantManager);

        this.environmentalEffectManager = new EnvironmentalEffectManager(
            this.plantManager,
            this.bigCraftableManager
        );

        // NPCs: registro, narrativa de desbloqueio, assets e residências (os gerenciadores se registram sozinhos nos eventos)
        this.npcManager = new NPCManager();
        this.siblingsStorylineManager = new SiblingsStorylineManager(helper, this.Monitor, this.npcManager);
        this.npcAssetManager = new NPCAssetManager(helper, this.Monitor, this.npcManager, this.siblingsStorylineManager);
        this.npcResidenceManager = new NPCResidenceManager(helper, this.Monitor, this.npcManager, this.siblingsStorylineManager);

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

        // Registro dos eventos e comandos
        this.eventManager.RegisterEvents(
            helper,
            this.Monitor,
            this.ModManifest.UniqueID
        );

        this.consoleManager.RegisterCommands(helper, this.Monitor);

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

      

    }
}
