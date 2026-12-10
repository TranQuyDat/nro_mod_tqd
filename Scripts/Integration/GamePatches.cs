using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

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

[HarmonyPatch(typeof(Teleport), "addTeleport", new[] { typeof(Teleport) })]
internal static class TeleportPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Teleport p)
    {
        return GameEvents.RaiseTeleport(p);
    }
}

[HarmonyPatch(typeof(TField), "keyPressed", new[] { typeof(int) })]
internal static class ClipboardPatch
{
    [HarmonyPrefix]
    private static bool Prefix(TField __instance, int keyCode)
    {
        if (__instance == null || !__instance.isFocus)
            return true;

        bool controlPressed =
            Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl);
        if (!controlPressed)
            return true;

        if (keyCode == 118 || keyCode == 86 || Input.GetKeyDown(KeyCode.V))
        {
            string clipboard = GUIUtility.systemCopyBuffer;
            if (!string.IsNullOrEmpty(clipboard))
            {
                clipboard = clipboard.Replace("\r", "").Replace("\n", "");
                __instance.setText(clipboard);
            }

            return false;
        }

        if (keyCode == 99 || keyCode == 67 || Input.GetKeyDown(KeyCode.C))
        {
            string text = __instance.getText();
            if (!string.IsNullOrEmpty(text))
                GUIUtility.systemCopyBuffer = text;

            return false;
        }

        return true;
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

[HarmonyPatch]
internal static class ModMenuOverlayPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        MethodInfo[] methods = typeof(GameCanvas).GetMethods(
            BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static);
        bool foundPaintMethod = false;
        foreach (MethodInfo method in methods)
        {
            if (method.DeclaringType != typeof(GameCanvas) ||
                method.Name != "paint")
                continue;

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length != 1 ||
                parameters[0].ParameterType != typeof(mGraphics))
            {
                continue;
            }

            foundPaintMethod = true;
            yield return method;
        }

        if (!foundPaintMethod)
            Debug.LogError("[ModMenuOverlayPatch] GameCanvas.paint(mGraphics) not found.");
    }

    [HarmonyPostfix]
    private static void Postfix(object[] __args)
    {
        if (__args == null)
            return;

        foreach (object argument in __args)
        {
            mGraphics graphics = argument as mGraphics;
            if (graphics == null)
                continue;

            if (ModMenuDialog.IsOpen)
                ModMenuDialog.DrawOverlay(graphics);

            ServerStatusIndicator.Draw(graphics);
            return;
        }
    }
}

[HarmonyPatch(typeof(GameScr), "updateKey")]
internal static class ModMenuInputPatch
{
    [HarmonyPrefix]
    private static bool Prefix()
    {
        bool clickedGreenBox = GameCanvas.isPointerHoldIn(
                ModMenuDialog.GreenBoxX,
                ModMenuDialog.GreenBoxY,
                ModMenuDialog.GreenBoxWidth,
                ModMenuDialog.GreenBoxHeight) &&
            GameCanvas.isPointerJustRelease &&
            GameCanvas.isPointerClick;
        if (clickedGreenBox)
        {
            GameCanvas.clearAllPointerEvent();
            return false;
        }

        if (ModMenuDialog.ShouldBlockGameInput())
        {
            GameCanvas.clearAllPointerEvent();
            return false;
        }

        return true;
    }
}
