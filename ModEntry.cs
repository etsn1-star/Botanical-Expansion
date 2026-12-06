namespace BotanicalExpansion;

using BotanicalExpansion.EnvironmentalEffects;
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

    public override void Entry(IModHelper helper)
    {
        this.plantManager = new PlantManager();
        this.bigCraftableManager = new BigCraftableManager();
        this.assetManager = new AssetManager(helper, this.ModManifest, this.plantManager, this.bigCraftableManager);

        this.eventManager = new EventManager(this.plantManager);
        this.consoleManager = new ConsoleManager(this.plantManager);
        this.aquaticSoilManager = new AquaticSoilManager(this.plantManager);
        this.environmentalEffectManager = new EnvironmentalEffectManager(this.plantManager, this.bigCraftableManager);

        this.eventManager.RegisterEvents(helper, this.Monitor, this.ModManifest.UniqueID);
        this.consoleManager.RegisterCommands(helper, this.Monitor);
        this.aquaticSoilManager.RegisterEvents(helper, this.Monitor, this.ModManifest.UniqueID);
        this.environmentalEffectManager.RegisterEvents(helper, this.Monitor);
    }
}