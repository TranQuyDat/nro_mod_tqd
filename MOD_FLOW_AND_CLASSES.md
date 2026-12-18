# Luồng hoạt động và mô tả từng file

Tài liệu này mô tả **hành vi có trong mã nguồn hiện tại** của repository, không phải danh sách tính năng dự kiến. Các class như `Char`, `GameScr`, `Service`, `Teleport`, `TileMap`, `Dialog` và `mGraphics` thuộc game/Unity, được tham chiếu từ các assembly bên ngoài project.

## 1. Kiến trúc tổng quan

```mermaid
flowchart TD
    A["BepInEx tạo ModEntry"] --> B["Awake: tạo module, đăng ký listener"]
    B --> C["Harmony.PatchAll"]
    A --> D["Start: nạp map_data.bin"]
    E["ModEntry.Update()"] --> F["AutoMap.Update()"]
    F --> G["GameEvents.RaiseUpdate()"]
    G --> H["UI / WindowManager / MapRouteRecorder"]
    E --> I["PacketDispatcher.Tick()"]
    K["Game gọi hàm được patch"] --> L["GamePatches"]
    L --> M["GameEvents"]
    M --> N["AutoMap / MapRouteStore / TeleportHandler"]
    O["OnGUI"] --> P["Pointer, wheel và HUD của menu"]
    Q["OnDestroy"] --> R["Gỡ listener, dừng module, unpatch Harmony"]
```

Các thành phần có ba vai trò chính:

1. **`ModEntry` là composition root**: tạo module, điều phối tick theo thứ tự rõ ràng, nạp dữ liệu và cài Harmony.
2. **`GamePatches` là adapter từ game sang mod**: bắt các hàm game cần quan sát hoặc thay đổi, rồi gọi `GameEvents` hoặc xử lý một thao tác giao diện cụ thể.
3. **`GameEvents` là event bus nội bộ**: chuyển tín hiệu đến module đã đăng ký. Module chịu trách nhiệm đăng ký và hủy đăng ký listener theo vòng đời/trạng thái của chính nó.

## 2. Vòng đời của plugin

### 2.1 `Awake()`

Khi BepInEx khởi tạo plugin, `ModEntry.Awake()`:

1. Lưu `ModEntry.Instance`, bật chạy nền và đặt target frame rate ban đầu là 60.
2. Tạo `CharMod`, `AutoMap`, `TeleportHandler`, `WindowManager`, `ActionManager` và `ModMenuDialog`.
3. Thêm các mục vào thanh menu: Auto Play, Auto Pickup, Auto Revive, Map và Settings.
4. Khởi tạo `MapRouteRecorder`, `AutoMap`, `TeleportHandler`, `WindowManager`, menu và `ActionManager`.
5. Gọi `Harmony.PatchAll()` để cài các patch khai báo trong `GamePatches.cs`.
6. Gọi `SetGameSpeed(2f)`, tức đặt `Time.timeScale = 2` và `Time.fixedDeltaTime = 0.04`.

### 2.2 `Start()`

`ModEntry.Start()` gọi `AutoMap.LoadData()`, hàm này chuyển tiếp đến `MapRouteRepository.LoadData()` và cập nhật dữ liệu trong `MapRouteStore`. Dữ liệu tuyến được đọc từ `map_data.bin` trong `Paths.PluginPath`. Nếu file không tồn tại hoặc không hợp lệ, repository ghi log và hiển thị dialog lỗi; file không được tự tạo khi load thất bại.

### 2.3 Mỗi frame

- `ModEntry.Update()` gọi `AutoMap.Update()` trước, sau đó dispatch `GameEvents.RaiseUpdate()` cho UI, recorder và các module khác; cuối cùng gọi `PacketDispatcher.Tick()`. AutoMap không còn tự đăng ký vào event bus.
- `GameEvents` gọi snapshot các subscriber đã đăng ký. Mỗi subscriber được gọi riêng; lỗi của một listener được log và không chặn các listener còn lại.
- `ModEntry.LateUpdate()` ép `Time.timeScale` trở lại 2 nếu một phần khác thay đổi nó.
- `ModMenuDialog` nhận `OnUpdate` để cập nhật HUD tọa độ, phím X và polling chuột.
- `WindowManager` nhận `OnUpdate` để xử lý F10.
- `MapRouteRecorder` chỉ nhận `OnUpdate` khi đang bật ghi map; `MapRouteStore` chỉ giữ danh sách cạnh và revision.
- `AutoMap.Update()` được gọi trực tiếp mỗi frame từ `ModEntry`; state `Stopped` trả về ngay, các state còn lại kiểm tra map và thực thi cạnh hiện tại.

