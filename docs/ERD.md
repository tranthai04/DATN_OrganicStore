# ERD — Organic (18 bảng)

Sơ đồ quan hệ thực thể của CSDL `organic_chain`. Phiên bản này **18 bảng**: 15 bảng theo ERD gốc + bảng `san_pham_nguoi_dung` (giỏ hàng & yêu thích theo tài khoản) + bảng `ton_kho_nha_cung_cap` (số lượng hàng hiện có của nhà cung cấp) + bảng `bai_viet` (bài viết blog). Tên bảng và tên cột đều viết snake_case, trùng với tên thuộc tính (property) trong mã C#.

> Xem sơ đồ: mở file này trong VS Code và bật Preview (chuột phải → *Open Preview*), hoặc dán khối `mermaid` vào <https://mermaid.live>. Trên GitHub, sơ đồ tự hiển thị.

```mermaid
erDiagram
  nguoi_dung {
    int      ma_nguoi_dung PK "Mã người dùng"
    varchar  ho_ten
    varchar  email UK
    varchar  mat_khau
    varchar  so_dien_thoai
    varchar  dia_chi
    date     ngay_sinh
    varchar  anh_dai_dien
    string   vai_tro "khach_hang | cua_hang_truong | nhan_vien_ban_hang | nhan_vien_kho | nha_cung_cap | admin"
    string   trang_thai "hoat_dong | bi_khoa | cho_duyet"
    datetime ngay_tao
    datetime ngay_cap_nhat
  }

  cua_hang {
    int      ma_cua_hang PK
    varchar  ten_cua_hang
    varchar  dia_chi
    varchar  so_dien_thoai
    string   trang_thai "hoat_dong | tam_ngung"
  }

  nhan_vien {
    int      ma_nhan_vien PK "Đồng thời là FK tới nguoi_dung"
    int      ma_cua_hang FK
    varchar  chuc_vu
    varchar  cccd UK
    date     ngay_vao_lam
    string   trang_thai "dang_lam | nghi_viec"
  }

  nha_cung_cap {
    int      ma_nha_cung_cap PK "Đồng thời là FK tới nguoi_dung"
    varchar  ten_nha_cung_cap
    varchar  xuat_xu
    string   loai_nha_cung_cap "nong_san_trong_trot | thuc_pham_che_bien | thuc_pham_tuoi_song"
    string   trang_thai "dang_hop_tac | tam_ngung"
  }

  danh_muc_san_pham {
    int      ma_danh_muc PK
    varchar  ten_danh_muc
    text     mo_ta
  }

  san_pham {
    int      ma_san_pham PK
    int      ma_danh_muc FK
    varchar  ten_san_pham
    text     mo_ta
    text     cach_bao_quan
    varchar  don_vi_tinh
    decimal  gia_ban
    int      so_luong "Tổng hiển thị (tồn thực tế theo từng cửa hàng ở ton_kho)"
    date     ngay_nhap
    date     han_su_dung
    decimal  nang_luong_kcal
    decimal  protein_g
    decimal  chat_beo_g
    decimal  carbohydrate_g
    decimal  chat_xo_g
    tinyint  la_huu_co
    string   trang_thai "dang_ban | ngung_ban"
    datetime ngay_tao
    datetime ngay_cap_nhat
  }

  hinh_anh_san_pham {
    int      ma_hinh_anh PK
    int      ma_san_pham FK
    varchar  duong_dan_hinh_anh
  }

  don_hang {
    int      ma_don_hang PK
    int      ma_nguoi_dung FK "NULL nếu khách vãng lai mua tại quầy"
    int      ma_cua_hang FK
    datetime ngay_dat
    decimal  tong_tien
    string   trang_thai "cho_xu_ly | da_xac_nhan | dang_giao | da_giao | da_huy"
    varchar  ghi_chu
  }

  chi_tiet_don_hang {
    int      ma_don_hang PK "FK tới don_hang"
    int      ma_san_pham PK "FK tới san_pham"
    int      so_luong
    decimal  don_gia "Giá tại thời điểm mua"
  }

  dia_chi_nguoi_nhan {
    int      ma_don_hang PK "FK tới don_hang (1-1)"
    varchar  ten_nguoi_nhan
    varchar  so_dien_thoai
    varchar  dia_chi
  }

  thanh_toan {
    int      ma_don_hang PK "FK tới don_hang (1-1)"
    int      ma_nguoi_xac_nhan FK "NULL nếu chưa xác nhận"
    varchar  phuong_thuc
    varchar  ma_giao_dich
    string   trang_thai "cho_xac_nhan | thanh_cong | that_bai | da_hoan_tien"
    datetime ngay_thanh_toan
    datetime ngay_xac_nhan
    varchar  ghi_chu
  }

  danh_gia_san_pham {
    int      ma_danh_gia PK
    int      ma_nguoi_dung FK
    int      ma_san_pham FK
    tinyint  so_sao
    text     noi_dung
    datetime ngay_danh_gia
    text     phan_hoi
    int      ma_nguoi_phan_hoi FK "NULL nếu chưa phản hồi"
    datetime ngay_phan_hoi
    string   trang_thai "hien_thi | an"
  }

  phieu_nhap_kho {
    int      ma_phieu_nhap PK
    int      ma_cua_hang FK
    int      ma_nha_cung_cap FK
    int      ma_nhan_vien_tao FK
    int      ma_nhan_vien_kho FK "NULL khi chưa nhận hàng"
    datetime ngay_tao
    date     ngay_nhan_du_kien
    datetime ngay_xac_nhan_xuat
    datetime ngay_xac_nhan_nhap
    decimal  tong_tien
    string   trang_thai "cho_duyet | da_xac_nhan | hoan_thanh | bi_tu_choi | da_huy"
    varchar  ghi_chu
  }

  chi_tiet_phieu_nhap {
    int      ma_phieu_nhap PK "FK tới phieu_nhap_kho"
    int      ma_san_pham PK "FK tới san_pham"
    int      so_luong_yeu_cau
    int      so_luong_xuat
    int      so_luong_thuc_nhan
    decimal  don_gia_nhap
  }

  ton_kho {
    int      ma_cua_hang PK "FK tới cua_hang"
    int      ma_san_pham PK "FK tới san_pham"
    int      so_luong_ton
    datetime ngay_cap_nhat
  }

  san_pham_nguoi_dung {
    int      ma_nguoi_dung PK "FK tới nguoi_dung"
    int      ma_san_pham PK "FK tới san_pham"
    string   loai_tuong_tac PK "yeu_thich | gio_hang"
    int      so_luong "NULL với yeu_thich; > 0 với gio_hang"
    datetime ngay_tao
  }

  ton_kho_nha_cung_cap {
    int      ma_nha_cung_cap PK "FK tới nha_cung_cap"
    int      ma_san_pham PK "FK tới san_pham"
    int      so_luong "Số lượng hiện có"
    datetime ngay_cap_nhat
  }

  bai_viet {
    int      ma_bai_viet PK
    int      ma_nguoi_dung FK "Nhân viên đăng bài"
    varchar  tieu_de
    varchar  chuyen_muc
    text     hinh_anh "Nhiều ảnh: mỗi dòng một đường dẫn"
    varchar  mo_ta
    text     noi_dung
    string   trang_thai "hien_thi | an"
    datetime ngay_tao
    datetime ngay_cap_nhat
  }

  nguoi_dung ||--o| nhan_vien : "hồ sơ nhân viên"
  cua_hang ||--o{ nhan_vien : "làm việc tại"
  nguoi_dung ||--o| nha_cung_cap : "hồ sơ nhà cung cấp"
  danh_muc_san_pham ||--o{ san_pham : "phân loại"
  san_pham ||--o{ hinh_anh_san_pham : "có ảnh"
  nguoi_dung ||--o{ don_hang : "đặt"
  cua_hang ||--o{ don_hang : "bán tại"
  don_hang ||--|{ chi_tiet_don_hang : "gồm"
  san_pham ||--o{ chi_tiet_don_hang : "được mua"
  don_hang ||--o| dia_chi_nguoi_nhan : "giao tới"
  don_hang ||--o| thanh_toan : "thanh toán"
  nguoi_dung ||--o{ thanh_toan : "xác nhận"
  nguoi_dung ||--o{ danh_gia_san_pham : "viết đánh giá"
  san_pham ||--o{ danh_gia_san_pham : "được đánh giá"
  nguoi_dung ||--o{ danh_gia_san_pham : "phản hồi đánh giá"
  cua_hang ||--o{ phieu_nhap_kho : "nhập hàng"
  nha_cung_cap ||--o{ phieu_nhap_kho : "cung cấp"
  nhan_vien ||--o{ phieu_nhap_kho : "tạo phiếu"
  nhan_vien ||--o{ phieu_nhap_kho : "nhận hàng (thủ kho)"
  phieu_nhap_kho ||--|{ chi_tiet_phieu_nhap : "gồm"
  san_pham ||--o{ chi_tiet_phieu_nhap : "được nhập"
  cua_hang ||--o{ ton_kho : "tồn tại"
  san_pham ||--o{ ton_kho : "tồn kho"
  nguoi_dung ||--o{ san_pham_nguoi_dung : "tương tác"
  san_pham ||--o{ san_pham_nguoi_dung : "được tương tác"
  nha_cung_cap ||--o{ ton_kho_nha_cung_cap : "tồn kho"
  san_pham ||--o{ ton_kho_nha_cung_cap : "được NCC cung cấp"
  nguoi_dung ||--o{ bai_viet : "đăng bài viết"
```

