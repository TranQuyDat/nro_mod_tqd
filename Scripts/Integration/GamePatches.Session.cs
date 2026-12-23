using System.Reflection;
using HarmonyLib;

internal static class SessionSendPatch
{
    private static readonly FieldInfo SenderField =
        AccessTools.Field(typeof(Session_ME), "sender");

    internal static void SendOriginal(Message msg)
    {
        if (msg == null)
            return;

        var sender = (Session_ME.Sender)SenderField.GetValue(null);

        if (sender == null)
            return;

        Session_ME.count++;
        sender.AddMessage(msg);
    }
}