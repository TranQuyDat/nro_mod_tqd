using System;

public sealed partial class PacketGovernor
{
    private int _frameCount;
    private int _lastFpsTickMs = Environment.TickCount;
    private int _pingSendTime;
    private bool _isWaitingPong;

    public int Fps { get; private set; }
    public int PingMs { get; private set; } = 50;

    private void UpdateMetrics(int now)
    {
        _frameCount++;
        int elapsed = unchecked(now - _lastFpsTickMs);
        if (elapsed >= 1000)
        {
            Fps = (int)(_frameCount * 1000L / elapsed);
            _frameCount = 0;
            _lastFpsTickMs = now;
        }
    }

    public void OnPingSent()
    {
        int now = Environment.TickCount;
        // Nếu chưa đợi pong, HOẶC gói đo trước đó đã quá hạn 5 giây -> cho phép đo lại
        if (!_isWaitingPong || unchecked(now - _pingSendTime) > 5000)
        {
            _pingSendTime = now;
            _isWaitingPong = true;
        }
    }


    public void OnPingReceived()
    {
        if (!_isWaitingPong) return;
        int rtt = unchecked(Environment.TickCount - _pingSendTime);
        if (rtt >= 0 && rtt < 5000) PingMs = rtt;
        _isWaitingPong = false;
    }
}
