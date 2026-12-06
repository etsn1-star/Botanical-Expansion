
namespace BotanicalExpansion.Systems;

using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

public class HeterofloraShippingManager
{
    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.GameLoop.DayEnding += this.OnDayEnding;
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;

        var shippingBin = Game1.getFarm().getShippingBin(Game1.player);

        List<Item> individualFruits = new();

        for (int i = shippingBin.Count - 1; i >= 0; i--)
        {
            if (shippingBin[i] is not StardewValley.Object obj
                || obj.ItemId != "HeterofloraFruit")
                continue;

            int stackCount = obj.Stack;

            shippingBin.RemoveAt(i);

            for (int c = 0; c < stackCount; c++)
            {
                var single = (StardewValley.Object)obj.getOne();

                single.Price = Game1.random.Next(50, 501);

                individualFruits.Add(single);
            }
        }

        foreach (Item fruit in individualFruits)
        {
            shippingBin.Add(fruit);
        }
    }
}
