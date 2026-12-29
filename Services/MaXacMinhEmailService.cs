using System.Security.Cryptography;

namespace Organic.Services;

/// <summary>Dữ liệu đăng ký tạm thời, chỉ tạo tài khoản sau khi người dùng nhập đúng mã gửi về Gmail.</summary>
public sealed class DangKyChoXacMinh
{
    public string ho_ten { get; set; } = "";
    public string email { get; set; } = "";
    public string mat_khau_bam { get; set; } = "";
    public string so_dien_thoai { get; set; } = "";
    public string vai_tro_dang_ky { get; set; } = "";
    public string? ten_nha_cung_cap { get; set; }
    public string? xuat_xu { get; set; }
    public string? loai_nha_cung_cap { get; set; }
    public int? ma_cua_hang { get; set; }
    public string? cccd { get; set; }
}

public enum KetQuaMaXacMinh
{
    ThanhCong,
    KhongTonTai,
    HetHan,
    SaiMa,
    QuaSoLan
}

public sealed class KetQuaKiemTraMa
{
    public KetQuaMaXacMinh ket_qua { get; init; }
    public int so_lan_con_lai { get; init; }
}

/// <summary>
/// Lưu mã xác minh email (OTP) và đăng ký tạm thời trong bộ nhớ — không thêm bảng/cột vào CSDL.
/// Mã hết hạn sau 10 phút, mỗi email chỉ được gửi lại sau 60 giây, nhập sai tối đa 5 lần.
/// </summary>
public sealed class MaXacMinhEmailService
{
    public const int ThoiHanMaPhut = 10;
    public const int ChoGuiLaiGiay = 60;
    public const int SoLanNhapToiDa = 5;
    public const int ThoiHanDangKyChoPhut = 30;

    public const string MucDichDangKy = "dang_ky";
    public const string MucDichDangNhap = "dang_nhap";

    private sealed class MaDangLuu
    {
        public string ma = "";
        public DateTime het_han;
        public DateTime gui_luc;
        public int so_lan_sai;
    }

    private sealed class DangKyDangLuu
    {
        public DangKyChoXacMinh du_lieu = new();
        public DateTime het_han;
    }

    private readonly object _khoa = new();
    private readonly Dictionary<string, MaDangLuu> _ma = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DangKyDangLuu> _dang_ky_cho = new(StringComparer.Ordinal);

    private static string ChuanHoaEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();
    private static string KhoaMa(string mucDich, string email) => mucDich + ":" + ChuanHoaEmail(email);

    /// <summary>Tạo mã 6 chữ số mới cho (mục đích, email), thay thế mã cũ nếu có.</summary>
    public string TaoMa(string mucDich, string email)
    {
        lock (_khoa)
        {
            DonDep();
            var ma = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _ma[KhoaMa(mucDich, email)] = new MaDangLuu
            {
                ma = ma,
                gui_luc = DateTime.Now,
                het_han = DateTime.Now.AddMinutes(ThoiHanMaPhut)
            };
            return ma;
        }
    }

    /// <summary>Số giây còn phải chờ trước khi được gửi lại mã; null nếu chưa có mã hiệu lực.</summary>
    public int? ThoiGianChoGuiLai(string mucDich, string email)
    {
        lock (_khoa)
        {
            var khoa = KhoaMa(mucDich, email);
            if (!_ma.TryGetValue(khoa, out var item)) return null;
            if (item.het_han <= DateTime.Now)
            {
                _ma.Remove(khoa);
                return null;
            }
            var conLai = (int)Math.Ceiling((item.gui_luc.AddSeconds(ChoGuiLaiGiay) - DateTime.Now).TotalSeconds);
            return conLai > 0 ? conLai : 0;
        }
    }

    /// <summary>Mã của (mục đích, email) còn hiệu lực hay không.</summary>
    public bool CoMaHieuLuc(string mucDich, string email)
    {
        lock (_khoa)
        {
            var khoa = KhoaMa(mucDich, email);
            if (!_ma.TryGetValue(khoa, out var item)) return false;
            if (item.het_han <= DateTime.Now)
            {
                _ma.Remove(khoa);
                return false;
            }
            return true;
        }
    }

    /// <summary>Kiểm tra mã người dùng nhập; mã đúng sẽ bị hủy để không dùng lại được.</summary>
    public KetQuaKiemTraMa KiemTraMa(string mucDich, string email, string? maNhap)
    {
        lock (_khoa)
        {
            var khoa = KhoaMa(mucDich, email);
            if (!_ma.TryGetValue(khoa, out var item))
                return new KetQuaKiemTraMa { ket_qua = KetQuaMaXacMinh.KhongTonTai };

            if (item.het_han <= DateTime.Now)
            {
                _ma.Remove(khoa);
                return new KetQuaKiemTraMa { ket_qua = KetQuaMaXacMinh.HetHan };
            }

            var maChuan = (maNhap ?? "").Trim();
            if (!string.Equals(item.ma, maChuan, StringComparison.Ordinal))
            {
                item.so_lan_sai++;
                if (item.so_lan_sai >= SoLanNhapToiDa)
                {
                    _ma.Remove(khoa);
                    return new KetQuaKiemTraMa { ket_qua = KetQuaMaXacMinh.QuaSoLan, so_lan_con_lai = 0 };
                }
                return new KetQuaKiemTraMa
                {
                    ket_qua = KetQuaMaXacMinh.SaiMa,
                    so_lan_con_lai = SoLanNhapToiDa - item.so_lan_sai
                };
            }

            _ma.Remove(khoa);
            return new KetQuaKiemTraMa { ket_qua = KetQuaMaXacMinh.ThanhCong };
        }
    }

    public void XoaMa(string mucDich, string email)
    {
        lock (_khoa)
        {
            _ma.Remove(KhoaMa(mucDich, email));
        }
    }

    /// <summary>Lưu hồ sơ đăng ký chờ xác minh (ghi đè nếu email đã có bản chờ trước đó).</summary>
    public void LuuDangKyCho(DangKyChoXacMinh duLieu)
    {
        lock (_khoa)
        {
            DonDep();
            _dang_ky_cho[ChuanHoaEmail(duLieu.email)] = new DangKyDangLuu
            {
                du_lieu = duLieu,
                het_han = DateTime.Now.AddMinutes(ThoiHanDangKyChoPhut)
            };
        }
    }

    public DangKyChoXacMinh? LayDangKyCho(string email)
    {
        lock (_khoa)
        {
            var khoa = ChuanHoaEmail(email);
            if (!_dang_ky_cho.TryGetValue(khoa, out var item)) return null;
            if (item.het_han <= DateTime.Now)
            {
                _dang_ky_cho.Remove(khoa);
                return null;
            }
            return item.du_lieu;
        }
    }

    public void XoaDangKyCho(string email)
    {
        lock (_khoa)
        {
            _dang_ky_cho.Remove(ChuanHoaEmail(email));
        }
    }

    private void DonDep()
    {
        var bayGio = DateTime.Now;
        foreach (var khoa in _ma.Where(x => x.Value.het_han <= bayGio).Select(x => x.Key).ToList())
            _ma.Remove(khoa);
        foreach (var khoa in _dang_ky_cho.Where(x => x.Value.het_han <= bayGio).Select(x => x.Key).ToList())
            _dang_ky_cho.Remove(khoa);
    }
}
