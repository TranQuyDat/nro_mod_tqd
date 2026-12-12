using System;
using System.Collections.Generic;

public enum PacketSendMode
{
    Immediate,
    CoalesceLatest,
    Ordered
}

public sealed class PacketDispatcher
{
    private static PacketDispatcher _instance;

    public static PacketDispatcher gI()
    {
        return _instance ?? (_instance = new PacketDispatcher());
    }

    private sealed class Entry
    {
        public Message Msg;
        public PacketSendMode Mode;
    }

    private readonly object _lock = new object();
    private readonly List<Entry> _queue = new List<Entry>();
    private readonly Dictionary<int, PacketSendMode> _cmdModes =
        new Dictionary<int, PacketSendMode>();

    private int _orderedScopeDepth;
    private int _lastSendTickMs;
    private bool _hasSent;
    private int _intervalMs = 40;

    public int IntervalMs
    {
        get { return _intervalMs; }
        set { _intervalMs = Math.max(10, Math.min(200, value)); }
    }

    public int MaxQueueSize { get; set; } = 256;
    public bool Enabled { get; set; } = true;
    public Action<Message> RawSend { get; set; }

    private PacketDispatcher()
    {
        SetCommandMode(-27, PacketSendMode.Immediate);
        SetCommandMode(-7, PacketSendMode.CoalesceLatest);
    }

    public void SetCommandMode(sbyte cmd, PacketSendMode mode)
    {
        lock (_lock)
            _cmdModes[cmd] = mode;
    }

    public IDisposable BeginOrderedScope(bool dropPendingCoalescable = true)
    {
        lock (_lock)
        {
            _orderedScopeDepth++;
            if (dropPendingCoalescable)
            {
                _queue.RemoveAll(entry =>
                    entry.Mode == PacketSendMode.CoalesceLatest);
            }
        }

        return new ScopeToken(this);
    }

    public void EndOrderedScope()
    {
        lock (_lock)
        {
            if (_orderedScopeDepth > 0)
                _orderedScopeDepth--;
        }
    }

    public void Submit(Message msg)
    {
        if (msg == null)
            return;

        Action<Message> rawSend = RawSend;
        if (rawSend == null)
            return;

        if (!Enabled)
        {
            rawSend(msg);
            return;
        }

        lock (_lock)
        {
            PacketSendMode mode;
            if (_orderedScopeDepth > 0)
                mode = PacketSendMode.Ordered;
            else if (!_cmdModes.TryGetValue(msg.command, out mode))
                mode = PacketSendMode.Ordered;

            if (mode == PacketSendMode.Immediate)
            {
                rawSend(msg);
                return;
            }

            if (mode == PacketSendMode.CoalesceLatest)
            {
                for (int i = _queue.Count - 1; i >= 0; i--)
                {
                    Entry entry = _queue[i];
                    if (entry.Mode == PacketSendMode.CoalesceLatest &&
                        entry.Msg.command == msg.command)
                    {
                        entry.Msg = msg;
                        return;
                    }
                }
            }

            int maxQueueSize = Math.max(1, MaxQueueSize);
            if (_queue.Count >= maxQueueSize)
            {
                int dropIndex = _queue.FindIndex(entry =>
                    entry.Mode == PacketSendMode.CoalesceLatest);
                _queue.RemoveAt(dropIndex >= 0 ? dropIndex : 0);
            }

            _queue.Add(new Entry { Msg = msg, Mode = mode });
        }
    }

    public void Tick()
    {
        Action<Message> rawSend = RawSend;
        if (rawSend == null)
            return;

        int now = Environment.TickCount;
        if (_hasSent && unchecked(now - _lastSendTickMs) < IntervalMs)
            return;

        Message nextMsg = null;
        lock (_lock)
        {
            if (_queue.Count > 0)
            {
                nextMsg = _queue[0].Msg;
                _queue.RemoveAt(0);
            }
        }

        if (nextMsg == null)
            return;

        _lastSendTickMs = now;
        _hasSent = true;
        rawSend(nextMsg);
    }

    public void Clear()
    {
        lock (_lock)
        {
            _queue.Clear();
            _orderedScopeDepth = 0;
        }

        _hasSent = false;
    }

    private sealed class ScopeToken : IDisposable
    {
        private readonly PacketDispatcher _owner;
        private bool _disposed;

        public ScopeToken(PacketDispatcher owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _owner.EndOrderedScope();
        }
    }
}
