using System;
using System.Collections.Generic;
using BepInEx;
using UnityEngine;

//Base Class
public abstract class ModMenuOption
{
    public string Label { get; private set; }

    protected ModMenuOption(string label)
    {
        Label = label;
    }

    public virtual string GetDisplayLabel()
    {
        return Label;
    }

    public abstract void Select(ModMenuDialog menu);
}


// Child Classes
public class ToggleMenuOption : ModMenuOption
{
    public bool IsEnabled { get; private set; }
    public CmType CommandType { get; private set; }

    public ToggleMenuOption(string label , CmType commandType)
        : base(label)
    {
        IsEnabled = false;
        CommandType = commandType;
    }

    public override string GetDisplayLabel()
    {
        return Label + "\n" + (IsEnabled ? "ON" : "OFF");
    }

    public override void Select(ModMenuDialog menu)
    {
        IsEnabled = !IsEnabled;
        Debug.Log(Label + ": " + (IsEnabled ? "ON" : "OFF"));

        // Nối chức năng game thật tại đây.
        ModCommand.SendCommand(CommandType);

    }
}
public enum LayoutType
{
    SETTINGS_LAYOUT, MAP_LAYOUT,
}
public class LayoutMenuOption : ModMenuOption
{


    public LayoutType Type { get; private set; }

    public LayoutMenuOption(string title , LayoutType type)
        : base(title)
    {
        Type = type;
    }

    public override void Select(ModMenuDialog menu)
    {
        if(Type == LayoutType.SETTINGS_LAYOUT)
        {
            menu.ShowLayout(new SettingsMenuLayout());
        }
        else if(Type == LayoutType.MAP_LAYOUT)
        {
            menu.ShowLayout(new MapMenuLayout());
        }
    }
}

