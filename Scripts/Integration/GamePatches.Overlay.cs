using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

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
                continue;

            foundPaintMethod = true;
            yield return method;
        }

        if (!foundPaintMethod)
            Debug.LogError("[ModMenuOverlayPatch] GameCanvas.paint(mGraphics) not found.");
    }

    [HarmonyPostfix]
    private static void Postfix(mGraphics __0)
    {
        if (__0 == null)
            return;

        if (ModMenuDialog.IsOpen)
            ModMenuDialog.DrawOverlay(__0);

        StatusMod.DrawServer(__0);
    }
}

[HarmonyPatch(typeof(GameScr), "paint", new[] { typeof(mGraphics) })]
internal static class StatusModPatch
{
    [HarmonyPostfix]
    private static void Postfix(mGraphics __0)
    {
        StatusMod.Draw(__0);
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
