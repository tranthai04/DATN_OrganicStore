using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;

namespace Organic.Services;

/// <summary>Một dòng trong giỏ hàng.</summary>
public class GioHangItem
{
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; } = 1;
}

/// <summary>Kết quả thêm/cập nhật giỏ hàng.</summary>
public class KetQuaGioHang
{
    public bool ThanhCong { get; set; }
    public string ThongBao { get; set; } = "";
}

/// <summary>Tổng tiền giỏ hàng.</summary>
public class TongTienGioHang
{
    public decimal TongTienHang { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongCong => TongTienHang + PhiGiaoHang;
    public bool DuocMienPhi => PhiGiaoHang == 0 && TongTienHang > 0;
}

/// <summary>
/// Giỏ hàng lưu trong bảng san_pham_nguoi_dung (loai_tuong_tac = 'gio_hang').
/// Giỏ hàng thuộc về MỘT cửa hàng đang chọn — chuỗi có nhiều cửa hàng, tồn kho tính theo từng cửa hàng.
/// </summary>
public class GioHangService
{
    public const decimal PHI_GIAO_HANG = 25000m;        // đơn dưới 300.000₫
    public const decimal MIEN_PHI_TU = 300000m;

    private const string KEY_CUA_HANG = "MaCuaHang";

    private readonly ISession _session;
    private readonly AppDbContext _db;
    private readonly int? _maNguoiDung;

    public GioHangService(ISession session, AppDbContext db, int? maNguoiDung = null)
    {
        _session = session;
        _db = db;
        _maNguoiDung = maNguoiDung;
    }

    // ---------- Giỏ hàng ----------
    public List<GioHangItem> DanhSachItem()
    {
        if (_maNguoiDung is not int ma) return new List<GioHangItem>();
        return _db.SanPhamNguoiDungs
            .Where(x => x.MaNguoiDung == ma && x.LoaiTuongTac == TuongTac.GioHang)
            .OrderBy(x => x.NgayTao).ThenBy(x => x.MaSanPham)
            .Select(x => new GioHangItem { MaSanPham = x.MaSanPham, SoLuong = x.SoLuong ?? 0 })
            .ToList();
    }

    // ---------- Cửa hàng đang chọn ----------
    /// <summary>Mã cửa hàng đang chọn (mặc định 1). Người mua chọn cửa hàng gần mình nhất.</summary>
    public int CuaHangDangChon()
    {
        var s = _session.GetString(KEY_CUA_HANG);
        return int.TryParse(s, out var n) && n > 0 ? n : 1;
    }

    public void ChonCuaHang(int maCuaHang)
        => _session.SetString(KEY_CUA_HANG, maCuaHang.ToString());

    /// <summary>
    /// Sau khi đổi cửa hàng: xóa khỏi giỏ sản phẩm đã ngừng bán / hết hàng tại cửa hàng mới
    /// và điều chỉnh số lượng các dòng vượt tồn kho. Trả về (số dòng bị xóa, số dòng bị điều chỉnh).
    /// </summary>
    public (int SoXoa, int SoDieuChinh) DieuChinhGioTheoCuaHang()
    {
        if (_maNguoiDung is not int ma) return (0, 0);

        var items = _db.SanPhamNguoiDungs
            .Where(x => x.MaNguoiDung == ma && x.LoaiTuongTac == TuongTac.GioHang)
            .ToList();
        if (items.Count == 0) return (0, 0);

        var maCh = CuaHangDangChon();
        var ids = items.Select(i => i.MaSanPham).ToList();
        var sanPhams = _db.SanPhams.Where(p => ids.Contains(p.MaSanPham)).ToDictionary(p => p.MaSanPham);
        var tons = _db.TonKhos.Where(t => t.MaCuaHang == maCh && ids.Contains(t.MaSanPham))
            .ToDictionary(t => t.MaSanPham, t => t.SoLuongTon);

        int soXoa = 0, soDieuChinh = 0;
        foreach (var it in items)
        {
            var conBan = sanPhams.TryGetValue(it.MaSanPham, out var sp) && sp.TrangThai == TrangThaiSanPham.DangBan;
            var ton = tons.GetValueOrDefault(it.MaSanPham);
            if (!conBan || ton <= 0)
            {
                _db.SanPhamNguoiDungs.Remove(it);
                soXoa++;
                continue;
            }

            var sl = it.SoLuong ?? 0;
            if (sl <= 0)
            {
                it.SoLuong = 1;
                soDieuChinh++;
            }
            else if (sl > ton)
            {
                it.SoLuong = ton;
                soDieuChinh++;
            }
        }

        if (soXoa > 0 || soDieuChinh > 0) _db.SaveChanges();
        return (soXoa, soDieuChinh);
    }