## Thay đổi so với ERD 15 bảng

Bảng mới **`san_pham_nguoi_dung`** lưu cả giỏ hàng và yêu thích theo tài khoản:

| Cột | Ý nghĩa |
|---|---|
| `ma_nguoi_dung`, `ma_san_pham` | Khóa ngoại tới `nguoi_dung`, `san_pham` (xóa cascade) |
| `loai_tuong_tac` | `yeu_thich` (yêu thích) hoặc `gio_hang` (giỏ hàng) |
| `so_luong` | `NULL` với `yeu_thich`; số lượng mua với `gio_hang` |
| `ngay_tao` | Thời điểm thêm (giỏ hàng hiển thị theo thứ tự thêm) |

Khóa chính `(ma_nguoi_dung, ma_san_pham, loai_tuong_tac)` đảm bảo mỗi người dùng chỉ có tối đa 1 dòng yêu thích và 1 dòng giỏ hàng cho mỗi sản phẩm.

### Loại hình nhà cung cấp

Cột **`nha_cung_cap.loai_nha_cung_cap`** cho biết NCC thuộc loại hình nào; mỗi NCC chỉ thuộc **một** loại, và mỗi loại gắn với một nhóm danh mục sản phẩm:

| Giá trị | Loại hình | Nhóm hàng được phép cung cấp |
|---|---|---|
| `nong_san_trong_trot` | Nông sản (trồng trọt) | Rau, Củ, Quả (danh mục 1–3) |
| `thuc_pham_che_bien` | Thực phẩm chế biến | Sữa, Trứng (danh mục 4–5) |
| `thuc_pham_tuoi_song` | Thực phẩm tươi sống | Thịt, Hải sản (danh mục 6–7) |

