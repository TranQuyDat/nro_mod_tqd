using System;
using HarmonyLib;

public static class GamePatches
{
    public static void Apply(Harmony harmony)
    {
        if (harmony == null)
            throw new ArgumentNullException(nameof(harmony));

        harmony.PatchAll(typeof(GamePatches).Assembly);
    }
}
