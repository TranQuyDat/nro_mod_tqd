using HarmonyLib;

[HarmonyPatch(typeof(Teleport), "addTeleport", new[] { typeof(Teleport) })]
internal static class TeleportPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Teleport p)
    {
        return GameEvents.RaiseTeleport(p);
    }
}
