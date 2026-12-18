# Ring-Out Tactics

Game chiến thuật theo lượt viết bằng C# và Raylib-cs. Chơi với bot hoặc đấu hai người trên cùng máy. Loại hết quân đối phương bằng cách gây sát thương hoặc đẩy xuống vực. Trận đấu hòa sau 20 lượt liên tiếp không có quân mất HP và địa hình không thay đổi.

![Rift Geomancer và các ô có thể di chuyển trên Crossroads Arena](docs/gameplay.png)

## Chạy game

**Windows x64** — Giải nén toàn bộ `Ring-Out-Tactics-v1.0.0-win-x64.zip` rồi mở `Game.exe`. Giữ thư mục `assets` và các DLL cạnh file EXE. Bản này đã kèm .NET, Raylib-cs 8.1.0 và raylib 6.0. Game dùng Segoe UI có sẵn trên Windows.

**Từ mã nguồn** — Cài .NET 10 SDK. Từ thư mục gốc, chạy `dotnet run --project src/Game` hoặc mở `run.bat` trên Windows. NuGet tự tải [Raylib-cs](https://github.com/raylib-cs/raylib-cs), thư viện giúp C# gọi [raylib](https://www.raylib.com/) để vẽ đồ họa và nhận thao tác chuột, bàn phím. Chạy `dotnet test` để kiểm thử.

## Cách chơi

Mỗi đội có 3 AP mỗi lượt. Dưới chân quân, thanh xanh lá chỉ HP, thanh vàng chỉ AP cá nhân còn lại.

- **Gale Mage** đội mũ chóp, đẩy lùi đối thủ tối đa 2 ô.
- **Stone Warden** mang khiên lớn, có thể kéo quân và tự neo để chống đẩy.
- **Rift Geomancer** đội vương miện, có thể làm nứt gạch hoặc biến ô đã nứt thành vực.

| Thao tác | Điều khiển |
| --- | --- |
| Chọn quân, di chuyển hoặc xác nhận mục tiêu | Chuột trái |
| Bật/tắt kỹ năng, rê chuột để xem trước | `1` hoặc chuột phải |
| Hoàn tác trong lượt | `Z` |
| Kết thúc lượt | `Space` hoặc `Enter` |
| Đổi chế độ bot / hai người | `P` |
| Đổi bot Greedy / Random | `B` |
| Đổi bản đồ, bắt đầu trận mới | `M` hoặc `F1`–`F3` |
| Chơi lại | `R` |

Mã nguồn nằm trong [src/Game](src/Game), chia thành Domain (luật chơi), Infrastructure (đọc dữ liệu) và Presentation (hiển thị, điều khiển). Xem [kiến trúc](docs/architecture.md) và [cấu hình quân](assets/config/units.json).

Để đóng gói cho Windows x64, chạy `dotnet publish src/Game -c Release -r win-x64 --self-contained true -o publish/win-x64` và sao chép toàn bộ thư mục đầu ra.
