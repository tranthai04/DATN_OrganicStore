# Organic – chuỗi cửa hàng thực phẩm sạch

Đồ án ASP.NET Core MVC (.NET 8) + Entity Framework Core + MySQL, chạy trên VS Code.

## Yêu cầu

- .NET 8 SDK
- MySQL 8.0
- VS Code với phần mở rộng **C#** (C# Dev Kit)

## Các bước chạy

1. **Tạo cơ sở dữ liệu:** nhấp đúp `database\nap-du-lieu.bat` rồi nhập mật khẩu root của MySQL.
   File này chạy `01_schema.sql` (tạo 15 bảng) và `02_seed.sql` (dữ liệu mẫu); chạy lại nhiều lần không tạo trùng.
   Nếu muốn xóa hết dữ liệu và làm lại từ đầu, chạy `00_reset.sql` trước.
2. **Điền mật khẩu MySQL** vào dòng `Password=;` trong `appsettings.Development.json` và `appsettings.json`.
3. **Chạy web:** mở thư mục dự án trong VS Code và nhấn **Ctrl+F5** (chạy không gỡ lỗi)
   (hoặc gõ `dotnet run` trong terminal — chỉ chọn một trong hai cách, chạy cả hai thì bản sau báo lỗi
   `address already in use` vì cổng 5199 đã được bản trước dùng). Trang web ở địa chỉ <http://localhost:5199>.
   Dừng web bằng **Shift+F5** (với `dotnet run` thì bấm Ctrl+C trong terminal).
   Phím **F5** chạy kèm trình gỡ lỗi: nếu trình duyệt đứng ở trang trắng "Đang tải..." thì web đang bị
   tạm dừng tại một điểm dừng (chấm đỏ ở lề trái của code) — bấm vào chấm đỏ để bỏ rồi chạy lại.

## Tài khoản mẫu

Mọi tài khoản mẫu đều dùng mật khẩu `123456`.

| Vai trò | Email |
|---|---|
| Admin | `admin@organic.vn` |
| Cửa hàng trưởng | `truong.caugiay@organic.vn` |
| Nhân viên bán hàng | `banhang.caugiay@organic.vn` |
| Nhân viên kho | `kho.caugiay@organic.vn` |
| Nhà cung cấp | `dalatxanh@organic.vn` |
| Khách hàng | `hang.nguyen@gmail.com` |

Khách vãng lai có thể xem sản phẩm và mua hàng mà không cần đăng nhập.

## Các khu chức năng

- **Công khai:** trang chủ, danh sách / chi tiết sản phẩm, giỏ hàng, thanh toán, blog, hệ thống cửa hàng.
- **Khách hàng** (`/TaiKhoan`): hồ sơ, đơn hàng của tôi, lịch sử thanh toán.
- **Nhân viên** (`/NhanVien`): tổng quan cửa hàng, đơn hàng, bán tại quầy, tồn kho, phiếu nhập kho, đánh giá.
- **Nhà cung cấp** (`/NhaCungCap`): phiếu nhập được giao, xác nhận xuất hàng, hồ sơ.
- **Admin** (`/Admin`): người dùng, nhà cung cấp, cửa hàng, danh mục, sản phẩm, đơn hàng, thanh toán, phiếu nhập, đánh giá.

## Quy trình nhập hàng

1. **Cửa hàng trưởng** hoặc **nhân viên kho** tạo phiếu nhập (Khu vực nhân viên → *Phiếu nhập* → *Tạo phiếu nhập*); phiếu ở trạng thái *chờ duyệt*. Nhân viên chỉ nhập số lượng, đơn giá nhập được điền tự động theo lần nhập gần nhất của sản phẩm (sản phẩm chưa từng nhập thì lấy theo giá bán).
2. **Nhà cung cấp** đăng nhập vào Khu nhà cung cấp, xác nhận xuất hàng (có thể chỉnh số lượng xuất) hoặc từ chối.
3. **Nhân viên kho** mở phiếu, nhập số thực nhận rồi bấm *Đã nhận hàng — nhập kho*; tồn kho của cửa hàng được cộng thêm.
4. Phiếu chưa được nhà cung cấp xác nhận thì cửa hàng có thể hủy.

Nhân viên bán hàng và admin không tham gia quy trình này (admin chỉ xem trong Khu quản trị).

## Cấu trúc thư mục

| Thư mục / file | Nội dung |
|---|---|
| `Controllers/` | Controller của từng khu |
| `Models/` | Entity theo ERD và các form |
| `Data/` | `AppDbContext` (mapping sang MySQL) |
| `Services/` | Đăng nhập, giỏ hàng, đặt hàng, nhập kho |
| `Views/` | Giao diện Razor |
| `wwwroot/` | Ảnh, CSS, JS |
| `database/` | Script SQL và file nạp dữ liệu |
