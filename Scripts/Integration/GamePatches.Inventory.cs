using HarmonyLib;

[HarmonyPatch(typeof(Panel), "update")]
internal static class InventoryLayoutPatch
{
    [HarmonyPrefix]
    private static void Prefix(Panel __instance)
    {
        InventoryMod.ApplyLayout(__instance);
    }
}

[HarmonyPatch(typeof(Panel), "updateKey")]
internal static class InventoryInputPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Panel __instance)
    {
        // 1. Nếu không phải đang mở Inventory thì trả quyền điều khiển hoàn toàn cho game
        
        InventoryMod.ApplyLayout(__instance);
        if (!InventoryMod.IsActive(__instance))
            return true;

        if (InventoryMod.CaptureEquipmentPointer(__instance))
            return false;

        InventoryMod.TrackPointer(__instance);
        return !InventoryMod.HandleInput(__instance);
    }


}

[HarmonyPatch(typeof(Panel), "paint", new[] { typeof(mGraphics) })]
internal static class InventoryPanelPaintPatch
{
    [HarmonyPrefix]
    private static void Prefix(Panel __instance)
    {
        InventoryMod.ApplyLayout(__instance);
    }
}

[HarmonyPatch(typeof(Panel), "paintInventory", new[] { typeof(mGraphics) })]
internal static class InventoryPaintPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Panel __instance, mGraphics __0)
    {
        if (!InventoryMod.IsActive(__instance))
            return true;

        InventoryMod.DrawInventory(__instance, __0);
        return false;
    }
}

