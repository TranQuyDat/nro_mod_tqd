internal static partial class InventoryMod
{
    // Kiểm tra xem Panel hiện tại có đang mở đúng tab Hành trang của mod hay không
    internal static bool IsActive(Panel panel)
    {
        if (panel == null || !panel.isShow)
            return false;

        if (panel == GameCanvas.panel)
            return (panel.type == Panel.TYPE_MAIN && panel.currentTabIndex == 1)
                || (panel.type == Panel.TYPE_GIAODICH && panel.currentTabIndex == 0);

        if (panel == GameCanvas.panel2)
            return panel.type == Panel.TYPE_BODY
                || panel.type == Panel.TYPE_SHOP
                || panel.type == Panel.TYPE_BOX;

        return false;
    }

    // Xử lý toàn bộ sự kiện click/chạm chuột trên giao diện Hành trang mod
    internal static bool HandleInput(Panel panel)
    {
        if (!IsActive(panel))
        {
            ClearCurrentSelection(panel);
            return false;
        }

        // Bỏ qua nếu đang mở menu lựa chọn, hộp thoại xác nhận, hoặc khung chi tiết item
        if ((GameCanvas.menu != null && GameCanvas.menu.showMenu) ||
            GameCanvas.currentDialog != null ||
            IsDescriptionOpen(panel))
        {
            return false;
        }

        // Chỉ xử lý hành động bấm khi người chơi vừa nhả chuột
        if (!GameCanvas.isPointerJustRelease)
            return false;

        // Nếu vừa thao tác vuốt/cuộn danh sách thì hủy không tính là click chọn đồ
        if (pointerDragged)
        {
            ResetPointerTracking();
            return false;
        }

        int px = GameCanvas.px;
        int py = GameCanvas.py;

        // Không xuyên click qua khung thông tin chi tiết vật phẩm
        if (IsInsideItemDescription(panel, px, py))
            return false;

        // Kiểm tra nút "Sắp xếp" (bỏ qua khi ở trong Giao dịch)
        if (panel.type != Panel.TYPE_GIAODICH && TryHandleSortButton(panel, px, py))
            return true;

        // Nhả chuột ở thanh Tab phía trên (y < yScroll) -> nhường quyền chuyển tab cho game
        if (py < GetScreenY(panel, panel.yScroll))
            return false;

        // Xử lý chọn ô trên lưới Trang bị mặc (Body) hoặc lưới Túi đồ (Bag)
        return TryHandleBodyGrid(panel, px, py) ||
               TryHandleBagGrid(panel, px, py);
    }

    // Theo dõi thao tác nhấn giữ và kéo chuột trên lưới Túi đồ để phân biệt giữa "vuốt cuộn" và "click chọn"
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

    // Chặn sự kiện kéo chuột trong vùng Trang bị đang mặc (Body) để không làm trôi thanh cuộn Túi đồ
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

    // Xử lý khi người chơi bấm vào nút "Sắp xếp"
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

    // Xử lý click vào các ô Trang bị đang mặc trên người (Body)
    private static bool TryHandleBodyGrid(Panel panel, int px, int py)
    {
        if (panel.type == Panel.TYPE_GIAODICH)
            return false;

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

    // Xử lý click vào các ô vật phẩm trong Túi đồ (tính theo đúng tọa độ từng ô đang hiển thị sau khi cuộn)
    private static bool TryHandleBagGrid(Panel panel, int px, int py)
    {
        int gridLeft = GetScreenX(panel, panel.xScroll);
        int gridTop = GetScreenY(panel, GetBagGridTop(panel));
        int viewportHeight = GetBagViewportHeight(panel);
        if (!Res.inRect(gridLeft, gridTop, panel.wScroll, viewportHeight, px, py))
            return false;

        Item[] bag = GetBag();
        if (bag == null || bag.Length == 0)
        {
            ConsumePointer(panel);
            return true;
        }

        int cellSize = GetCellSize(panel);
        for (int i = 0; i < bag.Length; i++)
        {
            int cellX = gridLeft + (i % GridColumns) * cellSize;
            int cellY = gridTop + (i / GridColumns) * cellSize - panel.cmy;

            // Bỏ qua các ô đã trượt ra khỏi khung nhìn
            if (cellY + cellSize <= gridTop || cellY >= gridTop + viewportHeight)
                continue;

            if (px >= cellX && px < cellX + cellSize &&
                py >= cellY && py < cellY + cellSize)
            {
                return CommitSelection(panel, i, true, bag[i]);
            }
        }

        // Click vào khoảng trống bên dưới -> hủy chọn
        ClearCurrentSelection(panel);
        ConsumePointer(panel);
        return true;
    }

    // Xác nhận chọn vật phẩm và mở đúng menu chức năng theo từng loại màn hình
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

        int mainType = GameCanvas.panel != null ? GameCanvas.panel.type : panel.type;
        if (mainType == Panel.TYPE_BOX)
            panel.doFireBox();
        else
            panel.doFireInventory();

        return true;
    }
}
