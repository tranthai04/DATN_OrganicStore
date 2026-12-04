using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;

namespace Organic.Services;

/// <summary>Một dòng trong giỏ hàng (lưu trong Session dạng JSON).</summary>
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
/// Giỏ hàng lưu trong Session của trình duyệt (khách vãng lai vẫn mua được).
/// Giỏ hàng thuộc về MỘT cửa hàng đang chọn — chuỗi có nhiều cửa hàng, tồn kho tính theo từng cửa hàng.
/// </summary>
public class GioHangService
{
    public const decimal PHI_GIAO_HANG = 25000m;        // đơn dưới 300.000₫
    public const decimal MIEN_PHI_TU = 300000m;

    private const string KEY_GIO_HANG = "GioHang";
    private const string KEY_CUA_HANG = "MaCuaHang";

    private readonly ISession _session;

    public GioHangService(ISession session) => _session = session;

    // ---------- Giỏ hàng ----------
    public List<GioHangItem> DanhSachItem()
    {
        var json = _session.GetString(KEY_GIO_HANG);
        if (string.IsNullOrEmpty(json)) return new List<GioHangItem>();
        try
        {
            return JsonSerializer.Deserialize<List<GioHangItem>>(json) ?? new List<GioHangItem>();
        }
        catch
        {
            return new List<GioHangItem>();
        }
    }

    public void LuuDanhSach(List<GioHangItem> items)
        => _session.SetString(KEY_GIO_HANG, JsonSerializer.Serialize(items));

    // ---------- Cửa hàng đang chọn ----------
    /// <summary>Mã cửa hàng đang chọn (mặc định 1). Người mua chọn cửa hàng gần mình nhất.</summary>
    public int CuaHangDangChon()
    {
        var s = _session.GetString(KEY_CUA_HANG);
        return int.TryParse(s, out var n) && n > 0 ? n : 1;
    }

    public void ChonCuaHang(int maCuaHang)
        => _session.SetString(KEY_CUA_HANG, maCuaHang.ToString());

    // ---------- Thao tác ----------
    public KetQuaGioHang Them(AppDbContext db, int maSanPham, int soLuong = 1)
    {
        var sp = db.SanPhams.FirstOrDefault(p => p.MaSanPham == maSanPham && p.TrangThai == TrangThaiSanPham.DangBan);
        if (sp == null)
            return new KetQuaGioHang { ThongBao = "Sản phẩm không tồn tại hoặc đã ngừng bán." };

        var items = DanhSachItem();
        var item = items.FirstOrDefault(i => i.MaSanPham == maSanPham);
        var soLuongMoi = (item?.SoLuong ?? 0) + Math.Max(1, soLuong);

        // Kiểm tra tồn kho tại cửa hàng đang chọn
        var ton = db.TonKhos.FirstOrDefault(t => t.MaCuaHang == CuaHangDangChon() && t.MaSanPham == maSanPham);
        if (ton == null || ton.SoLuongTon <= 0)
            return new KetQuaGioHang { ThongBao = $"'{sp.TenSanPham}' đang hết hàng tại cửa hàng này." };
        if (soLuongMoi > ton.SoLuongTon)
            return new KetQuaGioHang { ThongBao = $"'{sp.TenSanPham}' chỉ còn {ton.SoLuongTon} {sp.DonViTinh} tại cửa hàng này." };

        if (item == null) items.Add(new GioHangItem { MaSanPham = maSanPham, SoLuong = Math.Max(1, soLuong) });
        else item.SoLuong = soLuongMoi;
        LuuDanhSach(items);
        return new KetQuaGioHang { ThanhCong = true, ThongBao = $"Đã thêm '{sp.TenSanPham}' vào giỏ hàng." };
    }

    public KetQuaGioHang CapNhatSoLuong(AppDbContext db, int maSanPham, int soLuong)
    {
        var items = DanhSachItem();
        var item = items.FirstOrDefault(i => i.MaSanPham == maSanPham);
        if (item == null) return new KetQuaGioHang { ThongBao = "Sản phẩm không có trong giỏ hàng." };
        if (soLuong <= 0) { items.Remove(item); LuuDanhSach(items); return new KetQuaGioHang { ThanhCong = true, ThongBao = "Đã xóa khỏi giỏ hàng." }; }

        var ton = db.TonKhos.FirstOrDefault(t => t.MaCuaHang == CuaHangDangChon() && t.MaSanPham == maSanPham);
        if (ton == null || soLuong > ton.SoLuongTon)
            return new KetQuaGioHang { ThongBao = $"Số lượng vượt tồn kho (còn {ton?.SoLuongTon ?? 0})." };

        item.SoLuong = soLuong;
        LuuDanhSach(items);
        return new KetQuaGioHang { ThanhCong = true };
    }

    public void Xoa(int maSanPham)
    {
        var items = DanhSachItem();
        items.RemoveAll(i => i.MaSanPham == maSanPham);
        LuuDanhSach(items);
    }

    public void XoaHet() => LuuDanhSach(new List<GioHangItem>());

    public int SoMatHang() => DanhSachItem().Count;

    public int TongSoLuong() => DanhSachItem().Sum(i => i.SoLuong);

    /// <summary>Chi tiết giỏ hàng kèm thông tin sản phẩm + tồn kho tại cửa hàng đang chọn.</summary>
    public List<(GioHangItem Item, SanPham SanPham, int TonKho)> ChiTiet(AppDbContext db)
    {
        var items = DanhSachItem();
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
