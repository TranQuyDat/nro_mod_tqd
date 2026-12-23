using System;
using System.Collections.Generic;

public enum PacketMode
{
    SendNow,     // Gửi ngay lập tức, bỏ qua hàng đợi
    KeepLastest, // Chỉ giữ bản mới nhất (ghi đè gói cũ cùng command)
    Queue        // Xếp hàng tuần tự (FIFO)
}

public sealed partial class PacketGovernor
{
    private readonly object _lock = new object();

    // Bảng quy tắc cấu hình cho từng command
    private readonly Dictionary<sbyte, PacketMode> _packetRules = new Dictionary<sbyte, PacketMode>();

    // Kho 1: Hàng đợi tuần tự (dùng cho đánh quái, dùng skill, nhặt đồ...)
    private readonly Queue<Message> _queue = new Queue<Message>();

    // Kho 2: Lưu riêng gói mới nhất theo command (dùng cho di chuyển -7, đổi khu...)
    private readonly Dictionary<sbyte, Message> _latestPackets = new Dictionary<sbyte, Message>();

    private int _lastSendTickMs;
    private bool _hasSent;
    private bool _preferLatest = true; // Cờ luân phiên để ưu tiên KeepLastest nhưng không làm kẹt Queue

    public int MaxQueueSize { get; set; } = 256;

    // 1. KHỞI TẠO & CẤU HÌNH QUY TẮC
    public void InitPacketRules()
    {
        _packetRules.Clear();

        // Gửi ngay: đăng nhập và yêu cầu phản hồi nhanh
        setPacketRule(Cmd.GET_SESSION_ID, PacketMode.SendNow);
        setPacketRule(Cmd.CLIENT_OK,      PacketMode.SendNow);
        setPacketRule(Cmd.OPEN_UI_ZONE,   PacketMode.SendNow);

        // Chỉ giữ tọa độ di chuyển mới nhất
        setPacketRule(Cmd.PLAYER_MOVE, PacketMode.KeepLastest);

        // Hành động cần giữ thứ tự
        setPacketRule(Cmd.PLAYER_ATTACK_NPC,    PacketMode.Queue);
        setPacketRule(Cmd.PLAYER_ATTACK_PLAYER, PacketMode.Queue);
        setPacketRule(Cmd.SKILL_NOT_FOCUS,      PacketMode.Queue);
        setPacketRule(Cmd.USE_ITEM,             PacketMode.Queue);
        setPacketRule(Cmd.ITEMMAP_MYPICK,       PacketMode.Queue);
    }

    public void setPacketRule(sbyte cmd, PacketMode mode)
    {
        _packetRules[cmd] = mode;
    }

    private PacketMode GetPacketMode(sbyte cmd)
    {
        return _packetRules.TryGetValue(cmd, out PacketMode mode) ? mode : PacketMode.SendNow;
    }

    // 2. CÁC HÀM ĐẨY GÓI TIN VÀO KHO (Được gọi từ Submit ở File 1)
    private void StoreLatestPacket(Message msg)
    {
        lock (_lock)
        {
            _latestPackets[msg.command] = msg;
        }
    }

    private void EnqueuePacket(Message msg)
    {
        lock (_lock)
        {
            if (_queue.Count >= MaxQueueSize)
                _queue.Dequeue(); // Chống tràn: đầy thì bỏ gói cũ nhất

            _queue.Enqueue(msg);
        }
    }

    // 3. XẢ HÀNG ĐỢI THEO NHỊP THỜI GIAN THỰC (Được gọi từ Update ở File 1)
    private void TickDispatcher(int now)
    {
        if (RawSend == null) return;

        // Kiểm tra đã trôi qua đủ thời gian nghỉ (GetDynamicIntervalMs) chưa
        if (_hasSent && unchecked(now - _lastSendTickMs) < GetDynamicIntervalMs())
            return;

        Message nextMsg = DequeueNextPacket();
        if (nextMsg == null) return;

        _lastSendTickMs = now;
        _hasSent = true;
        RawSend(nextMsg);
    }

    // Lấy 1 gói tin tiếp theo: Ưu tiên KeepLastest trước, có luân phiên với Queue
    private Message DequeueNextPacket()
    {
        lock (_lock)
        {
            // Nhịp 1: Ưu tiên lấy tọa độ/trạng thái mới nhất trước
            if (_preferLatest && _latestPackets.Count > 0)
            {
                _preferLatest = false;
                return PopOneLatestPacket();
            }

            // Nhịp 2: Xả 1 gói hành động trong hàng đợi tuần tự
            if (_queue.Count > 0)
            {
                _preferLatest = true;
                return _queue.Dequeue();
            }

            // Nếu Queue trống thì xả nốt KeepLastest còn lại
            if (_latestPackets.Count > 0)
            {
                _preferLatest = false;
                return PopOneLatestPacket();
            }
        }
        return null;
    }

    private Message PopOneLatestPacket()
    {
        sbyte targetKey = 0;
        Message targetMsg = null;
        foreach (var kv in _latestPackets)
        {
            targetKey = kv.Key;
            targetMsg = kv.Value;
            break;
        }
        _latestPackets.Remove(targetKey);
        return targetMsg;
    }

    // 4. DỌN SẠCH HÀNG ĐỢI (Gọi khi đổi khu, chuyển map, chết hoặc ngắt kết nối)
    public void Clear()
    {
        lock (_lock)
        {
            _queue.Clear();
            _latestPackets.Clear();
        }
        _hasSent = false;
        _preferLatest = true;
    }
}
