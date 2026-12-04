using System.Security.Claims;
using Organic.Models;

namespace Organic.Services;

/// <summary>Đọc thông tin người dùng hiện tại từ các Claims của cookie đăng nhập.</summary>
public static class NguoiDungHienTai
{
    public static int? MaNguoiDung(this ClaimsPrincipal u)
    {
        var s = u.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(s, out var n) ? n : null;
    }

    public static string? HoTen(this ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.Name);

    public static string? VaiTro(this ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.Role);

    public static bool DaDangNhap(this ClaimsPrincipal u) => u.Identity?.IsAuthenticated == true;

    /// <summary>Mã cửa hàng của nhân viên đang đăng nhập (claim "MaCuaHang"), null nếu không phải nhân viên.</summary>
    public static int? MaCuaHang(this ClaimsPrincipal u)
    {
        var s = u.FindFirstValue("MaCuaHang");
        return int.TryParse(s, out var n) ? n : null;
    }

    /// <summary>Mã nhà cung cấp đang đăng nhập (claim "MaNhaCungCap").</summary>
    public static int? MaNhaCungCap(this ClaimsPrincipal u)
    {
        var s = u.FindFirstValue("MaNhaCungCap");
        return int.TryParse(s, out var n) ? n : null;
    }

    public static bool LaNhanVien(this ClaimsPrincipal u)
        => VaiTroNguoiDung.LaNhanVien(u.VaiTro());

    public static bool LaKhachHang(this ClaimsPrincipal u)
        => u.VaiTro() == VaiTroNguoiDung.KhachHang;
}
