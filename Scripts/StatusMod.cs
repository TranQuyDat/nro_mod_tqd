using UnityEngine;

internal static class StatusMod
{
    private static mGraphics _graphics;
    private const int _statusHeight = 45;
    private const int _gap = 10;
    private static int _frameCount;
    private static int _lastUnityFrame;
    private static bool _hasUnityFrame;
    private static float _sampleStartTime;
    private static int _framesPerSecond;
    public static void Draw(mGraphics graphics)
    {
        if (graphics == null)
            return;
        
        _graphics = graphics;


        _graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);

        bool isGamePlayScr = GameCanvas.currentScreen == GameScr.gI() 
                    || GameCanvas.currentScreen is GameScr;
        
        if (isGamePlayScr)
            StatusInGamePlay();
    }

    public static void DrawServer(mGraphics graphics)
    {
        if (graphics == null ||
            !(GameCanvas.currentScreen is LoginScr ||
              GameCanvas.currentScreen is ServerListScreen))
        {
            return;
        }

        _graphics = graphics;
        _graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        StatusServer();
    }

    private static void StatusInGamePlay()
    {
        int currentUnityFrame = Time.frameCount;
        if (!_hasUnityFrame)
        {
            _lastUnityFrame = currentUnityFrame;
            _sampleStartTime = Time.unscaledTime;
            _hasUnityFrame = true;
        }
        else
        {
            _frameCount += currentUnityFrame - _lastUnityFrame;
            _lastUnityFrame = currentUnityFrame;

            float elapsedTime = Time.unscaledTime - _sampleStartTime;
            if (elapsedTime >= 1f)
            {
                _framesPerSecond = Mathf.RoundToInt(_frameCount / elapsedTime);
                _frameCount = 0;
                _sampleStartTime = Time.unscaledTime;
            }
        }

        DrawString(
            mFont.tahoma_7_red,
            mFont.tahoma_7_grey,
            $"Fps: {_framesPerSecond} - Ping: -- ms",
            20,
            _statusHeight,
            mFont.LEFT);
        DrawString(
            mFont.tahoma_7_blue,
            mFont.tahoma_7_grey,
            $"[{TileMap.mapID}]{TileMap.mapName} k:{TileMap.zoneID}",
            20,
            _statusHeight + _gap,
            mFont.LEFT);
    }


    private static void StatusServer()
    {

        Session_ME session = Session_ME.gI();
        if (session != null && session.isConnected())
        {
            DrawString(
                mFont.tahoma_7_whiteSmall,
                mFont.tahoma_7_greySmall,
                "Server: Connected",
                GameCanvas.w - 5,
                38,
                mFont.RIGHT);
        }
        else
        {
            DrawString(
                mFont.tahoma_7_green2,
                mFont.tahoma_7_grey,
                "Server: Disconnected",
                GameCanvas.w - 5,
                38,
                mFont.RIGHT);
        }
    }

    private static void DrawString(mFont font, mFont fontSdw, string text, int x, int y, int anchor 
                        )
    {
        if (_graphics == null || font == null || string.IsNullOrEmpty(text))
            return;

        if(fontSdw != null)
            fontSdw.drawString(_graphics, text, x, y + 1, anchor);

        font.drawString(_graphics, text, x, y, anchor);
    }
}
