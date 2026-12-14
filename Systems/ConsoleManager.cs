namespace BotanicalExpansion.Systems;

using StardewModdingAPI;
using StardewValley;
using BotanicalExpansion.Plants;

public class ConsoleManager
{
    private readonly PlantManager plantManager;
    private readonly BarterManager barterManager;

    public ConsoleManager(PlantManager plantManager, BarterManager barterManager)
    {
        this.plantManager = plantManager;
        this.barterManager = barterManager;
    }

    public void RegisterCommands(IModHelper helper, IMonitor monitor)
    {
        helper.ConsoleCommands.Add(
            "botanical_water",
            "Diagnóstico do plantio aquático: explica por que o tile sob o cursor aceita ou recusa o Lótus-Lunar. Uso: botanical_water [x y]",
            (command, args) =>
            {
                if (!Context.IsWorldReady)
                {
                    monitor.Log("Carregue um save primeiro!", LogLevel.Warn);
                    return;
                }

                if (!this.plantManager.TryGetPlant(LunarLotus.SeedItemId, out BotanicalPlant? lotus) || lotus == null)
                    return;

                Microsoft.Xna.Framework.Vector2 tile = AquaticSoilManager.GetTargetTile();
                if (args.Length >= 2 && int.TryParse(args[0], out int x) && int.TryParse(args[1], out int y))
                    tile = new Microsoft.Xna.Framework.Vector2(x, y);

                foreach (string line in AquaticSoilManager.DescribeTile(Game1.currentLocation, tile, lotus))
                    monitor.Log(line, LogLevel.Info);
            }
        );

        helper.ConsoleCommands.Add(
            "botanical_barter",
            "Mostra o progresso de escambo do jogador. Uso: botanical_barter [reset]  (reset zera todas as receitas)",
            (command, args) =>
            {
                if (!Context.IsWorldReady)
                {
                    monitor.Log("Carregue um save primeiro!", LogLevel.Warn);
                    return;
                }

                bool reset = args.Length > 0 && args[0].Equals("reset", StringComparison.OrdinalIgnoreCase);
                foreach (BotanicalPlant plant in this.plantManager.Plants)
                {
                    var trade = plant.Seed.Trade;
                    if (trade == null)
                        continue;

                    if (reset)
                        this.barterManager.Reset(Game1.player, trade.ShopId, plant);

                    int step = this.barterManager.GetCurrentStepIndex(Game1.player, trade.ShopId, plant);
                    var current = trade.Steps[step];
                    monitor.Log($"{plant.Seed.DisplayName}: etapa {step + 1}/{trade.Steps.Count} -> {current.Amount}x {current.ItemId}", LogLevel.Info);
                }
            }
        );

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