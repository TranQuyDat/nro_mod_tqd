internal static partial class InventoryMod
{
    internal static bool IsActive(Panel panel)
    {
        return panel != null && panel == activePanel && panel.isShow &&
               panel.type == 0 && panel.currentTabIndex == 1;
    }

    internal static bool HandleInput(Panel panel)
    {
        if (!IsActive(panel) || !GameCanvas.isPointerJustRelease)
            return false;

        if (pointerDragged)
        {
            ResetPointerTracking();
            return false;
        }

        if (IsInsideItemDescription(panel, GameCanvas.px, GameCanvas.py))
            return false;

        int buttonX = GetScreenX(panel, panel.xScroll + panel.wScroll - ButtonWidth - 4);
        int buttonY = GetScreenY(panel, 80);
        if (Res.inRect(buttonX, buttonY, ButtonWidth, ButtonHeight,
            GameCanvas.px, GameCanvas.py))
        {
            Char character = Char.myCharz();
            if (character != null)
            {
                character.bagSort();
                ClearSelection(panel, false);
                panel.cmy = 0;
                panel.cmtoY = 0;
                UpdateScrollRange(panel);
            }
            GameCanvas.isPointerJustRelease = false;
            ResetPointer(panel);
            ResetPointerTracking();
            SoundMn.gI().panelClick();
            return true;
        }

        int gridLeft = GetScreenX(panel, panel.xScroll);
        int contentTop = GetScreenY(panel, panel.yScroll + 21);
        int bagGridTop = GetScreenY(panel, GetBagGridTop(panel));
        if (GameCanvas.px >= gridLeft && GameCanvas.px < gridLeft + panel.wScroll &&
            GameCanvas.py >= contentTop && GameCanvas.py < bagGridTop)
        {
            int equipmentIndex = GetEquipmentIndex(panel, GameCanvas.px, GameCanvas.py);
            Char character = Char.myCharz();
            Item[] body = character == null ? null : character.arrItemBody;
            if (body != null && equipmentIndex >= 0 && equipmentIndex < body.Length &&
                body[equipmentIndex] != null)
            {
                SelectItem(panel, equipmentIndex, body[equipmentIndex], true);
                SoundMn.gI().panelClick();
                if (FireInventoryMethod != null)
                    FireInventoryMethod.Invoke(panel, null);
            }
            else
            {
                ClearSelection(panel, true, equipmentIndex);
            }

            GameCanvas.isPointerJustRelease = false;
            ResetPointer(panel);
            ResetPointerTracking();
            return true;
        }

        int cellWidth = panel.wScroll / GridColumns;
        int gridViewportHeight = GetBagViewportHeight(panel);
        int gridTop = GetScreenY(panel, GetBagGridTop(panel));
        if (!Res.inRect(gridLeft, gridTop, panel.wScroll,
            gridViewportHeight, GameCanvas.px, GameCanvas.py))
        {
            return false;
        }

        int column = (GameCanvas.px - gridLeft) / cellWidth;
        int row = (GameCanvas.py - gridTop + panel.cmy) / cellWidth;
        if (column >= GridColumns)
        {
            GameCanvas.isPointerJustRelease = false;
            ResetPointer(panel);
            return true;
        }

        int itemIndex = row * GridColumns + column;
        Item[] bag = GetBag();
        if (bag == null || itemIndex >= bag.Length)
        {
            GameCanvas.isPointerJustRelease = false;
            ResetPointer(panel);
            ResetPointerTracking();
            return true;
        }

        Item selectedItem = bag[itemIndex];
        if (selectedItem == null)
        {
            ClearSelection(panel, false);
            GameCanvas.isPointerJustRelease = false;
            ResetPointer(panel);
            ResetPointerTracking();
            return true;
        }

        SelectItem(panel, itemIndex, selectedItem, false);
        ResetPointerTracking();
        GameCanvas.isPointerJustRelease = false;
        ResetPointer(panel);
        SoundMn.gI().panelClick();
        if (FireInventoryMethod != null)
            FireInventoryMethod.Invoke(panel, null);
        return true;
    }

    internal static void TrackPointer(Panel panel)
    {
        if (!IsActive(panel))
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

    internal static void SyncBagPointerSelection(Panel panel)
    {
        if (!IsActive(panel) || !GameCanvas.isPointerDown)
            return;

        int left = GetScreenX(panel, panel.xScroll);
        int top = GetScreenY(panel, GetBagGridTop(panel));
        if (!Res.inRect(left, top, panel.wScroll, GetBagViewportHeight(panel),
            GameCanvas.px, GameCanvas.py))
        {
            return;
        }

        int column = (GameCanvas.px - left) / (panel.wScroll / GridColumns);
        int row = (GameCanvas.py - top + panel.cmy) / (panel.wScroll / GridColumns);
        if (column < 0 || column >= GridColumns || row < 0)
            return;

        int index = row * GridColumns + column;
        Item[] bag = GetBag();
        if (bag == null || index >= bag.Length)
            return;

        if (GridSelectionField != null)
            GridSelectionField.SetValue(panel, index);
        if (PageField != null)
            PageField.SetValue(panel, 1);
        if (SelectedGridItemField != null)
            SelectedGridItemField.SetValue(panel, bag[index]);
        hasSelection = true;
    }

    internal static bool CaptureEquipmentPointer(Panel panel)
    {
        if (!IsActive(panel))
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
                GameCanvas.isPointerJustRelease = false;
                ResetPointer(panel);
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
        ResetPointer(panel);
        return true;
    }
}
