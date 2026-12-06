
namespace BotanicalExpansion.Systems;

using BotanicalExpansion.Abilities;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

public class HeterofloraConsumptionManager
{
    private readonly HeterofloraTransmutationAbility ability;

    private bool rolledCurrentEat = false;

    public HeterofloraConsumptionManager(
        HeterofloraTransmutationAbility ability)
    {
        this.ability = ability;
    }

    public void RegisterEvents(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    private void OnUpdateTicked(
        object? sender,
        UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (Game1.player.isEating
            && Game1.player.itemToEat is StardewValley.Object eatingObj
            && eatingObj.ItemId == "HeterofloraFruit")
        {
            if (!this.rolledCurrentEat)
            {
                this.ability.ApplyRandomEatEffect(
                    Game1.player,
                    eatingObj
                );

                this.rolledCurrentEat = true;
            }
        }
        else if (!Game1.player.isEating)
        {
            this.rolledCurrentEat = false;
        }
    }
}
