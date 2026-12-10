using UnityEngine;

public sealed class SettingLayout : ModMenuLayout
{
    private readonly UiLabel title = new UiLabel("SETTINGS")
    {
        Align = 2,
        X = 8,
        Y = 4,
        Height = 22
    };

    private readonly UiLabel description = new UiLabel("Feature switches")
    {
        X = 8,
        Y = 30,
        Height = 20
    };

    private readonly UiToggle autoTrain = new UiToggle(
        "Auto Play", false, value => ModCommand.SendCommand(CmType.AUTO_TRAIN))
    {
        X = 8,
        Y = 56,
        Height = 26
    };

    private readonly UiToggle autoPickup = new UiToggle(
        "Auto Pickup", false, value => ModCommand.SendCommand(CmType.AUTO_PICKUP))
    {
        X = 8,
        Y = 88,
        Height = 26
    };

    private readonly UiToggle autoRevive = new UiToggle(
        "Auto Revive", false, value => ModCommand.SendCommand(CmType.AUTO_REVIVE))
    {
        X = 8,
        Y = 120,
        Height = 26
    };

    public SettingLayout()
    {
        root.Add(title);
        root.Add(description);
        root.Add(autoTrain);
        root.Add(autoPickup);
        root.Add(autoRevive);
    }

    public override void Draw(mGraphics g, int x, int y, int width, int height)
    {
        int controlWidth = Math.max(1, width - 16);
        title.Width = controlWidth;
        description.Width = controlWidth;
        autoTrain.Width = controlWidth;
        autoPickup.Width = controlWidth;
        autoRevive.Width = controlWidth;
        base.Draw(g, x, y, width, height);
    }
}
