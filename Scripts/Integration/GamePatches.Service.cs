using HarmonyLib;

[HarmonyPatch(typeof(Service), "confirmMenu", new[] { typeof(short), typeof(sbyte) })]
internal static class ConfirmMenuPatch
{
    [HarmonyPrefix]
    private static void Prefix(short npcID, sbyte select)
    {
        GameEvents.RaiseConfirmMenu(npcID, select);
    }
}

[HarmonyPatch(typeof(Service), "requestMapSelect", new[] { typeof(int) })]
internal static class CapsuleMapSelectionPatch
{
    [HarmonyPrefix]
    private static void Prefix(int selected)
    {
        GameEvents.RaiseSelectCapsuleMap(selected);
    }
}

[HarmonyPatch(typeof(Service), "chat", new[] { typeof(string) })]
internal static class SendChatPatch
{
    [HarmonyPrefix]
    private static bool Prefix(string text)
    {
        return !GameEvents.RaiseSendChat(text);
    }
}
