using System.ComponentModel.DataAnnotations;

namespace Organic.Models;

/// <summary>Dữ liệu một thẻ sản phẩm hiển thị trong các danh sách (đã tính điểm đánh giá + tồn kho cửa hàng đang chọn).</summary>
public class SanPhamCard
{
    public int ma_san_pham { get; set; }
    public string ten_san_pham { get; set; } = "";
    public string hinh { get; set; } = "/images/sample-image.jpg";
    public decimal gia_ban { get; set; }
    public string don_vi_tinh { get; set; } = "";
    public bool? la_huu_co { get; set; }
    public string ten_danh_muc { get; set; } = "";
    public double diem_danh_gia { get; set; }
    public int so_danh_gia { get; set; }
    public int ton_kho { get; set; }
    public DateTime? han_su_dung { get; set; }
    /// <summary>Sản phẩm đang nằm trong danh sách yêu thích (session) của khách hiện tại.</summary>
    public bool da_yeu_thich { get; set; }
}

// ---------- Đăng nhập / đăng ký ----------
public class FormDangNhap
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string mat_khau { get; set; } = "";
}

/// <summary>Nhập mã xác minh 6 chữ số gửi về Gmail (dùng cho xác minh đăng ký và xác minh đăng nhập).</summary>
public class FormXacMinh
{
    [Required(ErrorMessage = "Thiếu thông tin email cần xác minh.")]
    public string email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mã xác minh.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã xác minh gồm đúng 6 chữ số.")]
    public string ma_xac_minh { get; set; } = "";

    /// <summary>Đường dẫn quay về sau khi đăng nhập xong (nếu có).</summary>
    public string? troVe { get; set; }
}

public class FormDangKy
{
    /// <summary>Vai trò đăng ký: khach_hang | nha_cung_cap | cua_hang_truong.</summary>
    public string vai_tro_dang_ky { get; set; } = VaiTroNguoiDung.KhachHang;

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string ho_ten { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150)]
    public string email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string mat_khau { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(mat_khau), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string xac_nhan_mat_khau { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string so_dien_thoai { get; set; } = "";

    // ---------- Nhà cung cấp ----------
    [StringLength(150, ErrorMessage = "Tên nhà cung cấp tối đa 150 ký tự.")]
    public string? ten_nha_cung_cap { get; set; }

    [StringLength(100, ErrorMessage = "Xuất xứ tối đa 100 ký tự.")]
    public string? xuat_xu { get; set; }

    /// <summary>Loại hình NCC: nong_san_trong_trot | thuc_pham_che_bien | thuc_pham_tuoi_song (mỗi NCC chỉ 1 loại).</summary>
    public string? loai_nha_cung_cap { get; set; }

    // ---------- Cửa hàng trưởng ----------
    public int? ma_cua_hang { get; set; }

    [StringLength(20, ErrorMessage = "CCCD tối đa 20 ký tự.")]
    public string? cccd { get; set; }
}

// ---------- Thanh toán (đặt hàng) ----------
public class FormGiaoHang
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
    [StringLength(100)]
    public string ten_nguoi_nhan { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string so_dien_thoai { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
    [StringLength(255)]
    public string dia_chi { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    public string phuong_thuc { get; set; } = PhuongThucThanhToan.Cod;

    public string? ghi_chu { get; set; }

    /// <summary>Mã giảm giá đã áp dụng (rỗng nếu không dùng).</summary>
    [StringLength(30)]
    public string? ma_giam_gia { get; set; }

    /// <summary>Lưu số điện thoại + địa chỉ này vào hồ sơ để lần sau tự điền.</summary>
    public bool luu_dia_chi { get; set; }
}

/// <summary>Thông tin hiển thị kèm mã QR thanh toán trên trang cảm ơn.</summary>
public class ThongTinThanhToanQr
{
    public string qr_url { get; set; } = "";
    public string don_vi { get; set; } = "";
    public string nhan_tai_khoan { get; set; } = "Số tài khoản";
    public string so_tai_khoan { get; set; } = "";
    public string chu_tai_khoan { get; set; } = "";
    public string noi_dung { get; set; } = "";
}

// ---------- Đánh giá ----------
public class FormDanhGia
{
    public int ma_san_pham { get; set; }

    [Range(1, 5, ErrorMessage = "Vui lòng chọn số sao từ 1 đến 5.")]
    public int so_sao { get; set; } = 5;

    [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá.")]
    [MinLength(5, ErrorMessage = "Nội dung quá ngắn.")]
    public string noi_dung { get; set; } = "";
}

// ---------- Nhập kho ----------
/// <summary>Một dòng sản phẩm trong form tạo phiếu nhập kho (số lượng 0 = sản phẩm đó không nhập).</summary>
public class DongNhapHang
{
    public int ma_san_pham { get; set; }
    public int so_luong { get; set; }
    public decimal don_gia { get; set; }
}

// ---------- Hồ sơ cá nhân ----------
public class FormHoSo
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    public string ho_ten { get; set; } = "";

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string? so_dien_thoai { get; set; }

    [StringLength(255)]
    public string? dia_chi { get; set; }

    public DateOnly? ngay_sinh { get; set; }
}
