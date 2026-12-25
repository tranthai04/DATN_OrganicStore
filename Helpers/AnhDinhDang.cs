using Microsoft.AspNetCore.Http;

namespace Organic.Helpers;

/// <summary>Kiểm tra tệp tải lên có đúng là ảnh hợp lệ (dựa vào vài byte đầu tệp).</summary>
public static class AnhDinhDang
{
    public static readonly string[] DuoiChoPhep = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    public static bool LaAnhThatSu(IFormFile tep, string duoi)
    {
        Span<byte> dau = stackalloc byte[12];
        using var s = tep.OpenReadStream();
        var doc = s.Read(dau);
        if (doc < 12) return false;

        return duoi switch
        {
            ".jpg" or ".jpeg" => dau[0] == 0xFF && dau[1] == 0xD8 && dau[2] == 0xFF,
            ".png" => dau[0] == 0x89 && dau[1] == 0x50 && dau[2] == 0x4E && dau[3] == 0x47,
            ".gif" => dau[0] == 0x47 && dau[1] == 0x49 && dau[2] == 0x46 && dau[3] == 0x38,
            ".webp" => dau[0] == 0x52 && dau[1] == 0x49 && dau[2] == 0x46 && dau[3] == 0x46
                       && dau[8] == 0x57 && dau[9] == 0x45 && dau[10] == 0x42 && dau[11] == 0x50,
            _ => false
        };
    }
}
