internal sealed class TeleportHandler
{
    private enum TransferSource { Capsule, Npc }

    private TransferSource transferSource;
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
        transferSource = TransferSource.Npc;
    }

    private void HandleCapsuleMapSelection(int selected)
    {
        transferSource = TransferSource.Capsule;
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
            if (transferSource == TransferSource.Npc)
                Service.gI().requestChangeMap();
        }
        else
        {
            transferSource = TransferSource.Capsule;
        }

        return true;
    }
}
