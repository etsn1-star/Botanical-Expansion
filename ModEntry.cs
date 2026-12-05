namespace BotanicalExpansion;

using BotanicalExpansion.Systems;
using StardewModdingAPI;

public class ModEntry : Mod
{
    private PlantManager plantManager = null!;
    private EventManager eventManager = null!;
    private ConsoleManager consoleManager = null!;

    private AssetManager assetManager = null!;
    private AquaticSoilManager aquaticSoilManager = null!;

    public override void Entry(IModHelper helper)
    {
        this.plantManager = new PlantManager();
        this.assetManager = new AssetManager(helper, this.ModManifest, this.plantManager);

        this.eventManager = new EventManager(this.plantManager);
        this.consoleManager = new ConsoleManager(this.plantManager);
        this.aquaticSoilManager = new AquaticSoilManager(this.plantManager);

        this.eventManager.RegisterEvents(helper, this.Monitor, this.ModManifest.UniqueID);
        this.consoleManager.RegisterCommands(helper, this.Monitor);
        this.aquaticSoilManager.RegisterEvents(helper, this.Monitor, this.ModManifest.UniqueID);
    }
}