`ModEntry.OnGUI()` chuyển event GUI đến menu và vẽ HUD tọa độ. `ModEntry.IsGameBusy()` trả về bận nếu không có nhân vật, nhân vật khóa phím, game đang loading/wait, `InfoDlg` đang hiện hoặc trạng thái nhân vật là 14.

### 2.4 Khi plugin bị hủy

`ModEntry.OnDestroy()` gỡ listener của menu, `WindowManager`, `TeleportHandler`, `AutoMap`, `MapRouteRecorder` và `ActionManager`; đóng dialog nếu chính menu mod đang là dialog hiện tại; gọi `Harmony.UnpatchSelf()` và xóa `ModEntry.Instance`.

## 3. Event bus và Harmony

### 3.1 Các event của `GameEvents`

| Event | Dữ liệu | Ý nghĩa |
|---|---|---|
| `OnUpdate` | Không có | Tick module cần xử lý theo frame. |
| `OnConfirmMenu` | `short npcId`, `sbyte select` | Game xác nhận một lựa chọn menu NPC. |
| `OnSelectCapsuleMap` | `int selected` | Người chơi chọn map trên giao diện capsule. |
| `OnTeleport` | `Teleport` | Game chuẩn bị vẽ/xử lý một hiệu ứng teleport; listener quyết định có chạy hàm gốc không. |
| `OnSendChat` | `string text` | Module có thể nhận và tiêu thụ lệnh chat nội bộ. |

`GameEvents` tạo lại mảng snapshot khi listener thêm/bớt. Do đó vòng `RaiseUpdate()` duyệt mảng đã có sẵn thay vì dựng invocation list mới mỗi frame.

- Với event `Action`, lỗi listener được bắt và log riêng.
- `RaiseSendChat()` trả `true` nếu ít nhất một listener nhận lệnh; `SendChatPatch` dùng kết quả đó để chặn `Service.chat` gốc.
- `RaiseTeleport()` mặc định cho phép hàm gốc. Chỉ cần một listener trả `false` thì kết quả cuối cùng chặn hàm gốc.

### 3.2 Patch trong `GamePatches.cs`

| Patch | Điểm hook | Tác dụng |
|---|---|---|
| `ConfirmMenuPatch` | `Service.confirmMenu(short, sbyte)` | Phát `OnConfirmMenu` trước hàm game. |
| `CapsuleMapSelectionPatch` | `Service.requestMapSelect(int)` | Phát `OnSelectCapsuleMap`. |
| `TeleportPatch` | `Teleport.addTeleport(Teleport)` | Chuyển quyết định đến `RaiseTeleport`; trả kết quả để cho phép/chặn hàm gốc. |
| `ClipboardPatch` | `TField.keyPressed(int)` | Với ô nhập đang focus, Ctrl+C sao chép và Ctrl+V dán qua Unity clipboard; các phím/trường hợp khác chạy hàm gốc. |
| `SendChatPatch` | `Service.chat(string)` | Chặn gửi chat gốc khi một listener đã xử lý nội dung như `automap...` hoặc `storemap`. |
| `SessionSendPatch` | `Session_ME.sendMessage(Message)` | Đưa mọi gói tin vào `PacketDispatcher`; gói đã được dispatch mới gọi lại luồng gửi gốc. |
| `ModMenuOverlayPatch` | `GameCanvas.paint(mGraphics)` | Vẽ menu mod nếu đang mở và trạng thái kết nối tại màn hình đăng nhập/server list. |
| `StatusModPatch` | `GameScr.paint(mGraphics)` | Vẽ thông tin FPS và map trong game sau khi `GameScr` vẽ xong. |
| `ModMenuInputPatch` | `GameScr.updateKey()` | Chặn hàm game ở frame click trong menu hoặc hitbox xanh; xóa toàn bộ pointer event để game và dialog khác không nhận click đó. Click ngoài vùng menu tiếp tục chạy hàm gốc. |

