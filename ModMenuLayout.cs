public abstract class ModMenuLayout
{
    public abstract void Draw(
        mGraphics g, int x, int y, int width, int height);

    public virtual void PointerUp(int x, int y)
    {
    }
}

public class SettingsMenuLayout : ModMenuLayout
{
    private bool exampleSetting;

    public override void Draw(
        mGraphics g, int x, int y, int width, int height)
    {
        mFont.tahoma_7b_yellow.drawString(
            g, "SETTINGS", x + width / 2, y + 8, 2);

        mFont.tahoma_7b_white.drawString(
            g, "Example setting:", x + 8, y + 36, 0);

        mFont.tahoma_7b_white.drawString(
            g,
            exampleSetting ? "ON" : "OFF",
            x + width - 8,
            y + 36,
            1);

        mFont.tahoma_7_white.drawString(
            g, "Tap this row to toggle", x + 8, y + 60, 0);
    }

    public override void PointerUp(int x, int y)
    {
        if (y >= 28 && y <= 55)
            exampleSetting = !exampleSetting;
    }
}

public class MapMenuLayout : ModMenuLayout
{
    public override void Draw(
        mGraphics g, int x, int y, int width, int height)
    {
        mFont.tahoma_7b_yellow.drawString(
            g, "MAP", x + width / 2, y + 8, 2);

        mFont.tahoma_7_white.drawString(
            g, "Map layout goes here.", x + 8, y + 36, 0);
    }
}