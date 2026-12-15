namespace Organic.Helpers;

/// <summary>
/// Tách danh sách đường dẫn ảnh sản phẩm từ ô nhập nhiều dòng của form
/// (chấp nhận xuống dòng, dấu phẩy, dấu chấm phẩy; bỏ khoảng trắng và ảnh trùng).
/// </summary>
public static class DanhSachHinh
{
    public static List<string> Tach(string? chuoi)
        => (chuoi ?? string.Empty)
            .Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct()
            .ToList();
}
