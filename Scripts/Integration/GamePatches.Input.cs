using UnityEngine;
using HarmonyLib;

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
