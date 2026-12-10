using System;

public enum CmType
{
    AUTO_TRAIN, AUTO_PICKUP, AUTO_REVIVE,
    AUTO_MAP, AUTO_BUFF,
    
}

class ModCommand
{
    public static event Action<CmType> OnCommand;

    public static void SendCommand(CmType cm)
    {
        OnCommand?.Invoke(cm);
    }
}