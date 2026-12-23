using System;
using UnityEngine;
public sealed partial class PacketGovernor
{
    private static PacketGovernor _instance;
    public static PacketGovernor gI() => _instance ?? (_instance = new PacketGovernor());

    public bool Enabled { get; set; } = true;
    public Action<Message> RawSend { get; set; }

    // Trả về true nếu game đang load map (dùng để tạm dừng các tính năng auto)
    public bool IsBusy => Char.isLoadingMap || GameScr.isChangeZone;

    private PacketGovernor()
    {
        InitPacketRules();
    }

    // 1. CỔNG NHẬN GÓI TIN (Gọi từ Hook của Session_ME.sendMessage)
    public void Submit(Message msg)
    {
        if (msg == null || RawSend == null) return;
        GameScr.info1.addInfo(
        $"SUBMIT cmd={msg.command}, raw={RawSend != null}", 0);

        // Tự động bấm giờ đo Ping nếu gói tin là mở danh sách khu (29)
        if (msg.command == Cmd.OPEN_UI_ZONE)
            OnPingSent();

        PacketMode mode = GetPacketMode(msg.command);

        GameScr.info1.addInfo(
        $"Packet Submit: cmd={msg.command}, mode={mode}", 0);

        if (mode == PacketMode.SendNow)
        {
            RawSend(msg);
            return;
        }

        if (mode == PacketMode.KeepLastest)
        {
            StoreLatestPacket(msg);
            return;
        }

        EnqueuePacket(msg);
    }

    // 2. XỬ LÝ KHI NHẬN GÓI TIN TỪ SERVER (Gọi từ Hook của Controller.onMessage)
    public void OnServerMessage(Message msg)
    {
        if (msg == null) return;

        // Chốt đo Ping khi nhận phản hồi danh sách khu (29) hoặc vào map mới (-24)
        if (msg.command == Cmd.OPEN_UI_ZONE || msg.command == Cmd.MAP_INFO)
            OnPingReceived();

        // Dọn sạch hàng đợi cũ khi game bắt đầu xóa map để chuyển cảnh (-22)
        if (msg.command == Cmd.MAP_CLEAR)
            Clear();
    }

    // 3. VÒNG LẶP TỔNG MỖI FRAME (Gọi từ Hook của GameCanvas.update)
    public void Update()
    {
        int now = Environment.TickCount;
        UpdateMetrics(now);
        TickDispatcher(now);
    }

    // 4. TÍNH ĐỘ TRỄ ĐỘNG (ms) DỰA TRÊN PING VÀ FPS TỪ FILE 3
    public int GetDynamicIntervalMs()
    {
        int pingBonus = PingMs > 100 ? (PingMs - 100) / 5 : 0;
        int fpsBonus = (Fps > 0 && Fps < 20) ? 20 : 0;
        return Mathf.Max(20, Mathf.Min(200, 40 + pingBonus + fpsBonus));
    }
}