Trong assembly game đang được dùng, `updateKey()` gọi helper `updateKeyTouchControl()`, nơi có hitbox `(0, 0, 60, 50)`. Prefix không chặn toàn bộ hàm khi menu đang mở và không chặn các nút game ở vùng khác.

## 4. Luồng AutoMap

### 4.1 Nhận lệnh

Lệnh chat `automap<ID>` đi theo luồng:

```text
Service.chat
  -> SendChatPatch
  -> GameEvents.RaiseSendChat
  -> AutoMap.HandleChat
  -> AutoMap.Start(mapId)
```

`AutoMap.HandleChat()` nhận chuỗi bắt đầu bằng `automap` không phân biệt hoa/thường, parse phần còn lại thành số nguyên, gọi `Start()` và ẩn chat input. Cú pháp sai sẽ hiện thông báo.

Map menu không gửi lệnh chat: `MapMenuLayout.SelectMap()` gọi trực tiếp `ModEntry.Instance.autoMap.Start(mapId)`.

### 4.2 Tìm tuyến

`AutoMap.Start()` reset tuyến cũ, đặt map đích rồi:

1. Nếu đang ở map đích, báo đã đến và không đăng ký tuyến mới.
2. Nếu khác map đích, `FindRoute()` ưu tiên BFS trên các cạnh không dùng NPC Calich; chỉ xét cạnh đó nếu không tìm được đường khác.
3. Đồ thị là **có hướng**: mỗi `MapEdge` cho phép đi từ `currentMapId` đến `nextMapId`.
4. `FindRoute()` lần theo các cạnh BFS để dựng tuyến theo thứ tự di chuyển.
5. Nếu có tuyến, chuyển `CurrentState` sang `Ready`; `ModEntry.Update()` sẽ tiếp tục gọi feature theo frame.

Khi cạnh kế tiếp là NPC Calich (`npcId == 38`), `CalichHandler` giữ route chính, dùng BFS chọn map gần nhất trong các map Calich chưa thử (`27`, `28`, `29`), rồi khôi phục cạnh NPC 38 để thực hiện. Sau khi map đổi, AutoMap tiếp tục route đã tạm dừng.

### 4.3 State machine thực thi cạnh

`OnUpdate()` chỉ xử lý khi dữ liệu map đã tải, game không còn loading, cờ `Char.isLoadingMap` đã tắt và thời gian chờ chuyển map gốc của game đã hết. Nếu map đổi ngoài dự kiến, hàm tìm lại route bằng BFS. `ChangeMap()` xử lý cạnh hiện tại qua `HandleWaypoint()` hoặc `HandleNpc()`. `Teleport()` chỉ cập nhật tọa độ khi `CheckMapLoadDataAll()` cho phép.

**Cạnh waypoint (`type == 0`)**

1. Lấy nhân vật và chọn điểm đứng gần cạnh waypoint: `x + 25` hoặc `x - 25` tùy hướng nhân vật.
2. Gọi `CharMod.TeleportTo()` và chờ khoảng 1 giây.
3. Tìm waypoint gần nhất với tọa độ cạnh; gọi `waypoint.popup.command.performAction()` một lần.
4. Chờ game đổi map rồi tiếp tục route; không gọi lặp lại lệnh waypoint trong lúc chờ.

**Cạnh NPC (`type == 1`)**

1. Tìm NPC theo `npcId` trong map hiện tại.
2. Đưa nhân vật đến gần NPC bằng `CharMod.TeleportTo(npc.cx, npc.cy - 3)`, chờ khoảng 2 giây.
3. Gọi `Service.openMenu(npcId)`, chờ khoảng 1 giây.
4. Gửi lần lượt các `selectIndices` bằng `Service.confirmMenu`, cách nhau khoảng 0,45 giây.
5. Xóa popup/đóng menu NPC và chờ map đổi.

