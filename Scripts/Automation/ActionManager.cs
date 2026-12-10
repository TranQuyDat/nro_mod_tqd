
using System;
using System.Collections.Generic;


class ActionManager
{
    Dictionary<CmType, Action> actions;
    bool initialized;

    public void Init()
    {
        if (initialized)
            return;

        actions = new Dictionary<CmType, Action>
        {
            {CmType.AUTO_TRAIN,AutoTrain},
            {CmType.AUTO_PICKUP,AutoPickup},
            {CmType.AUTO_MAP,AutoMap},
            {CmType.AUTO_BUFF,AutoBuff}
        };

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
        if (actions.TryGetValue(cm, out Action action))
        {
            action.Invoke();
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