Bảng `danh_muc_san_pham` gồm đúng 7 danh mục: Rau (1), Củ (2), Quả (3), Sữa (4), Trứng (5), Thịt (6), Hải sản (7).

Khi lập phiếu nhập kho, danh sách sản phẩm được lọc theo nhóm hàng của loại hình NCC; server cũng chặn nếu gửi sản phẩm ngoài nhóm.

### Tồn kho nhà cung cấp

Bảng **`ton_kho_nha_cung_cap`** lưu số lượng mặt hàng hiện có của từng NCC:

| Cột | Ý nghĩa |
|---|---|
| `ma_nha_cung_cap`, `ma_san_pham` | Khóa chính, khóa ngoại tới `nha_cung_cap`, `san_pham` (xóa cascade) |
| `so_luong` | Số lượng hiện có (0 = tạm hết) |
| `ngay_cap_nhat` | Lần cập nhật gần nhất |

Nhà cung cấp vào **Khu nhà cung cấp → Kho hàng** để xem các mặt hàng thuộc nhóm hàng của mình và cập nhật số lượng. Dòng có số lượng 0 được xóa khỏi bảng.

### Bài viết blog

Bảng **`bai_viet`** (không nằm trong ERD gốc, thêm để phục vụ chức năng Blog) lưu bài viết do nhân viên bán hàng đăng:

| Cột | Ý nghĩa |
|---|---|
| `ma_bai_viet` | Khóa chính |
| `ma_nguoi_dung` | Khóa ngoại tới `nguoi_dung` — người đăng bài (xóa cascade) |
| `tieu_de`, `chuyen_muc`, `hinh_anh`, `mo_ta`, `noi_dung` | Nội dung bài viết; `hinh_anh` lưu nhiều ảnh, mỗi dòng một đường dẫn (ảnh đầu tiên là ảnh đại diện) |
| `trang_thai` | `hien_thi` (hiển thị) hoặc `an` (ẩn) |
| `ngay_tao`, `ngay_cap_nhat` | Thời điểm đăng / cập nhật |

## Ghi chú trạng thái tài khoản

`nguoi_dung.trang_thai` có 3 giá trị:

- `hoat_dong` — đăng nhập và sử dụng bình thường.
- `bi_khoa` — quản trị viên khóa, không đăng nhập được.
- `cho_duyet` — nhà cung cấp / cửa hàng trưởng tự đăng ký, chờ quản trị viên duyệt (tại **Quản trị → Người dùng**).