Khi map đổi đúng với cạnh đang chạy, AutoMap tiếp tục cạnh kế tiếp. Nếu sang map khác dự kiến, `AutoMap.Update()` tìm lại tuyến từ map mới. Đến map đích hoặc gặp lỗi không thể tiếp tục thì AutoMap dừng và chuyển `CurrentState` về `Stopped`.

### 4.4 Giới hạn di chuyển hiện tại

`CharMod.TeleportTo()` hiện **không** di chuyển theo từng đoạn 30px hoặc kiểm tra vật cản. Nó đặt tọa độ client trực tiếp, gọi `charMove()`, chờ 0,5 giây, gửi tọa độ với `y + 1`, chờ 0,5 giây rồi gửi lại tọa độ đích. Vì vậy không nên hiểu AutoMap hiện tại là pathfinding theo địa hình hay chạy bộ.

State `WaitingForMap` không có timeout. Nếu waypoint/NPC không làm đổi map, tuyến có thể chờ vô thời hạn.

## 5. Luồng ghi dữ liệu tuyến

### 5.1 Bật/tắt ghi

Các lệnh:

- `startstoremap`: bật ghi.
- `stopstoremap`: tắt ghi.
- `storemap`: đảo trạng thái ghi.

`MapRouteRecorder.HandleChat()` nhận lệnh, reset trạng thái map/toạ độ đang theo dõi, rồi đăng ký hoặc gỡ:

- `MapRouteRecorder.RecordCurrentPosition` trên `OnUpdate`.
- `NpcStoreChangeMap.RecordSelection` trên `OnConfirmMenu`.

### 5.2 Phát hiện cạnh khi map đổi

Trong lúc bật ghi, `RecordCurrentPosition()` bỏ qua tracking nếu nhân vật chưa tồn tại hoặc đang chết. Nếu nhân vật hợp lệ:

1. Lưu map hiện tại và tọa độ nhân vật mới nhất.
2. Map ID âm bị bỏ qua; map ID 0 vẫn được theo dõi. Khi ID đổi, thử lấy cạnh NPC đã thu thập bởi `NpcStoreChangeMap`.
3. Nếu không có chuỗi chọn NPC nhưng có tọa độ đã theo dõi, tạo cạnh waypoint từ tọa độ cuối trước khi map đổi.
4. Đưa cạnh vào queue ghi; coroutine xử lý queue và nhường ít nhất một frame giữa các phần tử. Lỗi I/O/permission khi ghi sẽ được báo và batch được đưa lại vào queue để thử lại.

### 5.3 Dạng file

Hai file nằm trong `Paths.PluginPath`:

- `map_data.bin`: nguồn dữ liệu được load và lưu.
- `map_data.txt`: bản mirror để đọc/debug; không phải nguồn load.

Binary format hiện là version 1:

```text
"DBMR"             4 byte magic
version            Int32
edgeCount          Int32
Mỗi cạnh:
  currentMapId     Int32
  nextMapId        Int32
  type             Int32  (0=waypoint, 1=NPC)
  x                Int32
  y                Int32
  npcId            Int32
  choiceCount      Int32
  selectIndices    choiceCount * Int32
```

File đọc được kiểm tra magic, version, số cạnh, số lựa chọn và không cho phép bytes dư ở cuối. Khi ghi, dữ liệu được ghi ra `.tmp`, sau đó replace/move vào file chính. Mỗi cặp `currentMapId|nextMapId` chỉ giữ một cạnh trong index; dữ liệu mới cho cùng cặp thay thế dữ liệu cũ.

`EdgeRevision` tăng sau lần nạp thành công và sau mỗi lần ghi thành công để `MapMenuLayout` biết khi nào cần cập nhật trạng thái map.

## 6. Ghi lựa chọn NPC và xử lý teleport

### `NpcStoreChangeMap`

Khi đang ghi map, mỗi `OnConfirmMenu(npcId, select)` được nhóm theo NPC và map nguồn. Nếu NPC/map thay đổi giữa chuỗi lựa chọn, nhóm cũ bị reset. Khi `MapRouteRecorder` phát hiện map đổi, class này trả về một `MapEdge` loại NPC chứa `npcId` và danh sách lựa chọn, rồi reset bộ nhớ tạm.

