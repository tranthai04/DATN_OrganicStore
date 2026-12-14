using System.ComponentModel.DataAnnotations;

namespace Organic.Models;

/// <summary>Dữ liệu một thẻ sản phẩm hiển thị trong các danh sách (đã tính điểm đánh giá + tồn kho cửa hàng đang chọn).</summary>
public class SanPhamCard
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = "";
    public string Hinh { get; set; } = "/images/sample-image.jpg";
    public decimal GiaBan { get; set; }
    public string DonViTinh { get; set; } = "";
    public bool? LaHuuCo { get; set; }
    public string TenDanhMuc { get; set; } = "";
    public double DiemDanhGia { get; set; }
    public int SoDanhGia { get; set; }
    public int TonKho { get; set; }
    public DateTime? HanSuDung { get; set; }
    /// <summary>Sản phẩm đang nằm trong danh sách yêu thích (session) của khách hiện tại.</summary>
    public bool DaYeuThich { get; set; }
}

// ---------- Đăng nhập / đăng ký ----------
public class FormDangNhap
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string MatKhau { get; set; } = "";
}

public class FormDangKy
{
    /// <summary>Vai trò đăng ký: khach_hang | nha_cung_cap | cua_hang_truong.</summary>
    public string VaiTroDangKy { get; set; } = VaiTroNguoiDung.KhachHang;

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string MatKhau { get; set; } = "";

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string? SoDienThoai { get; set; }

    // ---------- Nhà cung cấp ----------
    [StringLength(150, ErrorMessage = "Tên nhà cung cấp tối đa 150 ký tự.")]
    public string? TenNhaCungCap { get; set; }

    [StringLength(100, ErrorMessage = "Xuất xứ tối đa 100 ký tự.")]
    public string? XuatXu { get; set; }

    /// <summary>Loại hình NCC: nong_trai | co_so_che_bien | co_so_thuy_san (mỗi NCC chỉ 1 loại).</summary>
    public string? LoaiNhaCungCap { get; set; }

    // ---------- Cửa hàng trưởng ----------
    public int? MaCuaHang { get; set; }

    [StringLength(20, ErrorMessage = "CCCD tối đa 20 ký tự.")]
    public string? Cccd { get; set; }
}

// ---------- Thanh toán (đặt hàng) ----------
public class FormGiaoHang
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
    [StringLength(100)]
    public string TenNguoiNhan { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string SoDienThoai { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
    [StringLength(255)]
    public string DiaChi { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    public string PhuongThuc { get; set; } = PhuongThucThanhToan.Cod;

    public string? GhiChu { get; set; }

    /// <summary>Mã giảm giá đã áp dụng (rỗng nếu không dùng).</summary>
    [StringLength(30)]
    public string? MaGiamGia { get; set; }

    /// <summary>Lưu số điện thoại + địa chỉ này vào hồ sơ để lần sau tự điền.</summary>
    public bool LuuDiaChi { get; set; }
}

/// <summary>Thông tin hiển thị kèm mã QR thanh toán trên trang cảm ơn.</summary>
public class ThongTinThanhToanQr
{
    public string QrUrl { get; set; } = "";
    public string DonVi { get; set; } = "";
    public string NhanTaiKhoan { get; set; } = "Số tài khoản";
    public string SoTaiKhoan { get; set; } = "";
    public string ChuTaiKhoan { get; set; } = "";
    public string NoiDung { get; set; } = "";
}

// ---------- Đánh giá ----------
public class FormDanhGia
{
    public int MaSanPham { get; set; }

    [Range(1, 5, ErrorMessage = "Vui lòng chọn số sao từ 1 đến 5.")]
    public int SoSao { get; set; } = 5;

    [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
    [MinLength(5, ErrorMessage = "Nội dung quá ngắn.")]
    public string NoiDung { get; set; } = "";
}

// ---------- Nhập kho ----------
/// <summary>Một dòng sản phẩm trong form tạo phiếu nhập kho (số lượng 0 = sản phẩm đó không nhập).</summary>
public class DongNhapHang
{
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
}

// ---------- Hồ sơ cá nhân ----------
public class FormHoSo
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    public string HoTen { get; set; } = "";

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string? SoDienThoai { get; set; }

    [StringLength(255)]
    public string? DiaChi { get; set; }

    public DateOnly? NgaySinh { get; set; }
}
