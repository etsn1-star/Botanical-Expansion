namespace BotanicalExpansion.BigCraftables.Abilities;

using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

/// <summary>
/// Comportamentos opcionais de um Big Craftable registrado pelo mod.
/// No jogo, Big Craftables continuam sendo representados por StardewValley.Object;
/// a categoria do item é definida pelos dados e pelo tipo (BC), não por esta classe C#.
/// </summary>
public abstract class BigCraftableAbility
{
    public virtual void RegisterEvents(IModHelper helper, IMonitor monitor) { }

    public virtual void OnDayStarted(GameLocation location, Vector2 tile, StardewValley.Object placedBigCraftable) { }

    public virtual void OnUpdateTicked(GameLocation location, Vector2 tile, StardewValley.Object placedBigCraftable) { }

    public virtual bool OnInteract(GameLocation location, Vector2 tile, StardewValley.Object placedBigCraftable, Farmer player)
    {
        return false;
    }
}
