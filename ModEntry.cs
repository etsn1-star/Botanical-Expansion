namespace BotanicalExpansion;

using BotanicalExpansion.Systems;
using StardewModdingAPI;

public class ModEntry : Mod
{
    private PlantManager plantManager = null!;
    private EventManager eventManager = null!;
    private ConsoleManager consoleManager = null!;

    private AssetManager assetManager = null!;

    public override void Entry(IModHelper helper)
    {
        this.plantManager = new PlantManager();
        this.assetManager = new AssetManager(helper, this.ModManifest, this.plantManager);

        this.eventManager = new EventManager(this.plantManager);
        this.consoleManager = new ConsoleManager(this.plantManager);

        this.eventManager.RegisterEvents(helper, this.Monitor);
        this.consoleManager.RegisterCommands(helper, this.Monitor);
    }
}