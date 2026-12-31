namespace Organic.Models;

/// <summary>
/// Các giá trị ENUM dùng trong CSDL (viết thường, nối bằng dấu gạch dưới) và tên hiển thị tiếng Việt.
/// Mọi giá trị nằm ở đây để tránh gõ sai chuỗi ở nhiều nơi.
/// </summary>
public static class VaiTroNguoiDung
{
    public const string KhachHang = "khach_hang";
    public const string CuaHangTruong = "cua_hang_truong";
    public const string NhanVienBanHang = "nhan_vien_ban_hang";
    public const string NhanVienKho = "nhan_vien_kho";
    public const string NhaCungCap = "nha_cung_cap";
    public const string Admin = "admin";

    /// <summary>3 vai trò làm việc TẠI cửa hàng (dùng cho [Authorize(Roles = ...)]).</summary>
    public const string NhanVien = CuaHangTruong + "," + NhanVienBanHang + "," + NhanVienKho;

    public static bool LaNhanVien(string? vaiTro)
        => vaiTro is CuaHangTruong or NhanVienBanHang or NhanVienKho;

    public static string Ten(string? vaiTro) => vaiTro switch
    {
        KhachHang => "Khách hàng",
        CuaHangTruong => "Cửa hàng trưởng",
        NhanVienBanHang => "Nhân viên bán hàng",
        NhanVienKho => "Nhân viên kho",
        NhaCungCap => "Nhà cung cấp",
        Admin => "Quản trị viên",
        _ => "Không rõ"
    };

    /// <summary>Chuẩn hóa chức vụ nhân viên: dữ liệu cũ có thể lưu mã vai trò hoặc tên tiếng Việt.</summary>
    public static string MaChucVu(string? chucVu) => chucVu?.Trim() switch
    {
        CuaHangTruong or "Cửa hàng trưởng" => CuaHangTruong,
        NhanVienBanHang or "Nhân viên bán hàng" or "Bán hàng" => NhanVienBanHang,
        NhanVienKho or "Nhân viên kho" or "Kho" => NhanVienKho,
        _ => chucVu?.Trim() ?? string.Empty
    };

    public static string TenChucVu(string? chucVu)
    {
        var ma = MaChucVu(chucVu);
        return ma switch
        {
            CuaHangTruong => "Cửa hàng trưởng",
            NhanVienBanHang => "Nhân viên bán hàng",
            NhanVienKho => "Nhân viên kho",
            "" => "—",
            _ => chucVu!.Trim()
        };
    }
}

public static class TrangThaiTaiKhoan
{
    public const string HoatDong = "hoat_dong";
    public const string BiKhoa = "bi_khoa";
    /// <summary>Tài khoản nhà cung cấp / cửa hàng trưởng tự đăng ký, chờ quản trị viên duyệt.</summary>
    public const string ChoDuyet = "cho_duyet";

    public static string Ten(string? trangThai) => trangThai switch
    {
        HoatDong => "Hoạt động",
        BiKhoa => "Bị khóa",
        ChoDuyet => "Chờ duyệt",
        _ => "Không rõ"
    };
}

public static class TrangThaiCuaHang
{
    public const string HoatDong = "hoat_dong";
    public const string TamNgung = "tam_ngung";
}

public static class TrangThaiNhaCungCap
{
    public const string DangHopTac = "dang_hop_tac";
    public const string TamNgung = "tam_ngung";
}

public static class TrangThaiNhanVien
{
    public const string DangLam = "dang_lam";
    public const string NghieViec = "nghi_viec";
}

public static class TrangThaiSanPham
{
    public const string DangBan = "dang_ban";
    public const string NgungBan = "ngung_ban";
}

public static class TrangThaiDonHang
{
    public const string ChoXuLy = "cho_xu_ly";
    public const string DaXacNhan = "da_xac_nhan";
    public const string DangGiao = "dang_giao";
    public const string DaGiao = "da_giao";
    public const string DaHuy = "da_huy";

    /// <summary>Trạng thái kế tiếp được phép chuyển đến từ trạng thái hiện tại.</summary>
    public static readonly Dictionary<string, string[]> BuocTiepTheo = new()
    {
        [ChoXuLy] = new[] { DaXacNhan, DaHuy },
        [DaXacNhan] = new[] { DangGiao, DaHuy },
        [DangGiao] = new[] { DaGiao },
        [DaGiao] = Array.Empty<string>(),
        [DaHuy] = Array.Empty<string>()
    };
}

public static class TrangThaiThanhToan
{
    public const string ChoXacNhan = "cho_xac_nhan";
    public const string ThanhCong = "thanh_cong";
    public const string ThatBai = "that_bai";
    public const string DaHoanTien = "da_hoan_tien";
}

public static class PhuongThucThanhToan
{
    public const string Cod = "COD";
    public const string ChuyenKhoan = "chuyen_khoan";

    /// <summary>Phương thức cũ: chỉ giữ để hiển thị những đơn đã phát sinh trước khi ngừng hỗ trợ ví điện tử.</summary>
    public const string ViDienTu = "vi_dien_tu";

    public static readonly string[] TatCa = { Cod, ChuyenKhoan };

    public static string Ten(string? ma) => ma switch
    {
        Cod => "Thanh toán khi nhận hàng (COD)",
        ChuyenKhoan => "Chuyển khoản ngân hàng",
        ViDienTu => "Ví điện tử (ngừng hỗ trợ)",
        _ => ma ?? ""
    };
}

public static class TrangThaiDanhGia
{
    public const string HienThi = "hien_thi";
    public const string An = "an";
}

public static class TrangThaiPhieuNhap
{
    public const string ChoDuyet = "cho_duyet";       // chờ nhà cung cấp xác nhận xuất hàng
    public const string DaXacNhan = "da_xac_nhan";   // NCC đã xác nhận, chờ kho nhận hàng
    public const string HoanThanh = "hoan_thanh";    // kho đã nhận hàng, tồn kho đã tăng
    public const string BiTuChoi = "bi_tu_choi";
    public const string DaHuy = "da_huy";
}
