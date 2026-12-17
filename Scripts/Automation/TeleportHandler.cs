internal sealed class TeleportHandler
{
    private bool isNpcTransfer;
    private bool initialized;

    public void Initialize()
    {
        if (initialized)
            return;

        GameEvents.OnConfirmMenu += HandleConfirmMenu;
        GameEvents.OnSelectCapsuleMap += HandleCapsuleMapSelection;
        GameEvents.OnTeleport += HandleTeleport;
        initialized = true;
    }

    public void Dispose()
    {
        if (!initialized)
            return;

        GameEvents.OnConfirmMenu -= HandleConfirmMenu;
        GameEvents.OnSelectCapsuleMap -= HandleCapsuleMapSelection;
        GameEvents.OnTeleport -= HandleTeleport;
        initialized = false;
    }

    private void HandleConfirmMenu(short npcId, sbyte select)
    {
        isNpcTransfer = true;
    }

    private void HandleCapsuleMapSelection(int selected)
    {
        isNpcTransfer = false;
    }

    private bool HandleTeleport(Teleport teleport)
    {
        Char character = Char.myCharz();
        if (teleport == null || character == null ||
            teleport.id != character.charID)
        {
            return true;
        }

        if (!teleport.isDown)
        {
            if (isNpcTransfer)
                Service.gI().requestChangeMap();
        }
        else
        {
            isNpcTransfer = false;
        }

        return true;
    }
}