### `TeleportHandler`

`TeleportHandler` nghe `OnConfirmMenu`, `OnSelectCapsuleMap` và `OnTeleport`:

- Confirm menu NPC đánh dấu loại transfer là NPC.
- Chọn capsule đặt cờ transfer về capsule.
- Teleport không thuộc `Char.myCharz()` được để game xử lý.
- Với nhân vật hiện tại, handler tắt cờ `isTeleport`.
- Nếu `isDown == false`, transfer NPC sẽ gọi `requestChangeMap()`; hiệu ứng gốc bị chặn.
- Nếu `isDown == true`, đặt nhân vật về `A_STAND`, cập nhật `cy = y2`, gọi `charMove()`, reset cờ NPC và chặn hiệu ứng gốc.

## 7. Menu mod và chọn map

### 7.1 Bật/tắt menu

Menu là `ModMenuDialog`, kế thừa `Dialog` để tái sử dụng `paint(mGraphics)`; `IsOpen` dựa trên trạng thái overlay riêng, không phụ thuộc `GameCanvas.currentDialog`.

Menu có ba thao tác đóng/mở thông thường:

1. Phím `X`, chỉ khi chat không hiển thị, `tfChat` không focus và `TField.currentTField` không focus.
2. Nút `[X]` được vẽ ở góc trên phải của layout con đang mở.
3. Click-release trong hitbox góc trên trái của game.

`ToggleMenu()` chống toggle liên tiếp trong 0,25 giây. Menu là overlay riêng được vẽ bằng postfix của `GameCanvas.paint(mGraphics)`; không gán vào `GameCanvas.currentDialog`, nên dialog/thông báo của game vẫn chạy. Trạng thái mở không phụ thuộc vào dialog hiện tại. Phím `X`, nút `[X]` và click-release hitbox `(0, 0, 60, 50)` dùng để đóng/mở. Click ngoài menu không tự đóng.

`HandleGuiEvent()` chỉ tiêu thụ sự kiện bắt đầu trong panel hoặc trên nút menu; khi kéo ra ngoài, thao tác vẫn thuộc menu đến lúc nhả chuột. Click bên ngoài vùng menu được chuyển tiếp cho game. Harmony input patch xóa pointer game trong vùng overlay nhưng không chặn phím game.

### 7.2 Thanh menu và layout

`ModMenuDialog` vẽ thanh tùy chọn dưới màn hình, xử lý cuộn ngang và kéo bằng chuột trái. `LayoutMenuOption` mở `MapMenuLayout` hoặc `SettingsMenuLayout`. Layout con dùng tối đa nửa chiều rộng và nửa chiều cao màn hình (khoảng 1/4 diện tích), giới hạn theo vùng còn lại phía trên thanh menu; phần header dành cho nút `[X]`.

`MapMenuLayout`:

- Có bảy tab khu vực: `td`, `xd`, `nm`, `fz`, `tl`, `cold`, `khác`.
- Grid ba cột; nút cao 40px, gap ngang/dọc 12px. ID nhỏ nằm góc trái trên, tên map căn giữa và tự xuống dòng/đổi font để vừa nút; không vẽ dòng chữ trạng thái hoàn thành trên nút.
- Có thể bắt đầu kéo ở bất kỳ vị trí nào trong vùng danh sách, kể cả khe giữa các nút; kéo thumb scrollbar cũng cuộn danh sách.
- Wheel hoạt động trên danh sách và scrollbar; kéo từ 6px trở lên không được tính là click map.
- Đổi tab sẽ reset `scrollY`; tab đang chọn được tô màu riêng, không thêm dấu `*`.
- Tên hiển thị lấy theo ID từ `TileMap.mapNames`; thiếu tên thì dùng `Map <id>`.
- Nút map hiển thị `(id) tên`; màu nền phân biệt map đã có cạnh với map chưa có cạnh. Hover/press đổi màu, click có âm thanh và hiệu ứng nhấn khoảng 0,15 giây.
- Map được xem là đã có dữ liệu nếu xuất hiện ở đầu hoặc cuối ít nhất một cạnh trong `MapRouteStore.Edges`.
- Cache trạng thái hoàn thành được làm mới khi `MapRouteStore.EdgeRevision` hoặc số cạnh đổi.
- Click map gọi trực tiếp `Start(mapId)`, báo kết quả lên `GameScr.info1` và giữ menu mở.

