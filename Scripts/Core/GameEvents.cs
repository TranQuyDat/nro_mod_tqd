using System;
using UnityEngine;

internal static class GameEvents
{
    private static Action updateHandlers;
    private static Action<short, sbyte> confirmMenuHandlers;
    private static Action<int> capsuleMapHandlers;
    private static Func<Teleport, bool> teleportHandlers;
    private static Func<string, bool> chatHandlers;

    private static Action[] updateSubscribers = new Action[0];
    private static Action<short, sbyte>[] confirmMenuSubscribers =
        new Action<short, sbyte>[0];
    private static Action<int>[] capsuleMapSubscribers = new Action<int>[0];
    private static Func<Teleport, bool>[] teleportSubscribers =
        new Func<Teleport, bool>[0];
    private static Func<string, bool>[] chatSubscribers =
        new Func<string, bool>[0];

    public static event Action OnUpdate
    {
        add
        {
            updateHandlers += value;
            updateSubscribers = Snapshot(updateHandlers);
        }
        remove
        {
            updateHandlers -= value;
            updateSubscribers = Snapshot(updateHandlers);
        }
    }

    public static event Action<short, sbyte> OnConfirmMenu
    {
        add
        {
            confirmMenuHandlers += value;
            confirmMenuSubscribers = Snapshot(confirmMenuHandlers);
        }
        remove
        {
            confirmMenuHandlers -= value;
            confirmMenuSubscribers = Snapshot(confirmMenuHandlers);
        }
    }

    public static event Action<int> OnSelectCapsuleMap
    {
        add
        {
            capsuleMapHandlers += value;
            capsuleMapSubscribers = Snapshot(capsuleMapHandlers);
        }
        remove
        {
            capsuleMapHandlers -= value;
            capsuleMapSubscribers = Snapshot(capsuleMapHandlers);
        }
    }

    public static event Func<Teleport, bool> OnTeleport
    {
        add
        {
            teleportHandlers += value;
            teleportSubscribers = Snapshot(teleportHandlers);
        }
        remove
        {
            teleportHandlers -= value;
            teleportSubscribers = Snapshot(teleportHandlers);
        }
    }

    public static event Func<string, bool> OnSendChat
    {
        add
        {
            chatHandlers += value;
            chatSubscribers = Snapshot(chatHandlers);
        }
        remove
        {
            chatHandlers -= value;
            chatSubscribers = Snapshot(chatHandlers);
        }
    }

    public static void RaiseUpdate()
    {
        Action[] handlers = updateSubscribers;
        foreach (Action handler in handlers)
        {
            try
            {
                handler();
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameEvents] Update subscriber failed: " + exception);
            }
        }
    }

    public static void RaiseConfirmMenu(short npcId, sbyte select)
    {
        Action<short, sbyte>[] handlers = confirmMenuSubscribers;
        foreach (Action<short, sbyte> handler in handlers)
        {
            try
            {
                handler(npcId, select);
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameEvents] ConfirmMenu subscriber failed: " + exception);
            }
        }
    }

    public static void RaiseSelectCapsuleMap(int selected)
    {
        Action<int>[] handlers = capsuleMapSubscribers;
        foreach (Action<int> handler in handlers)
        {
            try
            {
                handler(selected);
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameEvents] Capsule-map subscriber failed: " + exception);
            }
        }
    }

    public static bool RaiseTeleport(Teleport teleport)
    {
        Func<Teleport, bool>[] handlers = teleportSubscribers;
        bool runOriginal = true;
        foreach (Func<Teleport, bool> handler in handlers)
        {
            try
            {
                if (!handler(teleport))
                    runOriginal = false;
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameEvents] Teleport subscriber failed: " + exception);
            }
        }

        return runOriginal;
    }

    public static bool RaiseSendChat(string text)
    {
        Func<string, bool>[] handlers = chatSubscribers;
        bool handled = false;
        foreach (Func<string, bool> handler in handlers)
        {
            try
            {
                if (handler(text))
                    handled = true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameEvents] Chat subscriber failed: " + exception);
            }
        }

        return handled;
    }

    private static Action[] Snapshot(Action handlers)
    {
        if (handlers == null)
            return new Action[0];

        Delegate[] invocationList = handlers.GetInvocationList();
        Action[] snapshot = new Action[invocationList.Length];
        for (int i = 0; i < invocationList.Length; i++)
            snapshot[i] = (Action)invocationList[i];

        return snapshot;
    }

    private static Action<short, sbyte>[] Snapshot(
        Action<short, sbyte> handlers)
    {
        if (handlers == null)
            return new Action<short, sbyte>[0];

        Delegate[] invocationList = handlers.GetInvocationList();
        Action<short, sbyte>[] snapshot =
            new Action<short, sbyte>[invocationList.Length];
        for (int i = 0; i < invocationList.Length; i++)
            snapshot[i] = (Action<short, sbyte>)invocationList[i];

        return snapshot;
    }

    private static Action<int>[] Snapshot(Action<int> handlers)
    {
        if (handlers == null)
            return new Action<int>[0];

        Delegate[] invocationList = handlers.GetInvocationList();
        Action<int>[] snapshot = new Action<int>[invocationList.Length];
        for (int i = 0; i < invocationList.Length; i++)
            snapshot[i] = (Action<int>)invocationList[i];

        return snapshot;
    }

    private static Func<Teleport, bool>[] Snapshot(
        Func<Teleport, bool> handlers)
    {
        if (handlers == null)
            return new Func<Teleport, bool>[0];

        Delegate[] invocationList = handlers.GetInvocationList();
        Func<Teleport, bool>[] snapshot =
            new Func<Teleport, bool>[invocationList.Length];
        for (int i = 0; i < invocationList.Length; i++)
            snapshot[i] = (Func<Teleport, bool>)invocationList[i];

        return snapshot;
    }

    private static Func<string, bool>[] Snapshot(
        Func<string, bool> handlers)
    {
        if (handlers == null)
            return new Func<string, bool>[0];

        Delegate[] invocationList = handlers.GetInvocationList();
        Func<string, bool>[] snapshot =
            new Func<string, bool>[invocationList.Length];
        for (int i = 0; i < invocationList.Length; i++)
            snapshot[i] = (Func<string, bool>)invocationList[i];

        return snapshot;
    }
}