    // ---------- Thao tác ----------
    public KetQuaGioHang Them(AppDbContext db, int maSanPham, int soLuong = 1)
    {
        if (_maNguoiDung is not int ma)
            return new KetQuaGioHang { ThongBao = "Vui lòng đăng nhập để mua hàng." };

        var sp = db.SanPhams.FirstOrDefault(p => p.MaSanPham == maSanPham && p.TrangThai == TrangThaiSanPham.DangBan);
        if (sp == null)
            return new KetQuaGioHang { ThongBao = "Sản phẩm không tồn tại hoặc đã ngừng bán." };

        var item = db.SanPhamNguoiDungs.FirstOrDefault(x => x.MaNguoiDung == ma
            && x.LoaiTuongTac == TuongTac.GioHang && x.MaSanPham == maSanPham);
        var soLuongMoi = (item?.SoLuong ?? 0) + Math.Max(1, soLuong);

        // Kiểm tra tồn kho tại cửa hàng đang chọn
        var ton = db.TonKhos.FirstOrDefault(t => t.MaCuaHang == CuaHangDangChon() && t.MaSanPham == maSanPham);
        if (ton == null || ton.SoLuongTon <= 0)
            return new KetQuaGioHang { ThongBao = $"'{sp.TenSanPham}' đang hết hàng tại cửa hàng này." };
        if (soLuongMoi > ton.SoLuongTon)
            return new KetQuaGioHang { ThongBao = $"'{sp.TenSanPham}' chỉ còn {ton.SoLuongTon} {sp.DonViTinh} tại cửa hàng này." };

        if (item == null)
        {
            db.SanPhamNguoiDungs.Add(new SanPhamNguoiDung
            {
                MaNguoiDung = ma,
                MaSanPham = maSanPham,
                LoaiTuongTac = TuongTac.GioHang,
                SoLuong = Math.Max(1, soLuong),
                NgayTao = DateTime.Now
            });
        }
        else item.SoLuong = soLuongMoi;

        db.SaveChanges();
        return new KetQuaGioHang { ThanhCong = true, ThongBao = $"Đã thêm '{sp.TenSanPham}' vào giỏ hàng." };
    }

    public KetQuaGioHang CapNhatSoLuong(AppDbContext db, int maSanPham, int soLuong)
    {
        if (_maNguoiDung is not int ma)
            return new KetQuaGioHang { ThongBao = "Vui lòng đăng nhập để mua hàng." };

        var item = db.SanPhamNguoiDungs.FirstOrDefault(x => x.MaNguoiDung == ma
            && x.LoaiTuongTac == TuongTac.GioHang && x.MaSanPham == maSanPham);
        if (item == null) return new KetQuaGioHang { ThongBao = "Sản phẩm không có trong giỏ hàng." };

        if (soLuong <= 0)
        {
            db.SanPhamNguoiDungs.Remove(item);
            db.SaveChanges();
            return new KetQuaGioHang { ThanhCong = true, ThongBao = "Đã xóa khỏi giỏ hàng." };
        }

        var ton = db.TonKhos.FirstOrDefault(t => t.MaCuaHang == CuaHangDangChon() && t.MaSanPham == maSanPham);
        if (ton == null || soLuong > ton.SoLuongTon)
            return new KetQuaGioHang { ThongBao = $"Số lượng vượt tồn kho (còn {ton?.SoLuongTon ?? 0})." };

        item.SoLuong = soLuong;
        db.SaveChanges();
        return new KetQuaGioHang { ThanhCong = true };
    }

    public void Xoa(int maSanPham)
    {
        if (_maNguoiDung is not int ma) return;
        var item = _db.SanPhamNguoiDungs.FirstOrDefault(x => x.MaNguoiDung == ma
            && x.LoaiTuongTac == TuongTac.GioHang && x.MaSanPham == maSanPham);
        if (item == null) return;
        _db.SanPhamNguoiDungs.Remove(item);
        _db.SaveChanges();
    }

    public void XoaHet()
    {
        if (_maNguoiDung is not int ma) return;
        var items = _db.SanPhamNguoiDungs
            .Where(x => x.MaNguoiDung == ma && x.LoaiTuongTac == TuongTac.GioHang)
            .ToList();
        if (items.Count == 0) return;
        _db.SanPhamNguoiDungs.RemoveRange(items);
        _db.SaveChanges();
    }

    public int SoMatHang() => DanhSachItem().Count;

    public int TongSoLuong() => DanhSachItem().Sum(i => i.SoLuong);

    /// <summary>Chi tiết giỏ hàng kèm thông tin sản phẩm + tồn kho tại cửa hàng đang chọn.</summary>
    public List<(GioHangItem Item, SanPham SanPham, int TonKho)> ChiTiet(AppDbContext db)
    {
        var items = DanhSachItem();
        if (items.Count == 0) return new List<(GioHangItem, SanPham, int)>();

        var ids = items.Select(i => i.MaSanPham).ToList();
        var sps = db.SanPhams.Include(p => p.HinhAnhs).Where(p => ids.Contains(p.MaSanPham)).ToList();
        var tons = db.TonKhos.Where(t => t.MaCuaHang == CuaHangDangChon() && ids.Contains(t.MaSanPham))
                        .ToDictionary(t => t.MaSanPham, t => t.SoLuongTon);
        return items
            .Where(i => sps.Any(p => p.MaSanPham == i.MaSanPham))
            .Select(i => (i, sps.First(p => p.MaSanPham == i.MaSanPham), tons.GetValueOrDefault(i.MaSanPham)))
            .ToList();
    }

    public TongTienGioHang TinhTong(AppDbContext db)
    {
        var t = new TongTienGioHang();
        foreach (var (item, sp, _) in ChiTiet(db)) t.TongTienHang += sp.GiaBan * item.SoLuong;
        t.PhiGiaoHang = t.TongTienHang == 0 || t.TongTienHang >= MIEN_PHI_TU ? 0 : PHI_GIAO_HANG;
        return t;
    }
}
