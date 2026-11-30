# Tài liệu Đặc tả Kiến trúc Phần mềm (Software Architecture Specification)

## 1. Tổng quan Kiến trúc

Hệ thống được xây dựng bằng **C# (.NET 10.0)** kết hợp thư viện đồ họa **Raylib-cs**, tổ chức theo mô hình **Kiến trúc Phân tầng 3 lớp (3-Layer Architecture)** kết hợp nguyên lý **Đảo ngược Phụ thuộc (Dependency Inversion)**.

### 1.1. Ba tầng kiến trúc và chiều phụ thuộc

```mermaid
flowchart LR
    P["Presentation (Raylib UI & Input)"] --> D["Domain (Core Logic)"]
    P --> I["Infrastructure (JSON & File I/O)"]
    I --> D
```

| Tầng | Trách nhiệm | Ràng buộc phụ thuộc |
|---|---|---|
| **`Domain`** | Chứa toàn bộ mô hình thực thể, bản đồ, luật chơi, lệnh, sự kiện, chiến lược Bot và các giao diện cổng (`Ports`). | Thuần C#. Không phụ thuộc `Raylib_cs`, không phụ thuộc `System.IO` hay bất kỳ lớp nào ở `Infrastructure` và `Presentation`. |
| **`Infrastructure`** | Thực thi các giao diện ở `Domain/Ports` để nạp/lưu dữ liệu bản đồ, cấu hình JSON, quản lý đường dẫn tài nguyên và khởi tạo thực thể. | Chỉ phụ thuộc vào `Domain`. |
| **`Presentation`** | Nhận tương tác từ người dùng (chuột, bàn phím), điều phối phiên chơi và kết xuất hình ảnh, giao diện, hiệu ứng lên cửa sổ Raylib. | Phụ thuộc vào `Domain`; chỉ gọi `Infrastructure` tại điểm khởi tạo (`Program.cs` - Composition Root). |

---

## 2. Cấu trúc Thư mục Hệ thống

