namespace BotanicalExpansion.Systems;

using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

/// <summary>
/// Único patch do sistema de escambo: substitui ShopMenu.tryToPurchaseItem APENAS em lojas de escambo do mod.
/// Em qualquer outra loja o original roda normalmente. Motivo: o fluxo nativo consome o ingrediente e entrega o
/// produto no mesmo passo, e não há evento do SMAPI que permita impedir a entrega nas etapas intermediárias.
/// </summary>
internal static class ShopMenuBarterPatches
{
    private static ShopMenuBarterIntegration? integration;

    public static bool Apply(string modId, IMonitor monitor, ShopMenuBarterIntegration integration)
    {
        ShopMenuBarterPatches.integration = integration;

        try
        {
            var target = AccessTools.Method(typeof(ShopMenu), "tryToPurchaseItem");
            if (target == null)
            {
                monitor.Log("[Barter] ShopMenu.tryToPurchaseItem não encontrado; lojas de escambo desativadas.", LogLevel.Error);
                return false;
            }

            new Harmony(modId + ".Barter").Patch(
                target,
                prefix: new HarmonyMethod(typeof(ShopMenuBarterPatches), nameof(TryToPurchaseItemPrefix)));
            return true;
        }
        catch (Exception ex)
        {
            monitor.Log($"[Barter] Falha ao aplicar o patch de compra: {ex}", LogLevel.Error);
            return false;
        }
    }

    // __args é usado para não depender dos nomes dos parâmetros do método original: [0] = item.
    private static bool TryToPurchaseItemPrefix(ShopMenu __instance, object[] __args, ref bool __result)
    {
        ShopMenuBarterIntegration? current = ShopMenuBarterPatches.integration;
        if (current == null || !current.IsBarterMenu(__instance))
            return true; // lojas vanilla: comportamento original

        // Retornar false = "item não esgotado": o menu mantém a entrada na lista.
        __result = false;

        if (__args.Length > 0 && __args[0] is ISalable salable)
            current.HandlePurchaseAttempt(__instance, salable);

        return false;
    }
}
