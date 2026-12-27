using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>Một dòng trong giỏ hàng.</summary>
public class GioHangItem
{
    public int ma_san_pham { get; set; }
    public int so_luong { get; set; } = 1;
}

/// <summary>Kết quả thêm/cập nhật giỏ hàng.</summary>
public class KetQuaGioHang
{
    public bool thanh_cong { get; set; }
    public string thong_bao { get; set; } = "";
}

/// <summary>Tổng tiền giỏ hàng.</summary>
public class TongTienGioHang
{
    public decimal tong_tien_hang { get; set; }
    public decimal phi_giao_hang { get; set; }
    public decimal tong_cong => tong_tien_hang + phi_giao_hang;
    public bool duoc_mien_phi => phi_giao_hang == 0 && tong_tien_hang > 0;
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
    private const string KEY_MUA_NGAY = "MuaNgay";       // "ma_san_pham:so_luong" của lần mua ngay gần nhất
    private const string KEY_GIO_CHON = "GioHangChon";   // danh sách mã sản phẩm được tích chọn trong giỏ để thanh toán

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
        return _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.GioHang)
            .OrderBy(x => x.ngay_tao).ThenBy(x => x.ma_san_pham)
            .Select(x => new GioHangItem { ma_san_pham = x.ma_san_pham, so_luong = x.so_luong ?? 0 })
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
    {
        _session.SetString(KEY_CUA_HANG, maCuaHang.ToString());
        // Đổi cửa hàng thì bỏ lựa chọn thanh toán / mua ngay cũ (tồn kho và giỏ hàng đã thay đổi theo cửa hàng mới)
        XoaChonThanhToan();
    }

    // ---------- Lựa chọn thanh toán: mua ngay / tích chọn sản phẩm trong giỏ ----------
    public bool DangMuaNgay() => LayMuaNgay() != null;

    private (int MaSanPham, int SoLuong)? LayMuaNgay()
    {
        var s = _session.GetString(KEY_MUA_NGAY);
        if (string.IsNullOrWhiteSpace(s)) return null;
        var phan = s.Split(':');
        if (phan.Length == 2 && int.TryParse(phan[0], out var maSp) && int.TryParse(phan[1], out var soLuong)
            && maSp > 0 && soLuong > 0)
            return (maSp, soLuong);
        return null;
    }

    /// <summary>Các mã sản phẩm đang được tích chọn để thanh toán (null = chưa tích → thanh toán toàn bộ giỏ).</summary>
    public List<int>? DanhSachChon()
    {
        var s = _session.GetString(KEY_GIO_CHON);
        if (string.IsNullOrWhiteSpace(s)) return null;
        var ids = s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0)
            .Where(n => n > 0)
            .Distinct()
            .ToList();
        return ids.Count > 0 ? ids : null;
    }

    /// <summary>Lưu các sản phẩm được tích chọn trong giỏ để trang thanh toán chỉ tính các dòng này.</summary>
    public void LuuChon(IEnumerable<int> maSanPham)
    {
        var ids = maSanPham.Where(x => x > 0).Distinct().ToList();
        if (ids.Count == 0)
        {
            _session.Remove(KEY_GIO_CHON);
            return;
        }
        _session.SetString(KEY_GIO_CHON, string.Join(",", ids));
        _session.Remove(KEY_MUA_NGAY);
    }

    /// <summary>Mua ngay: chỉ mua đúng sản phẩm + số lượng này, KHÔNG thêm vào giỏ nên không kéo theo sản phẩm khác trong giỏ.</summary>
    public KetQuaGioHang ChonMuaNgay(AppDbContext db, int maSanPham, int soLuong)
    {
        if (_maNguoiDung is not int)
            return new KetQuaGioHang { thong_bao = "Vui lòng đăng nhập để mua hàng." };

        var sp = db.san_phams.FirstOrDefault(p => p.ma_san_pham == maSanPham && p.trang_thai == TrangThaiSanPham.DangBan);
        if (sp == null)
            return new KetQuaGioHang { thong_bao = "Sản phẩm không tồn tại hoặc đã ngừng bán." };
        if (sp.da_het_han)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đã hết hạn sử dụng nên không thể mua." };

        soLuong = Math.Max(1, soLuong);
        var ton = db.ton_khos.FirstOrDefault(t => t.ma_cua_hang == CuaHangDangChon() && t.ma_san_pham == maSanPham);
        if (ton == null || ton.so_luong_ton <= 0)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đang hết hàng tại cửa hàng này." };
        if (soLuong > ton.so_luong_ton)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' chỉ còn {ton.so_luong_ton} {sp.don_vi_tinh} tại cửa hàng này." };

        // Chỉ ghi nhận lựa chọn "mua ngay" vào phiên làm việc, không đụng vào giỏ hàng
        _session.SetString(KEY_MUA_NGAY, $"{maSanPham}:{soLuong}");
        _session.Remove(KEY_GIO_CHON);
        return new KetQuaGioHang { thanh_cong = true, thong_bao = $"Đang mua ngay '{sp.ten_san_pham}'." };
    }

    /// <summary>Thoát chế độ mua ngay (khi khách quay lại giỏ hàng hoặc thêm sản phẩm khác vào giỏ).</summary>
    public void XoaMuaNgay() => _session.Remove(KEY_MUA_NGAY);

    /// <summary>Xóa lựa chọn thanh toán hiện tại (cả mua ngay lẫn tích chọn trong giỏ).</summary>
    public void XoaChonThanhToan()
    {
        _session.Remove(KEY_MUA_NGAY);
        _session.Remove(KEY_GIO_CHON);
    }

    /// <summary>
    /// Sau khi đổi cửa hàng: xóa khỏi giỏ sản phẩm đã ngừng bán / hết hàng tại cửa hàng mới
    /// và điều chỉnh số lượng các dòng vượt tồn kho. Trả về (số dòng bị xóa, số dòng bị điều chỉnh).
    /// </summary>
    public (int SoXoa, int SoDieuChinh) DieuChinhGioTheoCuaHang()
    {
        if (_maNguoiDung is not int ma) return (0, 0);

        var items = _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.GioHang)
            .ToList();
        if (items.Count == 0) return (0, 0);

        var maCh = CuaHangDangChon();
        var ids = items.Select(i => i.ma_san_pham).ToList();
        var sanPhams = _db.san_phams.Where(p => ids.Contains(p.ma_san_pham)).ToDictionary(p => p.ma_san_pham);
        var tons = _db.ton_khos.Where(t => t.ma_cua_hang == maCh && ids.Contains(t.ma_san_pham))
            .ToDictionary(t => t.ma_san_pham, t => t.so_luong_ton);

        int soXoa = 0, soDieuChinh = 0;
        foreach (var it in items)
        {
            var conBan = sanPhams.TryGetValue(it.ma_san_pham, out var sp)
                         && sp.trang_thai == TrangThaiSanPham.DangBan && !sp.da_het_han;
            var ton = tons.GetValueOrDefault(it.ma_san_pham);
            if (!conBan || ton <= 0)
            {
                _db.san_pham_nguoi_dungs.Remove(it);
                soXoa++;
                continue;
            }

            var sl = it.so_luong ?? 0;
            if (sl <= 0)
            {
                it.so_luong = 1;
                soDieuChinh++;
            }
            else if (sl > ton)
            {
                it.so_luong = ton;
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
            return new KetQuaGioHang { thong_bao = "Vui lòng đăng nhập để mua hàng." };

        var sp = db.san_phams.FirstOrDefault(p => p.ma_san_pham == maSanPham && p.trang_thai == TrangThaiSanPham.DangBan);
        if (sp == null)
            return new KetQuaGioHang { thong_bao = "Sản phẩm không tồn tại hoặc đã ngừng bán." };
        if (sp.da_het_han)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đã hết hạn sử dụng nên không thể thêm vào giỏ." };

        var item = db.san_pham_nguoi_dungs.FirstOrDefault(x => x.ma_nguoi_dung == ma
            && x.loai_tuong_tac == TuongTac.GioHang && x.ma_san_pham == maSanPham);
        var themVao = Math.Max(1, soLuong);
        var hienCo = Math.Max(0, item?.so_luong ?? 0);
        var soLuongMoi = (long)hienCo + themVao;   // dùng long để tránh tràn số khi số lượng gửi lên rất lớn

        // Kiểm tra tồn kho tại cửa hàng đang chọn
        var ton = db.ton_khos.FirstOrDefault(t => t.ma_cua_hang == CuaHangDangChon() && t.ma_san_pham == maSanPham);
        if (ton == null || ton.so_luong_ton <= 0)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đang hết hàng tại cửa hàng này." };
        if (soLuongMoi > ton.so_luong_ton)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' chỉ còn {ton.so_luong_ton} {sp.don_vi_tinh} tại cửa hàng này." };

        if (item == null)
        {
            db.san_pham_nguoi_dungs.Add(new SanPhamNguoiDung
            {
                ma_nguoi_dung = ma,
                ma_san_pham = maSanPham,
                loai_tuong_tac = TuongTac.GioHang,
                so_luong = themVao,
                ngay_tao = DateTime.Now
            });
        }
        else item.so_luong = (int)soLuongMoi;

        db.SaveChanges();
        return new KetQuaGioHang { thanh_cong = true, thong_bao = $"Đã thêm '{sp.ten_san_pham}' vào giỏ hàng." };
    }

    public KetQuaGioHang CapNhatSoLuong(AppDbContext db, int maSanPham, int soLuong)
    {
        if (_maNguoiDung is not int ma)
            return new KetQuaGioHang { thong_bao = "Vui lòng đăng nhập để mua hàng." };

        var item = db.san_pham_nguoi_dungs.FirstOrDefault(x => x.ma_nguoi_dung == ma
            && x.loai_tuong_tac == TuongTac.GioHang && x.ma_san_pham == maSanPham);
        if (item == null) return new KetQuaGioHang { thong_bao = "Sản phẩm không có trong giỏ hàng." };

        if (soLuong <= 0)
        {
            db.san_pham_nguoi_dungs.Remove(item);
            db.SaveChanges();
            return new KetQuaGioHang { thanh_cong = true, thong_bao = "Đã xóa khỏi giỏ hàng." };
        }

        var sp = db.san_phams.FirstOrDefault(p => p.ma_san_pham == maSanPham);
        if (sp == null || sp.trang_thai != TrangThaiSanPham.DangBan)
            return new KetQuaGioHang { thong_bao = "Sản phẩm đã ngừng bán, vui lòng xóa khỏi giỏ hàng." };
        if (sp.da_het_han)
            return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đã hết hạn sử dụng, vui lòng xóa khỏi giỏ hàng." };

        var ton = db.ton_khos.FirstOrDefault(t => t.ma_cua_hang == CuaHangDangChon() && t.ma_san_pham == maSanPham);
        if (ton == null || soLuong > ton.so_luong_ton)
            return new KetQuaGioHang { thong_bao = $"Số lượng vượt tồn kho (còn {ton?.so_luong_ton ?? 0})." };

        item.so_luong = soLuong;
        db.SaveChanges();
        return new KetQuaGioHang { thanh_cong = true };
    }

    /// <summary>
    /// Cập nhật nhiều dòng giỏ hàng trong một lần lưu: kiểm tra hết hạn / ngừng bán / tồn kho của TẤT CẢ dòng trước,
    /// chỉ ghi khi mọi dòng hợp lệ (tránh cập nhật nửa chừng rồi báo lỗi).
    /// </summary>
    public KetQuaGioHang CapNhatNhieu(IEnumerable<(int MaSanPham, int SoLuong)> yeuCauCapNhat)
    {
        if (_maNguoiDung is not int ma)
            return new KetQuaGioHang { thong_bao = "Vui lòng đăng nhập để mua hàng." };

        var yeuCau = yeuCauCapNhat
            .Where(x => x.MaSanPham > 0 && x.SoLuong > 0)
            .GroupBy(x => x.MaSanPham)
            .Select(g => (MaSanPham: g.Key, SoLuong: g.Last().SoLuong))
            .ToList();
        if (yeuCau.Count == 0) return new KetQuaGioHang { thanh_cong = true };

        var ids = yeuCau.Select(x => x.MaSanPham).ToList();
        var items = _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.GioHang && ids.Contains(x.ma_san_pham))
            .ToDictionary(x => x.ma_san_pham);
        var sanPhams = _db.san_phams.Where(p => ids.Contains(p.ma_san_pham))
            .ToDictionary(p => p.ma_san_pham);
        var maCh = CuaHangDangChon();
        var tonKhos = _db.ton_khos.Where(t => t.ma_cua_hang == maCh && ids.Contains(t.ma_san_pham))
            .ToDictionary(t => t.ma_san_pham, t => t.so_luong_ton);

        foreach (var (maSp, sl) in yeuCau)
        {
            if (!items.ContainsKey(maSp))
                return new KetQuaGioHang { thong_bao = "Sản phẩm không có trong giỏ hàng." };
            if (!sanPhams.TryGetValue(maSp, out var sp) || sp.trang_thai != TrangThaiSanPham.DangBan)
                return new KetQuaGioHang { thong_bao = "Có sản phẩm đã ngừng bán, vui lòng xóa khỏi giỏ hàng." };
            if (sp.da_het_han)
                return new KetQuaGioHang { thong_bao = $"'{sp.ten_san_pham}' đã hết hạn sử dụng, vui lòng xóa khỏi giỏ hàng." };
            var ton = tonKhos.GetValueOrDefault(maSp);
            if (sl > ton)
                return new KetQuaGioHang { thong_bao = $"Số lượng của '{sp.ten_san_pham}' vượt tồn kho (còn {ton})." };
        }

        foreach (var (maSp, sl) in yeuCau) items[maSp].so_luong = sl;
        _db.SaveChanges();
        return new KetQuaGioHang { thanh_cong = true };
    }

    public void Xoa(int maSanPham)
    {
        if (_maNguoiDung is not int ma) return;
        var item = _db.san_pham_nguoi_dungs.FirstOrDefault(x => x.ma_nguoi_dung == ma
            && x.loai_tuong_tac == TuongTac.GioHang && x.ma_san_pham == maSanPham);
        if (item == null) return;
        _db.san_pham_nguoi_dungs.Remove(item);
        _db.SaveChanges();
    }

    public void XoaHet()
    {
        if (_maNguoiDung is not int ma) return;
        var items = _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.GioHang)
            .ToList();
        if (items.Count == 0) return;
        _db.san_pham_nguoi_dungs.RemoveRange(items);
        _db.SaveChanges();
    }

    /// <summary>Xóa khỏi giỏ đúng những sản phẩm vừa đặt mua — các dòng khác trong giỏ được giữ nguyên.</summary>
    public void XoaKhoiGio(IEnumerable<int> maSanPham)
    {
        if (_maNguoiDung is not int ma) return;
        var ids = maSanPham.Where(x => x > 0).Distinct().ToList();
        if (ids.Count == 0) return;
        var items = _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.GioHang && ids.Contains(x.ma_san_pham))
            .ToList();
        if (items.Count == 0) return;
        _db.san_pham_nguoi_dungs.RemoveRange(items);
        _db.SaveChanges();
    }

    public int SoMatHang() => DanhSachItem().Count;

    public int TongSoLuong() => DanhSachItem().Sum(i => i.so_luong);

    /// <summary>Chi tiết giỏ hàng kèm thông tin sản phẩm + tồn kho tại cửa hàng đang chọn.</summary>
    public List<(GioHangItem Item, SanPham SanPham, int TonKho)> ChiTiet(AppDbContext db)
    {
        var items = DanhSachItem();
        if (items.Count == 0) return new List<(GioHangItem, SanPham, int)>();

        var ids = items.Select(i => i.ma_san_pham).ToList();
        var sps = db.san_phams.Include(p => p.hinh_anhs).Where(p => ids.Contains(p.ma_san_pham)).ToList();
        var tons = db.ton_khos.Where(t => t.ma_cua_hang == CuaHangDangChon() && ids.Contains(t.ma_san_pham))
                        .ToDictionary(t => t.ma_san_pham, t => t.so_luong_ton);
        return items
            .Where(i => sps.Any(p => p.ma_san_pham == i.ma_san_pham))
            .Select(i => (i, sps.First(p => p.ma_san_pham == i.ma_san_pham), tons.GetValueOrDefault(i.ma_san_pham)))
            .ToList();
    }

    /// <summary>
    /// Các dòng sẽ thanh toán: nếu đang "Mua ngay" thì chỉ đúng sản phẩm đó (không kèm giỏ hàng);
    /// nếu không thì lấy các dòng được tích chọn trong giỏ (chưa tích → toàn bộ giỏ).
    /// </summary>
    public List<(GioHangItem Item, SanPham SanPham, int TonKho)> ChiTietThanhToan(AppDbContext db)
    {
        var muaNgay = LayMuaNgay();
        if (muaNgay != null)
        {
            var (maSp, soLuong) = muaNgay.Value;
            var sp = db.san_phams.Include(p => p.hinh_anhs).FirstOrDefault(p => p.ma_san_pham == maSp);
            // Sản phẩm mua ngay vừa ngừng bán / hết hạn / bị xóa → không còn gì để thanh toán
            if (sp == null || sp.trang_thai != TrangThaiSanPham.DangBan || sp.da_het_han)
                return new List<(GioHangItem, SanPham, int)>();
            var ton = db.ton_khos.Where(t => t.ma_cua_hang == CuaHangDangChon() && t.ma_san_pham == maSp)
                            .Select(t => t.so_luong_ton).FirstOrDefault();
            return new List<(GioHangItem, SanPham, int)>
            {
                (new GioHangItem { ma_san_pham = maSp, so_luong = soLuong }, sp, ton)
            };
        }

        var tatCa = ChiTiet(db);
        var chon = DanhSachChon();
        if (chon == null) return tatCa;
        return tatCa.Where(x => chon.Contains(x.Item.ma_san_pham)).ToList();
    }

    private static TongTienGioHang TinhTongDanhSach(IEnumerable<(GioHangItem Item, SanPham SanPham, int TonKho)> ds)
    {
        var t = new TongTienGioHang();
        foreach (var (item, sp, _) in ds) t.tong_tien_hang += sp.gia_ban * item.so_luong;
        t.phi_giao_hang = t.tong_tien_hang == 0 || t.tong_tien_hang >= MIEN_PHI_TU ? 0 : PHI_GIAO_HANG;
        return t;
    }

    /// <summary>Tổng tiền toàn bộ giỏ hàng (hiển thị ở trang giỏ hàng / mini giỏ).</summary>
    public TongTienGioHang TinhTong(AppDbContext db) => TinhTongDanhSach(ChiTiet(db));

    /// <summary>Tổng tiền của các dòng sẽ thanh toán (mua ngay hoặc các dòng được tích chọn).</summary>
    public TongTienGioHang TinhTongThanhToan(AppDbContext db) => TinhTongDanhSach(ChiTietThanhToan(db));
}
