
using System;
using System.Collections.Generic;


class ActionManager
{
    Dictionary<CmType, Action> actions;

    public void Init()
    {
        actions = new Dictionary<CmType, Action>
        {
            {CmType.AUTO_TRAIN,AutoTrain},
            {CmType.AUTO_PICKUP,AutoPickup},
            {CmType.AUTO_MAP,AutoMap},
            {CmType.AUTO_BUFF,AutoBuff}
        };

        ModCommand.OnCommand += HandleCommand;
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