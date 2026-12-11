using Microsoft.AspNetCore.Http;

namespace Organic.Services;

/// <summary>
/// Trạng thái bật/tắt AI của riêng từng phiên đăng nhập (lưu trong Session).
/// AI chỉ "khả dụng" khi appsettings.json đã bật TroLy:BatAiNgoai và có BaseUrl + Model;
/// khi khả dụng thì mặc định BẬT, người dùng có thể tắt để dùng hoàn toàn offline.
/// </summary>
public static class TroLyPhien
{
    private const string Khoa = "TroLy.Ai";

    public static bool AiKhaDung(IConfiguration cauHinh)
    {
        if (!cauHinh.GetValue<bool>("TroLy:BatAiNgoai")) return false;

        var baseUrl = (cauHinh["TroLy:BaseUrl"] ?? string.Empty).Trim();
        var model = (cauHinh["TroLy:Model"] ?? string.Empty).Trim();
        if (baseUrl.Length == 0 || model.Length == 0) return false;

        // Có key là đủ; riêng Ollama/máy nội bộ thì không cần key.
        if (!string.IsNullOrWhiteSpace(cauHinh["TroLy:ApiKey"])) return true;
        return baseUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase)
               || baseUrl.Contains("127.0.0.1", StringComparison.Ordinal);
    }

    /// <summary>Phiên này có đang dùng AI không (mặc định có, nếu chưa từng tắt).</summary>
    public static bool DangBat(ISession phien) => phien.GetString(Khoa) != "0";

    /// <summary>Đảo trạng thái và trả về trạng thái mới.</summary>
    public static bool Dao(ISession phien)
    {
        var moiBat = !DangBat(phien);
        phien.SetString(Khoa, moiBat ? "1" : "0");
        return moiBat;
    }
}