Thứ tự ID được khai báo trong `RegionMapIds`:

- td: `21, 0, 1, 2, 3, 4, 5, 6, 47, 46, 45, 48, 49, 50, 24, 42, 27, 28, 29, 30, 39`.
- xd: `23, 14, 15, 16, 17, 18, 20, 19, 35, 36, 37, 38, 26, 44, 52, 41`.
- nm: `22, 7, 8, 9, 10, 11, 12, 13, 31, 32, 33, 34, 25, 43, 40`.
- fz: `68, 69, 70, 71, 72, 64, 65, 63, 66, 67, 73, 74, 75, 76, 77, 78, 81, 82, 83, 79, 80`.
- tl: `102, 92, 93, 94, 96, 97, 98, 99, 100, 103, 104, 95, 101`.
- cold/khác ưu tiên `105–110`, `53–62`, `84–91`, sau đó thêm ID còn lại từ `0` đến số map hiện có. Vì danh sách này dựa trên `TileMap.mapNames`, map mới có thể hiện ở Cold/Khác mà không cần thêm vào các mảng cố định.

## 8. Danh mục từng file

### 8.1 Source C# runtime

| File | Vai trò và luồng chính |
|---|---|
| `Scripts/Core/ModEntry.cs` | Entry point BepInEx. Tạo module, lắp menu, gọi initialize/`PatchAll`, phát update, vẽ HUD, ép game speed và dọn mọi subscription khi plugin dừng. |
| `Scripts/Core/GameEvents.cs` | Event bus tĩnh. Lưu delegate, duy trì snapshot subscriber cho từng event, dispatch listener riêng lẻ và log exception. Chứa các event update, NPC confirm, capsule selection, teleport và chat. |
| `Scripts/Integration/GamePatches.cs` | Harmony patch cho networking, chat, clipboard, menu overlay và status. |
| `Scripts/Integration/GamePatches.Inventory.cs` | Harmony patch cho vòng đời, input và vẽ inventory. |
| `Scripts/StatusMod.cs` | Vẽ trạng thái kết nối `Session_ME` ở góc trên phải, độc lập với menu và window manager. |
| `Scripts/Features/AutoMap.cs` | Nhận lệnh `automap<ID>`, quản lý `CurrentState` và cung cấp `Start/Stop/Reset/Update`. |
| `Scripts/Features/AutoMap.Navigation.cs` | Thực thi cạnh waypoint/NPC hiện tại. |
| `Scripts/Features/AutoMap.Routing.cs` | BFS, kiểm tra tải map và tìm waypoint. |
| `Scripts/Features/CalichHandler.cs` | Tạm giữ route chính khi gặp cạnh NPC 38, dò NPC qua các map Calich rồi trả cạnh đó cho AutoMap xử lý trước khi tiếp tục route. |
| `Scripts/Data/MapRouteStore.cs` | Chứa danh sách cạnh và revision dữ liệu route; không tự chạy update hay ghi file. |
| `Scripts/Features/MapRouteRepository.cs` | Đọc, kiểm tra và ghi `map_data.bin` cùng TXT mirror; cập nhật `MapRouteStore`. |
| `Scripts/Features/MapRouteRepository.Persistence.cs` | Ghi batch route an toàn qua file tạm. |
| `Scripts/Features/MapRouteRecorder.cs` | Nhận lệnh ghi route, theo dõi map/vị trí và flush các cạnh đã ghi vào repository. |
| `Scripts/Data/MapEdge.cs` | DTO của một cạnh chuyển map: map nguồn/đích, loại cạnh, waypoint `x/y`, `npcId` và danh sách lựa chọn menu. |
| `Scripts/Features/NpcStoreChangeMap.cs` | Gom các lựa chọn NPC trong lúc recording và dựng cạnh NPC sau khi map đổi. |
| `Scripts/Features/CharMod.cs` | Helper cập nhật vị trí client và báo `charMove`; `TeleportTo()` gửi tọa độ đích, tọa độ Y lệch 1, rồi đích lần nữa. `StopMovement()` xóa điểm/vận tốc và báo dừng. |
| `Scripts/Features/TeleportHandler.cs` | Nhận trạng thái NPC/capsule và điều chỉnh/chặn hiệu ứng `Teleport` của nhân vật hiện tại. |
| `Scripts/UI/ModMenuDialog.cs` | Dialog và lifecycle menu: thanh tùy chọn, layout, HUD tọa độ và toggle menu. |
| `Scripts/UI/ModMenuDialog.Input.cs` | Đọc input Unity, xử lý cuộn/kéo, hitbox và chặn input game khi menu đang tương tác. |
| `Scripts/Integration/GamePatches.Inventory.cs` | Harmony patch cho vòng đời, input và vẽ inventory. |
| `Scripts/UI/InventoryMod.cs` | Lưu state inventory và điều phối layout; các phần input, vẽ và hình học nằm ở partial file. |
| `Scripts/UI/InventoryMod.Input.cs` | Xử lý click, kéo và đồng bộ chọn item inventory. |
| `Scripts/UI/InventoryMod.Render.cs` | Vẽ ô trang bị, túi đồ, item, ID và nút sort. |
| `Scripts/UI/InventoryMod.Layout.cs` | Tính vùng hiển thị, scroll, selection và khôi phục layout gốc. |
| `Scripts/UI/Layout/ModMenuLayout.cs` | Định nghĩa API layout con; `MapMenuLayout.cs` triển khai tab, grid, cuộn, trạng thái map và chọn AutoMap; `SettingLayout.cs` chứa layout Settings. |
| `Scripts/UI/ModMenuDialog.Input.cs` | Poll input menu, điều phối chuột Unity và khóa input game khi cần. |
| `Scripts/UI/Layout/MapMenuLayout.Maps.cs` | Tạo map grid, lọc vùng, cập nhật cache và xử lý chọn map. |
| `Scripts/UI/Layout/ModMenuBar.Input.cs` | Pointer, kéo thanh menu và chọn mục. |
| `Scripts/UI/ModMenuOption.cs` | Các mục trong thanh menu: `ToggleMenuOption` đổi trạng thái rồi phát `ModCommand`; `LayoutMenuOption` tạo layout Settings/Map. |
| `Scripts/Core/Command.cs` | Enum `CmType` và static event `ModCommand.OnCommand` dùng để gửi lệnh từ menu tới `ActionManager`. |
| `Scripts/Networking/PacketDispatcher.cs` | Điều phối mọi gói tin; gửi ngay command chưa cấu hình, coalesce command được chỉ định và xếp hàng tuần tự trong ordered scope. |
| `Scripts/Features/ActionManager.cs` | Subscribe `ModCommand`, dispatch bằng `switch` theo `CmType`; một số handler hiện chỉ là stub và `AUTO_REVIVE` chưa có handler. |
| `Scripts/Integration/WindowManager.cs` | Nghe F10; trên Windows/Wine dùng `user32` để minimize/restore cửa sổ và giảm/tăng target frame rate. Trên nền tảng khác chỉ cảnh báo một lần. |
| `Scripts/Data/ModSetting.cs` | Class rỗng hiện tại, chưa tham gia runtime. |
| `Scripts/UI/Framework/` | UI base, layout, input và các primitive vẽ dùng chung. |
| `Scripts/UI/Framework/ModUiDraw.Inputs.cs` | Primitive vẽ controls và scrollbar dùng chung. |
| `Scripts/UI/Framework/UiLayout.Input.cs` | Input/scroll cho UI framework riêng của menu mod. |
| `Scripts/UI/Controls/` | Mỗi control (label, button, checkbox, toggle, textbox, area box, combobox) nằm trong file riêng. |

