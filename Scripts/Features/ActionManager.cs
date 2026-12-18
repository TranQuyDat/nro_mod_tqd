
using System;


class ActionManager
{
    bool initialized;

    public void Init()
    {
        if (initialized)
            return;

        ModCommand.OnCommand += HandleCommand;
        initialized = true;
    }

    public void Dispose()
    {
        if (!initialized)
            return;

        ModCommand.OnCommand -= HandleCommand;
        initialized = false;
    }

    void HandleCommand(CmType cm)
    {
        switch (cm)
        {
            case CmType.AUTO_TRAIN: AutoTrain(); break;
            case CmType.AUTO_PICKUP: AutoPickup(); break;
            case CmType.AUTO_MAP: AutoMap(); break;
            case CmType.AUTO_BUFF: AutoBuff(); break;
        }
    }

    void AutoTrain()
    {
        
    }
    void AutoPickup()
    {
        
    }
    void AutoMap()
    {
        
    }
    void AutoBuff()
    {
        
    }
}
