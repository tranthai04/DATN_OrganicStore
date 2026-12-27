namespace Organic.Models;

/// <summary>
/// Loại hình nhà cung cấp — mỗi NCC chỉ thuộc MỘT loại, mỗi loại gắn với nhóm danh mục thực phẩm.
/// MaDanhMuc tương ứng với các danh mục trong bảng danh_muc_san_pham (seed 1..7).
/// </summary>
public static class LoaiNhaCungCap
{
    public const string NongSan = "nong_san_trong_trot";       // rau, củ, quả
    public const string CheBien = "thuc_pham_che_bien";        // sữa, trứng
    public const string TuoiSong = "thuc_pham_tuoi_song";      // thịt, hải sản

    public static readonly string[] TatCa = { NongSan, CheBien, TuoiSong };

    public static string Ten(string? loai) => loai switch
    {
        NongSan => "Nông sản (trồng trọt)",
        CheBien => "Thực phẩm chế biến",
        TuoiSong => "Thực phẩm tươi sống",
        _ => "Chưa xác định"
    };

    public static bool HopLe(string? loai) => loai is NongSan or CheBien or TuoiSong;

    /// <summary>Mô tả nhóm hàng tương ứng với loại hình NCC.</summary>
    public static string NhomHang(string? loai) => loai switch
    {
        NongSan => "Rau, củ, quả",
        CheBien => "Sữa, trứng",
        TuoiSong => "Thịt, hải sản",
        _ => "Chưa xác định"
    };

    /// <summary>Các mã danh mục sản phẩm mà loại hình NCC này được phép cung cấp.</summary>
    public static int[] DanhMucIds(string? loai) => loai switch
    {
        NongSan => new[] { 1, 2, 3 },        // Rau, Củ, Quả
        CheBien => new[] { 4, 5 },           // Sữa, Trứng
        TuoiSong => new[] { 6, 7 },          // Thịt, Hải sản
        _ => Array.Empty<int>()
    };
}
