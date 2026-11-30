namespace BotanicalExpansion;

using StardewModdingAPI;
using BotanicalExpansion.Systems;

public class ModEntry : Mod
{
    public override void Entry(IModHelper helper)
    {
        // Gerencia as plantas registradas
        PlantManager plantManager = new PlantManager();

        // Conecta os eventos do jogo às habilidades das plantas
        plantManager.RegisterEvents(helper);

        // Comando para acessar sementes via terminal
        plantManager.RegisterSeedCommands(helper, this.Monitor);

        // Gerencia os assets do mod
        AssetManager assetManager = new AssetManager(
            helper,
            this.ModManifest,
            plantManager
        );
    }
}