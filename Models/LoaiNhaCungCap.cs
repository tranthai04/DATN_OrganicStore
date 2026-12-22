namespace Organic.Models;

/// <summary>
/// Loại hình nhà cung cấp — mỗi NCC chỉ thuộc MỘT loại, mỗi loại gắn với nhóm danh mục thực phẩm.
/// MaDanhMuc tương ứng với các danh mục trong bảng danh_muc_san_pham (seed 1..7).
/// </summary>
public static class LoaiNhaCungCap
{
    public const string NongTrai = "nong_trai";           // rau, củ, quả, sữa, trứng, thịt
    public const string ThuySan = "co_so_thuy_san";      // cá, tôm, cua, mực, hải sản

    public static readonly string[] TatCa = { NongTrai, ThuySan };

    public static string Ten(string? loai) => loai switch
    {
        NongTrai => "Nông trại (nông sản)",
        ThuySan => "Cơ sở thủy sản (hải sản)",
        _ => "Chưa xác định"
    };

    public static bool HopLe(string? loai) => loai is NongTrai or ThuySan;

    /// <summary>Mô tả nhóm hàng tương ứng với loại hình NCC.</summary>
    public static string NhomHang(string? loai) => loai switch
    {
        NongTrai => "Rau, củ, quả, sữa, trứng, thịt",
        ThuySan => "Hải sản (cá, tôm, cua, mực...)",
        _ => "Chưa xác định"
    };

    /// <summary>Các mã danh mục sản phẩm mà loại hình NCC này được phép cung cấp.</summary>
    public static int[] DanhMucIds(string? loai) => loai switch
    {
        NongTrai => new[] { 1, 2, 3, 4, 5, 6 }, // Rau, Củ, Quả, Sữa, Trứng, Thịt
        ThuySan => new[] { 7 },                  // Hải sản
        _ => Array.Empty<int>()
    };
}