```text
GameProject/
├── assets/
│   ├── config/
│   │   ├── game_config.json             # Tham số luật chung (TeamAP, StaminaCap, CollisionDamage...)
│   │   └── units.json                   # Thông số các loại thực thể (HP, MoveRange, thông số kỹ năng)
│   ├── maps/
│   │   └── *.json                       # Dữ liệu bản đồ (hỗ trợ kích thước Rows x Cols bất kỳ)
│   └── vfx/                             # Tài nguyên hình ảnh sprite sheet (.png) và âm thanh
└── src/
    └── Game/
        ├── Game.csproj                  # Project cấu hình .NET 10.0 và gói Raylib-cs
        ├── Program.cs                   # Composition Root: khởi tạo, tiêm phụ thuộc và chạy vòng lặp chính
        │
        ├── Domain/                      # Tầng Nghiệp vụ lõi
        │   ├── Common/
        │   │   ├── GridPosition.cs      # Tọa độ lưới (Row, Col) và phép toán vector, khoảng cách Manhattan
        │   │   ├── Direction.cs         # Hướng chuẩn (Up, Down, Left, Right) và vector dịch chuyển (dRow, dCol)
        │   │   └── TeamType.cs          # Phân loại phe (Player, Enemy)
        │   │
        │   ├── Board/
        │   │   ├── GridMap.cs           # Quản lý ma trận Tile[Rows, Cols] và kiểm tra biên
        │   │   └── Tiles/
        │   │       ├── Tile.cs          # Lớp trừu tượng định nghĩa hành vi chung của ô địa hình
        │   │       ├── NormalTile.cs    # Ô sàn phẳng tiêu chuẩn
        │   │       ├── ChasmTile.cs     # Ô vực hư không (loại thực thể tức thì khi bị đẩy vào)
        │   │       ├── PillarTile.cs    # Ô trụ đá (chặn di chuyển và chặn lực đẩy, gây sát thương va chạm + Choáng)
        │   │       └── CrackedTile.cs   # Ô đá nứt (chuyển thành ChasmTile sau khi chịu lực đẩy/trượt qua)
        │   │
        │   ├── Entities/
        │   │   ├── Entity.cs            # Thực thể trên bàn cờ với trạng thái đóng gói
        │   │   ├── EntityConfig.cs      # Tập thông số cấu hình bất biến của loại thực thể
        │   │   └── Abilities/
        │   │       ├── IAbility.cs      # Giao diện chung cho các kỹ năng hành động
        │   │       ├── GustPushAbility.cs
        │   │       ├── GrappleAnchorAbility.cs
        │   │       └── TerraformAbility.cs
        │   │
        │   ├── Mechanics/
        │   │   ├── GameState.cs         # Trạng thái tổng thể của trận đấu (GridMap, Entities, TurnManager)
        │   │   ├── GameStateSnapshot.cs # Ảnh chụp trạng thái phục vụ khôi phục nguyên trạng
        │   │   ├── TurnManager.cs       # Quản lý ngân sách Shared AP mỗi lượt và giới hạn AP từng thực thể
        │   │   ├── PushResolver.cs      # Xử lý dịch chuyển theo vector, va chạm và truyền lực 1 bậc
        │   │   ├── PushResolutionResult.cs # Dữ liệu kết quả mô phỏng/thực thi lực đẩy
        │   │   └── WinConditionChecker.cs  # Đánh giá điều kiện thắng/thua của trận đấu
        │   │
        │   ├── Commands/
        │   │   ├── IGameCommand.cs      # Giao diện lệnh có CanExecute, Execute, Undo
        │   │   ├── MoveCommand.cs       # Lệnh di chuyển thực thể
        │   │   ├── UseAbilityCommand.cs # Lệnh thi triển kỹ năng
        │   │   ├── EndTurnCommand.cs    # Lệnh kết thúc lượt hiện tại
        │   │   └── CommandManager.cs    # Thực thi lệnh và duy trì ngăn xếp hoàn tác trong lượt
        │   │
        │   ├── Events/
        │   │   ├── IGameEvent.cs        # Giao diện đánh dấu sự kiện nghiệp vụ
        │   │   ├── IGameEventListener.cs # Giao diện lắng nghe sự kiện
        │   │   └── GameEventBus.cs      # Trung tâm phát tán sự kiện từ Domain sang bên ngoài
        │   │
        │   ├── Bot/
        │   │   ├── IBotStrategy.cs      # Giao diện chiến lược chọn hành động của Bot
        │   │   ├── RandomBotStrategy.cs # Chiến lược chọn ngẫu nhiên một lệnh hợp lệ
        │   │   └── GreedyBotStrategy.cs # Chiến lược giả lập Execute/Undo để chọn lệnh đạt điểm cao nhất
        │   │
        │   └── Ports/
        │       ├── IMapRepository.cs    # Cổng trừu tượng nạp dữ liệu bản đồ
        │       └── IConfigProvider.cs   # Cổng trừu tượng nạp cấu hình luật chơi và thực thể
        │
        ├── Infrastructure/              # Tầng Dữ liệu & Hệ thống tệp
        │   ├── JsonMapRepository.cs     # Cài đặt IMapRepository đọc bản đồ từ JSON
        │   ├── JsonConfigProvider.cs    # Cài đặt IConfigProvider đọc cấu hình từ JSON
        │   ├── EntityFactory.cs         # Khởi tạo đối tượng Entity và gắn IAbility từ EntityConfig
        │   └── AssetPathResolver.cs     # Phân giải đường dẫn tương đối dựa trên AppContext.BaseDirectory
        │
        └── Presentation/                # Tầng Hiển thị & Điều phối
            ├── GameSessionController.cs # Điều phối phiên chơi, nhận sự kiện điều khiển và gọi Command
            ├── InputHandler.cs          # Chuyển đổi tọa độ chuột/bàn phím thành thao tác lưới (Row, Col)
            ├── UiFont.cs                # Nạp font TrueType (.ttf) có mipmap/Trilinear và fallback về font mặc định
            ├── BoardRenderer.cs         # Kết xuất lưới bản đồ, thực thể và đường dự báo lực đẩy
            ├── HudRenderer.cs           # Kết xuất thông tin lượt, AP, HP và trạng thái kết thúc
            └── Vfx/
                └── SpriteSheetAnimator.cs # Nạp và trình diễn dải ảnh sprite sheet theo sự kiện từ GameEventBus
```

---

## 3. Mẫu thiết kế (Design Patterns) trong Hệ thống

| Mẫu thiết kế | Thành phần tham gia | Vai trò kỹ thuật |
|---|---|---|
| **Command** | `IGameCommand`, `MoveCommand`, `UseAbilityCommand`, `EndTurnCommand`, `CommandManager` | Đóng gói mọi thao tác thay đổi trạng thái trận đấu thành đối tượng độc lập, hỗ trợ hoàn tác (`Undo`) trong lượt và cho phép Bot giả lập nước đi. |
| **Strategy** | `IBotStrategy` (`RandomBotStrategy`, `GreedyBotStrategy`), `IAbility` | Hoán đổi thuật toán ra quyết định của Bot và hành vi kỹ năng của từng thực thể tại thời điểm chạy thông qua đa hình. |
| **Observer** | `GameEventBus`, `IGameEvent`, `IGameEventListener` | Tách biệt hoàn toàn việc xử lý nghiệp vụ ở `Domain` khỏi việc kích hoạt hiệu ứng đồ họa, âm thanh và cập nhật giao diện ở `Presentation`. |
| **Memento** | `GameStateSnapshot`, `GameState` | Lưu và khôi phục toàn bộ trạng thái lưới cùng các thực thể một cách chính xác cho các lệnh gây hiệu ứng dây chuyền (`UseAbilityCommand`). |
| **Factory** | `EntityFactory` | Tập trung hóa việc tạo các thực thể (`Entity`) kèm cấu hình chỉ số và tập kỹ năng tương ứng từ mã định danh dữ liệu. |