### 8.2 Build, tài liệu và tiện ích

| File/thư mục | Vai trò |
|---|---|
| `DragonBoyMod.csproj` | Cấu hình .NET Framework 3.5, ngôn ngữ latest, tham chiếu BepInEx/Harmony/Unity/Game assembly. `GameRoot` mặc định trỏ tới `../../Games/DragonBoy250_pc`, có thể override bằng MSBuild property. |
| `README.md` | Tóm tắt project, trạng thái tính năng và lệnh build/cài plugin. |
| `MOD_FLOW_AND_CLASSES.md` | Tài liệu chi tiết về lifecycle, event, AutoMap, lưu cạnh map và trách nhiệm từng file. |
| `.gitignore` | Bỏ qua IDE, build output, DLL game/BepInEx, log và archive; giữ quy tắc ngoại lệ `data.bin`. |
| `Tools/AccountKeyring/keyring_helper.py` | Tiện ích Python độc lập với plugin C#: lưu thông tin tài khoản trong Linux Secret Service qua `secret-tool`, giữ index ID ở `~/.config/DragonBoyMod/account-ids.json` và cung cấp thao tác list/save/load/delete qua socket loopback có token. Không có tham chiếu tới helper này trong mã C# hiện tại. |
| `Assets/Neon Scouter Saiyan Avatar.png` | Ảnh PNG đang có trong workspace. Hiện không có code/patch nào đọc ảnh này để thay logo game. |
| `Assets/Neon Scouter Saiyan Avatar.ico` | Icon đang có trong workspace. Hiện không được project hoặc runtime tham chiếu. |
| `Tools/AccountKeyring/__pycache__/keyring_helper.cpython-314.pyc` | Bytecode Python sinh tự động; không phải source runtime của mod C#. |
| `bin/`, `obj/` | Output/cache sinh từ build .NET, không phải source để chỉnh tay. |

