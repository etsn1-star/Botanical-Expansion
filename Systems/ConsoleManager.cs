namespace BotanicalExpansion.Systems;

using StardewModdingAPI;
using StardewValley;
using BotanicalExpansion.Plants;

public class ConsoleManager
{
    private readonly PlantManager plantManager;

    public ConsoleManager(PlantManager plantManager)
    {
        this.plantManager = plantManager;
    }

    public void RegisterCommands(IModHelper helper, IMonitor monitor)
    {
        foreach (BotanicalPlant plant in this.plantManager.Plants)
        {
            string commandName = $"seeds_{plant.Id}";

            helper.ConsoleCommands.Add(
                commandName,
                $"Adiciona uma semente de {plant.Seed.DisplayName}.",
                (command, args) =>
                {
                    if (!Context.IsWorldReady)
                    {
                        monitor.Log("Carregue um save primeiro!", LogLevel.Warn);
                        return;
                    }

                    Item seed = ItemRegistry.Create($"(O){plant.SeedId}");
                    Game1.player.addItemToInventory(seed);

                    monitor.Log(
                        $"Semente de {plant.Seed.DisplayName} adicionada!",
                        LogLevel.Info
                    );
                }
            );
        }
    }
}