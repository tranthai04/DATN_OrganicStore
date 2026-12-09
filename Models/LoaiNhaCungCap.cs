namespace Organic.Models;

/// <summary>
/// Loại hình nhà cung cấp — mỗi NCC chỉ thuộc MỘT loại, mỗi loại gắn với nhóm danh mục thực phẩm.
/// MaDanhMuc tương ứng với các danh mục trong bảng danh_muc_san_pham (seed 1..8).
/// </summary>
public static class LoaiNhaCungCap
{
    public const string NongTrai = "nong_trai";           // trứng, sữa, rau củ, thịt
    public const string CheBien = "co_so_che_bien";      // bánh mì, mì, đồ hộp, đồ ăn vặt, đồ uống
    public const string ThuySan = "co_so_thuy_san";      // cá, tôm, cua

    public static readonly string[] TatCa = { NongTrai, CheBien, ThuySan };

    public static string Ten(string? loai) => loai switch
    {
        NongTrai => "Nông trại (nông sản)",
        CheBien => "Cơ sở chế biến (thực phẩm chế biến)",
        ThuySan => "Cơ sở thủy sản (hải sản)",
        _ => "Chưa xác định"
    };

    public static bool HopLe(string? loai) => loai is NongTrai or CheBien or ThuySan;

    /// <summary>Mô tả nhóm hàng tương ứng với loại hình NCC.</summary>
    public static string NhomHang(string? loai) => loai switch
    {
        NongTrai => "Trứng, sữa, rau củ, thịt",
        CheBien => "Bánh mì, mì, đồ hộp, đồ ăn vặt, đồ uống",
        ThuySan => "Cá, tôm, cua, hải sản",
        _ => "Chưa xác định"
    };

    /// <summary>Các mã danh mục sản phẩm mà loại hình NCC này được phép cung cấp.</summary>
    public static int[] DanhMucIds(string? loai) => loai switch
    {
        NongTrai => new[] { 1, 2, 3 },   // Rau củ quả, Sữa & trứng, Thịt sạch
        CheBien => new[] { 5, 6, 7, 8 }, // Bánh mì & bánh ngọt, Ngũ cốc & mì, Đồ uống, Đồ ăn vặt
        ThuySan => new[] { 4 },          // Hải sản
        _ => Array.Empty<int>()
    };
}
