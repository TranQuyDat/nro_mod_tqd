internal static partial class InventoryMod
{
    internal static bool IsActive(Panel panel)
    {
        return panel != null && panel == activePanel && panel.isShow &&
               panel.type == 0 && panel.currentTabIndex == 1;
    }

    internal static bool HandleInput(Panel panel)
    {
        if (!IsActive(panel))
        {
            ClearCurrentSelection(panel);
            return false;
        }

        if (GameCanvas.menu != null && GameCanvas.menu.showMenu)
            return false;

        if (GameCanvas.currentDialog != null)
            return false;

        if (IsDescriptionOpen(panel))
            return false;

        if (!GameCanvas.isPointerJustRelease)
            return false;

        if (pointerDragged)
        {
            ResetPointerTracking();
            return false;
        }

        int px = GameCanvas.px;
        int py = GameCanvas.py;

        if (IsInsideItemDescription(panel, px, py))
            return false;

        if (TryHandleSortButton(panel, px, py))
            return true;

        // Nhả chuột ở thanh Tab phía trên -> để game tự xử lý chuyển sang Tab Bản đồ, Kỹ năng, Bang hội...
        int contentTopScreen = GetScreenY(panel, panel.yScroll );
        if (py < contentTopScreen)
            return false;

        return TryHandleSortButton(panel, px, py) ||
               TryHandleBodyGrid(panel, px, py) ||
               TryHandleBagGrid(panel, px, py);
    }

    internal static void TrackPointer(Panel panel)
    {
        if (!IsActive(panel) || IsDescriptionOpen(panel))
        {
            ResetPointerTracking();
            return;
        }

        if (GameCanvas.isPointerDown)
        {
            int left = GetScreenX(panel, panel.xScroll);
            int top = GetScreenY(panel, GetBagGridTop(panel));
            int height = GetBagViewportHeight(panel);
            bool overGrid = GameCanvas.px >= left && GameCanvas.px < left + panel.wScroll &&
                            GameCanvas.py >= top && GameCanvas.py < top + height;

            if (!pointerTracking && overGrid)
            {
                pointerTracking = true;
                pointerDragged = false;
                pointerStartY = GameCanvas.py;
                pointerStartScroll = panel.cmy;
            }
            else if (pointerTracking &&
                     (System.Math.Abs(GameCanvas.py - pointerStartY) > 5 ||
                      panel.cmy != pointerStartScroll))
            {
                pointerDragged = true;
            }
        }
        else if (!GameCanvas.isPointerJustRelease)
        {
            ResetPointerTracking();
        }
    }

    internal static bool CaptureEquipmentPointer(Panel panel)
    {
        if (!IsActive(panel) || IsDescriptionOpen(panel))
        {
            equipmentPointerDown = false;
            equipmentPointerDragged = false;
            return false;
        }

        if (equipmentPointerDown)
        {
            if (GameCanvas.isPointerDown)
            {
                if (System.Math.Abs(GameCanvas.px - equipmentPointerStartX) > 5 ||
                    System.Math.Abs(GameCanvas.py - equipmentPointerStartY) > 5)
                {
                    equipmentPointerDragged = true;
                }
                return true;
            }

            equipmentPointerDown = false;
            if (equipmentPointerDragged)
            {
                equipmentPointerDragged = false;
                ConsumePointer(panel);
                return true;
            }
            return false;
        }

        if (!GameCanvas.isPointerDown || !IsInEquipmentArea(panel, GameCanvas.px, GameCanvas.py))
            return false;

        equipmentPointerDown = true;
        equipmentPointerDragged = false;
        equipmentPointerStartX = GameCanvas.px;
        equipmentPointerStartY = GameCanvas.py;
        panel.pointerIsDowning = false;
        return true;
    }

    private static bool TryHandleSortButton(Panel panel, int px, int py)
    {
        int buttonX = GetScreenX(panel, panel.xScroll + panel.wScroll - ButtonWidth - 4);
        int buttonY = GetScreenY(panel, GetSortButtonY(panel));
        if (!Res.inRect(buttonX, buttonY, ButtonWidth, ButtonHeight, px, py))
            return false;

        Service.gI().getBag(0);
        ClearCurrentSelection(panel);
        panel.cmy = 0;
        panel.cmtoY = 0;
        UpdateScrollRange(panel);

        ConsumePointer(panel);
        SoundMn.gI().panelClick();
        return true;
    }

    private static bool TryHandleBodyGrid(Panel panel, int px, int py)
    {
        int gridLeft = GetScreenX(panel, panel.xScroll);
        int contentTop = GetScreenY(panel, panel.yScroll + 21);
        int bagGridTop = GetScreenY(panel, GetBagGridTop(panel));
        if (px < gridLeft || px >= gridLeft + panel.wScroll || py < contentTop || py >= bagGridTop)
            return false;

        int index = GetEquipmentIndex(panel, px, py);
        Item[] body = GetBody();
        Item item = (body != null && index >= 0 && index < body.Length) ? body[index] : null;
        return CommitSelection(panel, index, false, item);
    }

    private static bool TryHandleBagGrid(Panel panel, int px, int py)
    {
        int gridLeft = GetScreenX(panel, panel.xScroll);
        int gridTop = GetScreenY(panel, GetBagGridTop(panel));
        int viewportHeight = GetBagViewportHeight(panel);
        if (!Res.inRect(gridLeft, gridTop, panel.wScroll, viewportHeight, px, py))
            return false;

        int cellSize = GetCellSize(panel);
        int column = (px - gridLeft) / cellSize;
        int row = (py - gridTop + panel.cmy) / cellSize;
        if (column < 0 || column >= GridColumns || row < 0)
        {
            ConsumePointer(panel);
            return true;
        }

        int index = row * GridColumns + column;
        Item[] bag = GetBag();
        Item item = (bag != null && index < bag.Length) ? bag[index] : null;
        return CommitSelection(panel, index, true, item);
    }

    private static bool CommitSelection(Panel panel, int index, bool isBag, Item item)
    {
        ConsumePointer(panel);

        if (item == null || index < 0)
        {
            ClearCurrentSelection(panel);
            return true;
        }

        SetCurrentSelection(panel, index, isBag, item);
        SoundMn.gI().panelClick();
        panel.doFireInventory();

        return true;
    }
}
