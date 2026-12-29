# Organic – chuỗi cửa hàng thực phẩm sạch

Đồ án ASP.NET Core MVC (.NET 8) + Entity Framework Core + MySQL, chạy trên VS Code.

> **Quy ước đặt tên:** bảng, cột trong CSDL và thuộc tính (property) trong mã C# đều viết **snake_case** (`ho_ten`, `ma_nguoi_dung`, `ten_san_pham`…); tên lớp, method và hằng số viết PascalCase.

## Yêu cầu

- .NET 8 SDK
- MySQL 8.0
- VS Code với phần mở rộng **C#** (C# Dev Kit)

## Các bước chạy

1. **Tạo cơ sở dữ liệu:** nhấp đúp `database\nap-du-lieu.bat` rồi nhập mật khẩu root của MySQL.
   File này chạy `01_schema.sql` (tạo 18 bảng) và `02_seed.sql` (dữ liệu mẫu); chạy lại nhiều lần không tạo trùng.
   Nếu muốn xóa hết dữ liệu và làm lại từ đầu, chạy `00_reset.sql` trước.
   > **Đã có CSDL tạo từ phiên bản trước?** Chạy lại `database/01_schema.sql` để tạo bảng mới `ton_kho_nha_cung_cap`, rồi chạy một lần:
   > `ALTER TABLE nha_cung_cap ADD COLUMN loai_nha_cung_cap ENUM('nong_san_trong_trot','thuc_pham_che_bien','thuc_pham_tuoi_song') NOT NULL DEFAULT 'nong_san_trong_trot' AFTER xuat_xu;`
   > và `DROP TABLE IF EXISTS nha_cung_cap_danh_muc;` nếu bảng tạm này đã được tạo.
   >
   > **Nâng cấp blog nhiều ảnh:** chạy thêm một lần `database/03_nang_cap_blog_nhieu_anh.sql`
   > (hoặc `ALTER TABLE bai_viet MODIFY COLUMN hinh_anh TEXT NULL;`) để cột `hinh_anh` lưu được nhiều đường dẫn ảnh.
   >
   > **Tách đúng 7 danh mục (Rau, Củ, Quả, Sữa, Trứng, Thịt, Hải sản):** với CSDL cũ 8 danh mục, chạy thêm một lần `database/04_tach_7_danh_muc.sql`.
   >
   > **Bổ sung đủ 8 sản phẩm cho mỗi danh mục (tổng 56 sản phẩm):** với CSDL đã tách 7 danh mục, chạy thêm một lần `database/05_bo_sung_san_pham.sql` (dùng `INSERT IGNORE` nên chạy lại vẫn an toàn).
   >
   > **Phân loại 3 loại hình nhà cung cấp (nông sản trồng trọt; thực phẩm chế biến; thực phẩm tươi sống):** với CSDL đã có, chạy thêm một lần `database/06_phan_loai_nha_cung_cap.sql`.
2. **Điền mật khẩu MySQL** vào dòng `Password=;` trong `appsettings.Development.json` và `appsettings.json`.
   **Cấu hình Gmail gửi mã xác minh** trong `appsettings.Development.json`:
   - `Email:Gmail`: địa chỉ Gmail dùng để gửi thư.
   - `Email:MatKhauUngDung`: **mật khẩu ứng dụng** (App Password) của Gmail đó (bật xác minh 2 bước trong Tài khoản Google → Bảo mật → Mật khẩu ứng dụng). Không dùng mật khẩu đăng nhập Gmail.
   - `Email:NhanThuThuNghiem`: để trống khi dùng thật; khi cần thử với các tài khoản mẫu (`admin@organic.vn`…), điền Gmail của bạn để nhận toàn bộ mã xác minh tại đó.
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

Khách vãng lai có thể xem sản phẩm, bài viết và đăng ký tài khoản; **cần đăng nhập để mua hàng** (giỏ hàng, yêu thích, thanh toán).

### Xác minh Gmail khi đăng ký / đăng nhập

- **Đăng ký:** sau khi điền form, hệ thống gửi mã 6 chữ số về Gmail; tài khoản chỉ được tạo sau khi nhập đúng mã. Mã có hiệu lực 10 phút, gửi lại sau 60 giây, nhập sai tối đa 5 lần.
- **Đăng nhập:** nhập đúng email + mật khẩu, hệ thống gửi mã 6 chữ số về Gmail; nhập đúng mã mới vào được (xác thực 2 lớp). Mã lưu trong bộ nhớ máy chủ, không thêm bảng/cột CSDL.
- Nếu chưa điền cấu hình `Email` hoặc Gmail từ chối đăng nhập ứng dụng, trang sẽ báo không gửi được mã.

### Đăng ký tài khoản

- **Khách hàng:** dùng được ngay sau khi xác minh Gmail.
- **Nhà cung cấp / Cửa hàng trưởng:** sau khi đăng ký, tài khoản ở trạng thái *Chờ duyệt*.
  Nhà cung cấp chọn **loại hình**: Nông sản (trồng trọt) gồm Rau, Củ, Quả; Thực phẩm chế biến gồm Sữa, Trứng; Thực phẩm tươi sống gồm Thịt, Hải sản.
  Quản trị viên vào **Quản trị → Người dùng** để **Duyệt** hoặc **Từ chối** (từ chối sẽ xóa đăng ký).

### Kho hàng nhà cung cấp

Nhà cung cấp vào **Khu nhà cung cấp → Kho hàng** để xem các mặt hàng thuộc nhóm hàng của loại hình mình và cập nhật **số lượng hiện có**. Số lượng `0` nghĩa là tạm hết hàng (dòng sẽ được xóa khỏi bảng tồn).

## Các khu chức năng

- **Công khai:** trang chủ, danh sách / chi tiết sản phẩm, blog, hệ thống cửa hàng, đăng ký / đăng nhập (giỏ hàng và thanh toán yêu cầu đăng nhập).
- **Khách hàng** (`/TaiKhoan`): hồ sơ, đơn hàng của tôi (xem chi tiết, **hủy đơn khi còn chờ xử lý**), đánh giá sản phẩm (**chỉ sau khi đơn đã giao**), lịch sử thanh toán.
- **Nhân viên** (`/NhanVien`): tổng quan cửa hàng, đơn hàng, bán tại quầy, tồn kho, phiếu nhập kho, đánh giá.
- **Nhà cung cấp** (`/NhaCungCap`): tổng quan, **kho hàng** (mặt hàng và số lượng hiện có), phiếu nhập được giao, xác nhận xuất hàng, hồ sơ.
- **Admin** (`/Admin`): người dùng, nhà cung cấp, cửa hàng, danh mục, sản phẩm, đơn hàng, thanh toán, phiếu nhập, đánh giá.

## Quy trình nhập hàng

1. **Cửa hàng trưởng** hoặc **nhân viên kho** tạo phiếu nhập (Khu vực nhân viên → *Phiếu nhập* → *Tạo phiếu nhập*); phiếu ở trạng thái *chờ duyệt*. Khi chọn nhà cung cấp, danh sách sản phẩm được lọc theo **nhóm hàng của loại hình NCC**. Nhân viên chỉ nhập số lượng, đơn giá nhập được điền tự động theo lần nhập gần nhất của sản phẩm (sản phẩm chưa từng nhập thì lấy theo giá bán).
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