---

## 4. Đặc tả Chi tiết Các Thành phần Lõi

### 4.1. Bản đồ và Hệ thống Ô Địa hình (`GridMap` & `Tile`)

* **`GridMap`** quản lý lưới hai chiều `Tile[Rows, Cols]` với `Rows` và `Cols` độc lập, hỗ trợ cả bản đồ hình vuông, hình chữ nhật và bản đồ có hình dáng bất đối xứng thông qua việc bố trí các ô `ChasmTile` và `PillarTile`.
* Mọi loại địa hình kế thừa từ lớp trừu tượng `Tile` và triển khai hành vi thông qua ghi đè phương thức (đa hình):

```csharp
namespace Game.Domain.Board.Tiles;

public abstract class Tile
{
    public GridPosition Position { get; }
    public abstract string TileCode { get; }
    public abstract bool IsWalkable { get; }
    public abstract bool BlocksPush { get; }

    protected Tile(GridPosition position)
    {
        Position = position;
    }

    public virtual void OnUnitPushedInto(Entity unit, GameState state, ref int remainingPushDistance)
    {
    }

    public abstract Tile Clone();
}
```

| Lớp con | Mã ô | `IsWalkable` | `BlocksPush` | Hành vi đặc thù khi bị đẩy vào (`OnUnitPushedInto`) |
|---|---|---|---|---|
| `NormalTile` | `.` | `true` | `false` | Không thay đổi trạng thái. |
| `PillarTile` | `#` | `false` | `true` | Chặn chuyển động tại ô trước đó; gây sát thương va chạm và áp dụng trạng thái Choáng (`Stun`). |
| `ChasmTile` | `O` | `false` | `false` | Gọi `unit.TriggerRingOut()`, đặt `remainingPushDistance = 0`. |
| `CrackedTile` | `X` | `true` | `false` | Thay thế ô tại `Position` trên `GridMap` thành `ChasmTile`; nếu thực thể dừng lại trên ô vừa sập thì kích hoạt `TriggerRingOut()`. |

---

### 4.2. Thực thể (`Entity`) và Cấu hình (`EntityConfig`)

Toàn bộ thuộc tính trạng thái biến thiên của `Entity` được đóng gói bằng `private set;` và chỉ thay đổi qua các phương thức kiểm tra tính hợp lệ đầu vào.

```csharp
namespace Game.Domain.Entities;

public class EntityConfig
{
    public string TypeCode { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int MaxHP { get; init; }
    public int MoveRange { get; init; }
    public int MaxAPPerTurn { get; init; }
}

public class Entity
{
    public string Id { get; }
    public EntityConfig Config { get; }
    public TeamType Team { get; }

    public int CurrentHP { get; private set; }
    public GridPosition Position { get; private set; }
    public int APUsedThisTurn { get; private set; }
    public bool IsRingedOut { get; private set; }
    public bool IsStunned { get; private set; }
    public bool IsAnchored { get; private set; }

    public bool IsAlive => !IsRingedOut && CurrentHP > 0;
}
```

---

### 4.3. Quản lý Lượt và Ngân sách Điểm Hành Động (`TurnManager`)

* Mỗi lượt, phe đang hành động nhận một quỹ điểm hành động chung (`TeamAP`, mặc định `3 AP`), không cộng dồn sang lượt sau.
* Mỗi thực thể có giới hạn sử dụng tối đa `MaxAPPerTurn` (mặc định `2 AP` mỗi lượt).
* Thực thể đang ở trạng thái `IsStunned` bị giảm hạn mức hành động của lượt hiện tại đi `1`.
* Khi chuyển lượt (`EndTurnCommand`), trạng thái `APUsedThisTurn`, `IsStunned`, `IsAnchored` của phe tương ứng được đặt lại và ngăn xếp lệnh hoàn tác trong `CommandManager` được xóa trắng.

---

### 4.4. Thuật toán Giải quyết Lực đẩy và Va chạm (`PushResolver`)

Cơ chế xử lý lực đẩy hoạt động tất định theo từng bước rời rạc kèm quy tắc **Truyền lực 1 bậc (Single-Hop Momentum Transfer)**:

Đầu vào: `ResolvePush(state, targetUnit, direction, distance, canTransferMomentum = true)`

