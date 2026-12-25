using System.Text;
using Organic.Models;

namespace Organic.Helpers;

/// <summary>Trợ giúp hiển thị: định dạng tiền, sao đánh giá, nhãn trạng thái.</summary>
public static class HienThi
{
    /// <summary>Mã hiển thị có tiền tố chữ + số đệm 4 chữ số, ví dụ SP0001.</summary>
    public static string Ma(string tienTo, int ma) => $"{tienTo}{ma:D4}";

    public static string MaDonHang(int ma) => Ma("DH", ma);
    public static string MaHoaDon(int ma) => Ma("HD", ma);
    public static string MaPhieuNhap(int ma) => Ma("MPN", ma);
    public static string MaNguoiDung(int ma) => Ma("ND", ma);
    public static string MaNhanVien(int ma) => Ma("NV", ma);
    public static string MaSanPham(int ma) => Ma("SP", ma);
    public static string MaNhaCungCap(int ma) => Ma("NCC", ma);
    public static string MaCuaHang(int ma) => Ma("CH", ma);
    public static string MaDanhMuc(int ma) => Ma("DM", ma);
    public static string MaBaiViet(int ma) => Ma("BV", ma);
    public static string MaDanhGia(int ma) => Ma("DG", ma);

    public static string Tien(decimal? soTien) => soTien.HasValue ? $"{soTien.Value:N0} ₫" : "—";

    /// <summary>Số sao đầy đủ + sao rưỡi (svg dùng trong sprite của header).</summary>
    public static string Sao(double diem, int size = 16)
    {
        if (diem <= 0) return "<span class=\"text-muted small\">Chưa có đánh giá</span>";
        var sb = new StringBuilder();
        var full = (int)Math.Floor(diem);
        var half = diem - full >= 0.5;
        for (int i = 0; i < full && i < 5; i++)
            sb.Append($"<svg width=\"{size}\" height=\"{size}\" class=\"text-warning\"><use href=\"#star-full\"></use></svg>");
        if (half && full < 5)
            sb.Append($"<svg width=\"{size}\" height=\"{size}\" class=\"text-warning\"><use href=\"#star-half\"></use></svg>");
        return sb.ToString();
    }

    public static string NhanDonHang(string tt) => tt switch
    {
        TrangThaiDonHang.ChoXuLy => "<span class=\"badge bg-warning text-dark\">Chờ xử lý</span>",
        TrangThaiDonHang.DaXacNhan => "<span class=\"badge bg-info text-dark\">Đã xác nhận</span>",
        TrangThaiDonHang.DangGiao => "<span class=\"badge bg-primary\">Đang giao</span>",
        TrangThaiDonHang.DaGiao => "<span class=\"badge bg-success\">Đã giao</span>",
        TrangThaiDonHang.DaHuy => "<span class=\"badge bg-danger\">Đã hủy</span>",
        _ => $"<span class=\"badge bg-secondary\">{tt}</span>"
    };

    public static string NhanThanhToan(string tt) => tt switch
    {
        TrangThaiThanhToan.ChoXacNhan => "<span class=\"badge bg-warning text-dark\">Chờ xác nhận</span>",
        TrangThaiThanhToan.ThanhCong => "<span class=\"badge bg-success\">Thành công</span>",
        TrangThaiThanhToan.ThatBai => "<span class=\"badge bg-danger\">Thất bại</span>",
        TrangThaiThanhToan.DaHoanTien => "<span class=\"badge bg-secondary\">Đã hoàn tiền</span>",
        _ => $"<span class=\"badge bg-secondary\">{tt}</span>"
    };

    public static string NhanPhieuNhap(string tt) => tt switch
    {
        TrangThaiPhieuNhap.ChoDuyet => "<span class=\"badge bg-warning text-dark\">Chờ NCC duyệt</span>",
        TrangThaiPhieuNhap.DaXacNhan => "<span class=\"badge bg-info text-dark\">NCC đã duyệt — chờ nhận</span>",
        TrangThaiPhieuNhap.HoanThanh => "<span class=\"badge bg-success\">Hoàn thành</span>",
        TrangThaiPhieuNhap.BiTuChoi => "<span class=\"badge bg-danger\">Bị từ chối</span>",
        TrangThaiPhieuNhap.DaHuy => "<span class=\"badge bg-secondary\">Đã hủy</span>",
        _ => $"<span class=\"badge bg-secondary\">{tt}</span>"
    };

    public static string NhanNhaCungCap(string tt) => tt switch
    {
        TrangThaiNhaCungCap.DangHopTac => "<span class=\"badge bg-success\">Đang hợp tác</span>",
        TrangThaiNhaCungCap.TamNgung => "<span class=\"badge bg-warning text-dark\">Tạm ngừng</span>",
        _ => $"<span class=\"badge bg-secondary\">{tt}</span>"
    };

    public static string NhanTonKho(int ton) => ton <= 0
        ? "<span class=\"badge bg-danger\">Hết hàng</span>"
        : ton <= 5
            ? $"<span class=\"badge bg-warning text-dark\">Sắp hết ({ton})</span>"
            : $"<span class=\"badge bg-success\">Còn {ton}</span>";

    public static string NhanVaiTro(string? vaiTro) => VaiTroNguoiDung.Ten(vaiTro);

    /// <summary>Các bước trạng thái kế tiếp được phép của đơn hàng — dùng để vẽ nút chuyển trạng thái.</summary>
    public static Dictionary<string, string> ten_trang_thai_don => new()
    {
        [TrangThaiDonHang.ChoXuLy] = "Chờ xử lý",
        [TrangThaiDonHang.DaXacNhan] = "Đã xác nhận",
        [TrangThaiDonHang.DangGiao] = "Đang giao",
        [TrangThaiDonHang.DaGiao] = "Đã giao",
        [TrangThaiDonHang.DaHuy] = "Đã hủy"
    };

    public static string TenTrangThaiDonHang(string tt) => ten_trang_thai_don.GetValueOrDefault(tt, tt);

    public static string TenTrangThaiThanhToan(string tt) => tt switch
    {
        TrangThaiThanhToan.ChoXacNhan => "Chờ xác nhận",
        TrangThaiThanhToan.ThanhCong => "Thành công",
        TrangThaiThanhToan.ThatBai => "Thất bại",
        TrangThaiThanhToan.DaHoanTien => "Đã hoàn tiền",
        _ => tt
    };

    public static string TenTrangThaiPhieuNhap(string tt) => tt switch
    {
        TrangThaiPhieuNhap.ChoDuyet => "Chờ NCC duyệt",
        TrangThaiPhieuNhap.DaXacNhan => "NCC đã duyệt",
        TrangThaiPhieuNhap.HoanThanh => "Hoàn thành",
        TrangThaiPhieuNhap.BiTuChoi => "Bị từ chối",
        TrangThaiPhieuNhap.DaHuy => "Đã hủy",
        _ => tt
    };

    /// <summary>Return 'selected' if condition is true, empty string otherwise.</summary>
    public static string SelectedIf(bool condition) => condition ? "selected" : "";

    /// <summary>Return 'selected' if value matches current, empty string otherwise.</summary>
    public static string SelectedIf(string? current, string value) => string.Equals(current, value, StringComparison.OrdinalIgnoreCase) ? "selected" : "";

    /// <summary>Return 'selected' if int value matches current, empty string otherwise.</summary>
    public static string SelectedIf(int? current, int value) => current == value ? "selected" : "";

    /// <summary>Return 'selected' if int value matches current (zero-indexed), empty string otherwise.</summary>
    public static string SelectedIf(int current, int value) => current == value ? "selected" : "";
}