## 9. Tính năng đang chạy và phần chưa hoàn thiện

### Đang có trong code

- AutoMap từ chat và Map Menu, với cạnh waypoint/NPC đã lưu.
- Ghi cạnh map bằng `startstoremap`, `stopstoremap`, `storemap`.
- Dialog mod, các layout map/settings, phím X và toggle tại hitbox game.
- Túi đồ dạng lưới có nhãn ID vật phẩm và nút gọi sort mặc định của game.
- Clipboard Ctrl+C/Ctrl+V trong `TField`.
- F10 minimize/restore trên nền tảng Windows-compatible.
- Hook xử lý teleport của nhân vật hiện tại.

### Chưa hoàn thiện hoặc có giới hạn

- `ActionManager.AutoTrain`, `AutoPickup`, `AutoMap`, `AutoBuff` đang rỗng; menu toggle chưa tự bật logic các tính năng đó. Mục Auto Revive cũng chưa có handler trong dictionary.
- `ModSetting` chưa được triển khai.
- `CharMod.TeleportTo()` đặt tọa độ trực tiếp; không thực hiện yêu cầu di chuyển từng đoạn 30px, dò chỗ trống hoặc tránh vật cản.
- `MapRouteRecorder` bỏ qua map ID âm; map ID 0 vẫn được ghi nhận.
- Route chỉ tốt bằng dữ liệu trong `map_data.bin`; BFS không tự khám phá map chưa có cạnh và chỉ đi theo chiều cạnh đã lưu.
- AutoMap chờ map đổi không có timeout.
- Tên/vị trí map trên UI dựa vào bảng `TileMap.mapNames` và các ID cố định trong `MapMenuLayout`; tab Cold/Khác nhận các ID còn lại.
- Ảnh PNG/ICO trong `Assets` chưa được nối vào loader hoặc Harmony patch thay logo.
- `keyring_helper.py` là tiện ích riêng; plugin C# hiện không gọi nó.

## 10. Build

Project nhắm `.NET Framework 3.5` để tương thích Unity 5.6 Mono:

```sh
dotnet build DragonBoyMod.csproj --configuration Release
```

Nếu game nằm ở đường dẫn khác, truyền `GameRoot`:

```sh
dotnet build DragonBoyMod.csproj --configuration Release -p:GameRoot="C:\Games\DragonBoy250_pc"
```

Assembly đầu ra là `bin/Release/net35/DragonBoyMod.dll`; đặt DLL vào `BepInEx/plugins` của game.
