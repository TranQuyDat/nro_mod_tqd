internal static partial class InventoryMod
{
    // Kiểm tra xem Panel hiện tại có đang mở đúng tab Hành trang (type == 0, tab == 1) của mod hay không
    internal static bool IsActive(Panel panel)
    {
        return panel != null && panel == activePanel && panel.isShow &&
               panel.type == 0 && panel.currentTabIndex == 1;
    }

    // Xử lý toàn bộ sự kiện click/chạm chuột trên giao diện Hành trang mod
    internal static bool HandleInput(Panel panel)
    {
        // Nếu không phải tab Hành trang của mod thì xóa chọn và nhường quyền điều khiển cho game
        if (!IsActive(panel))
        {
            ClearCurrentSelection(panel);
            return false;
        }

        // Bỏ qua nếu đang mở menu lựa chọn (Sử dụng/Vứt...), hộp thoại xác nhận, hoặc khung chi tiết item
        if (GameCanvas.menu != null && GameCanvas.menu.showMenu)
            return false;

        if (GameCanvas.currentDialog != null)
            return false;

        if (IsDescriptionOpen(panel))
            return false;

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

        // Ưu tiên kiểm tra nút "Sắp xếp" nằm ở góc trên bên phải trước tiên
        if (TryHandleSortButton(panel, px, py))
            return true;

        // Nhả chuột ở thanh Tab phía trên (y < yScroll) -> trả về false để game tự chuyển sang Tab Bản đồ, Kỹ năng, Bang hội...
        int contentTopScreen = GetScreenY(panel, panel.yScroll);
        if (py < contentTopScreen)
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

            // Bắt đầu nhấn chuột trong vùng lưới Túi đồ -> lưu tọa độ và vị trí cuộn ban đầu
            if (!pointerTracking && overGrid)
            {
                pointerTracking = true;
                pointerDragged = false;
                pointerStartY = GameCanvas.py;
                pointerStartScroll = panel.cmy;
            }
            // Nếu di chuyển chuột quá 5px hoặc khung hình đã cuộn -> đánh dấu là đang kéo (drag)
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

    // Chặn sự kiện kéo chuột trong vùng Trang bị đang mặc (Body) để không làm trôi thanh cuộn của Túi đồ phía dưới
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
                // Đánh dấu là kéo chuột nếu di chuyển quá 5px trong vùng đồ mặc
                if (System.Math.Abs(GameCanvas.px - equipmentPointerStartX) > 5 ||
                    System.Math.Abs(GameCanvas.py - equipmentPointerStartY) > 5)
                {
                    equipmentPointerDragged = true;
                }
                return true;
            }

            // Khi nhả chuột: nếu trước đó là thao tác kéo thì nuốt sự kiện luôn, không mở menu đồ mặc
            equipmentPointerDown = false;
            if (equipmentPointerDragged)
            {
                equipmentPointerDragged = false;
                ConsumePointer(panel);
                return true;
            }
            return false;
        }

        // Bắt đầu nhấn chuột trong vùng lưới Trang bị mặc
        if (!GameCanvas.isPointerDown || !IsInEquipmentArea(panel, GameCanvas.px, GameCanvas.py))
            return false;

        equipmentPointerDown = true;
        equipmentPointerDragged = false;
        equipmentPointerStartX = GameCanvas.px;
        equipmentPointerStartY = GameCanvas.py;
        panel.pointerIsDowning = false;
        return true;
    }

    // Xử lý khi người chơi bấm vào nút "Sắp xếp" (gửi gói tin -36 lên Server để dồn túi đồ)
    private static bool TryHandleSortButton(Panel panel, int px, int py)
    {
        int buttonX = GetScreenX(panel, panel.xScroll + panel.wScroll - ButtonWidth - 4);
        int buttonY = GetScreenY(panel, GetSortButtonY(panel));
        if (!Res.inRect(buttonX, buttonY, ButtonWidth, ButtonHeight, px, py))
            return false;

        Service.gI().getBag(0); // Gửi yêu cầu sắp xếp hành trang lên Server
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

    // Xử lý click vào các ô vật phẩm trong Túi đồ (Bag, có tính bù vị trí cuộn panel.cmy)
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

    // Xác nhận chọn vật phẩm, phát âm thanh click và mở menu chức năng (Sử dụng / Tháo / Vứt...)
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
