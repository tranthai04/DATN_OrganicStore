using Microsoft.AspNetCore.Identity;

namespace Organic.Services;

/// <summary>
/// Băm và kiểm tra mật khẩu bằng thuật toán PBKDF2 của ASP.NET Core Identity.
/// Cùng thuật toán với mã băm trong database/02_seed.sql (mật khẩu mẫu "123456").
/// </summary>
public class MatKhauService
{
    private readonly PasswordHasher<object> _hasher = new();

    /// <summary>Sinh mã băm PBKDF2 từ mật khẩu gốc.</summary>
    public string Bam(string matKhau) => _hasher.HashPassword(null!, matKhau);

    /// <summary>Kiểm tra mật khẩu gốc có khớp với mã băm trong CSDL không.</summary>
    public bool KiemTra(string matKhau, string maBam)
        => _hasher.VerifyHashedPassword(null!, maBam, matKhau) != PasswordVerificationResult.Failed;
}
