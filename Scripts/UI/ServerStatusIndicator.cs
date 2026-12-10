internal static class ServerStatusIndicator
{
    public static void Draw(mGraphics graphics)
    {
        if (graphics == null)
            return;

        graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);

        Session_ME session = Session_ME.gI();
        if (session != null && session.isConnected())
        {
            mFont.tahoma_7b_blue.drawString(
                graphics, "Server: Connected",
                GameCanvas.w - 5, 38, mFont.RIGHT);
        }
        else
        {
            mFont.tahoma_7b_red.drawString(
                graphics, "Server: Disconnected",
                GameCanvas.w - 5, 38, mFont.RIGHT);
        }
    }
}