1. Khởi tạo `remainingSteps = distance` và biến giới hạn an toàn `maxSteps` để chặn vòng lặp vô hạn.
2. Lặp khi `remainingSteps > 0` và `targetUnit.IsAlive`:
   * Nếu `targetUnit.IsAnchored == true`: kết thúc chuỗi đẩy ngay lập tức.
   * Tính tọa độ kế tiếp: `nextPos = targetUnit.Position + direction`.
   * Nếu `!state.Map.IsInsideBounds(nextPos)`: gọi `targetUnit.TriggerRingOut()`, phát sự kiện Ring-Out và kết thúc.
   * Lấy `nextTile = state.Map.GetTile(nextPos)`.
   * Nếu `nextTile.BlocksPush == true`:
     * Gọi `targetUnit.TakeDamage(CollisionDamage)` và `targetUnit.ApplyStun()`.
     * Phát sự kiện va chạm vật cản và kết thúc chuỗi đẩy.
   * Kiểm tra thực thể còn sống tại `nextPos`: `otherUnit = state.GetAliveEntityAt(nextPos)`. Nếu `otherUnit != null`:
     * Cả `targetUnit` và `otherUnit` cùng nhận `CollisionDamage`.
     * Phát sự kiện va chạm giữa hai thực thể.
     * Nếu `canTransferMomentum == true` và `!otherUnit.IsAnchored`: gọi đệ quy một bậc `ResolvePush(state, otherUnit, direction, distance: 1, canTransferMomentum: false)`.
     * Kết thúc chuỗi đẩy của `targetUnit`.
   * Nếu ô kế tiếp trống và không chặn đẩy:
     * Giảm `remainingSteps` đi `1`, di chuyển `targetUnit.MoveTo(nextPos)`.
     * Phát sự kiện dịch chuyển từng bước.
     * Gọi phương thức đa hình `nextTile.OnUnitPushedInto(targetUnit, state, ref remainingSteps)`.

---

### 4.5. Hệ thống Bot (`IBotStrategy`)

* **`IBotStrategy`** khai báo phương thức `IGameCommand? ChooseNextAction(GameState state)`.
* **`RandomBotStrategy`**: Thu thập tập các lệnh hợp lệ của phe hiện tại và chọn ngẫu nhiên một lệnh.
* **`GreedyBotStrategy`**: Duyệt tập lệnh hợp lệ; với từng lệnh thực hiện chu trình `Execute(state)` $\rightarrow$ đánh giá điểm trạng thái bàn cờ (dựa trên chênh lệch số quân Ring-Out, lượng HP và vị trí) $\rightarrow$ `Undo(state)` để khôi phục nguyên trạng; trả về lệnh có điểm đánh giá cao nhất.

---

### 4.6. Tầng Lưu trữ & Cổng Giao tiếp (`Ports` & `Infrastructure`)

* **`Domain/Ports/IMapRepository`**: Định nghĩa hợp đồng tải đối tượng `GridMap` và danh sách vị trí khởi tạo thực thể theo mã bản đồ.
* **`Domain/Ports/IConfigProvider`**: Định nghĩa hợp đồng cung cấp cấu hình luật chơi (`GameConfig`) và từ điển `EntityConfig`.
* **`Infrastructure/JsonMapRepository`** và **`Infrastructure/JsonConfigProvider`**: Đọc tệp JSON thông qua đường dẫn tương đối từ `AssetPathResolver`, xử lý ngoại lệ tệp/định dạng bằng `try-catch` và ném ngoại lệ miền rõ ràng khi dữ liệu không hợp lệ.

---

### 4.7. Tầng Hiển thị & Điều phối (`Presentation`)

* **`GameSessionController`**: Giữ tham chiếu tới `GameState`, `CommandManager`, `IBotStrategy` và điều phối các thao tác nghiệp vụ chính (`StartMatch`, `SelectEntity`, `TryMove`, `TryUseAbility`, `Undo`, `EndTurn`, `Restart`).
* **`InputHandler`**: Ánh xạ tọa độ chuột trên cửa sổ Raylib sang tọa độ lưới `GridPosition` dựa trên kích thước ô và lề bản đồ.
* **`BoardRenderer`** và **`HudRenderer`**: Đọc dữ liệu chỉ đọc từ `GameState` và `PushResolutionResult` để vẽ lưới, thực thể, đường dự báo và thông số trận đấu mà không trực tiếp thay đổi trạng thái nghiệp vụ; sử dụng chung **`UiFont`** (`assets/fonts/ui.ttf`, lọc `TextureFilter.Trilinear` + mipmaps, bật khử răng cưa `ConfigFlags.Msaa4xHint`) để hiển thị chữ và hình khối sắc nét.
* **`SpriteSheetAnimator`**: Đăng ký lắng nghe `GameEventBus` để nạp và chạy các khung hình hiệu ứng đồ họa từ thư mục `assets/vfx/` với chế độ lọc `TextureFilter.Point`.
