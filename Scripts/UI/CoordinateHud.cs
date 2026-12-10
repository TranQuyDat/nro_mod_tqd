using UnityEngine;

public sealed class CoordinateHud
{
    private string text = string.Empty;
    private GUIStyle style;
    private int lastX;
    private int lastY;
    private bool hasPosition;

    public void Update()
    {
        Char character = Char.myCharz();
        if (character == null)
        {
            text = string.Empty;
            hasPosition = false;
            return;
        }

        if (!hasPosition || character.cx != lastX || character.cy != lastY)
        {
            lastX = character.cx;
            lastY = character.cy;
            hasPosition = true;
            text = "X: " + lastX + " Y: " + lastY;
        }
    }

    public void Draw()
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.normal.textColor = new Color32(0, 0, 139, 255);
        }

        GUI.Label(new Rect(10f, 10f, 220f, 24f), text, style);
    }
}
