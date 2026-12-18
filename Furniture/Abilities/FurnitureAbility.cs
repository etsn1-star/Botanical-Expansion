namespace BotanicalExpansion.Furniture.Abilities;

using StardewModdingAPI;

public abstract class FurnitureAbility
{
    public virtual void RegisterEvents(IModHelper helper, IMonitor monitor, string modId) { }
}
