using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Services;

/// <summary>
/// Nghiệp vụ đơn hàng: đặt hàng online (trừ tồn kho an toàn), bán tại quầy,
/// chuyển trạng thái theo đúng luồng, xác nhận thanh toán, hủy đơn (hoàn tồn kho).
/// </summary>
public static class DonHangService
{
    // ---------- Tồn kho ----------
    /// <summary>Trừ tồn kho (kèm điều kiện so_luong_ton >= số lượng) — trả về false nếu không đủ.</summary>
    public static bool TruTonKho(AppDbContext db, int maCuaHang, int maSanPham, int soLuong)
    {
        var n = db.Database.ExecuteSqlInterpolated($"""
            UPDATE ton_kho SET so_luong_ton = so_luong_ton - {soLuong}, ngay_cap_nhat = NOW()
            WHERE ma_cua_hang = {maCuaHang} AND ma_san_pham = {maSanPham} AND so_luong_ton >= {soLuong}
            """);
        if (n > 0)
            db.Database.ExecuteSqlInterpolated($"""
                UPDATE san_pham SET so_luong = so_luong - {soLuong} WHERE ma_san_pham = {maSanPham}
                """);
        return n > 0;
    }

    /// <summary>Cộng lại tồn kho (khi hủy đơn hoặc nhận hàng nhập). Tạo dòng ton_kho nếu sản phẩm chưa từng có tồn ở cửa hàng.</summary>
    public static void CongTonKho(AppDbContext db, int maCuaHang, int maSanPham, int soLuong)
    {
        db.Database.ExecuteSqlInterpolated($"""
            INSERT INTO ton_kho (ma_cua_hang, ma_san_pham, so_luong_ton, ngay_cap_nhat)
            VALUES ({maCuaHang}, {maSanPham}, {soLuong}, NOW())
            ON DUPLICATE KEY UPDATE so_luong_ton = so_luong_ton + {soLuong}, ngay_cap_nhat = NOW()
            """);
        db.Database.ExecuteSqlInterpolated($"""
            UPDATE san_pham SET so_luong = so_luong + {soLuong} WHERE ma_san_pham = {maSanPham}
            """);
    }

    // ---------- Đặt hàng ----------
    /// <summary>
    /// Đặt hàng online từ giỏ hàng: tạo don_hang + chi_tiet + dia_chi_nguoi_nhan + thanh_toan,
    /// trừ tồn kho của cửa hàng đang chọn. Trả về đơn hàng hoặc thông báo lỗi (không gì được ghi).
    /// </summary>
    public static async Task<(DonHang? Don, string Loi)> DatHangOnline(
        AppDbContext db, GioHangService gioHang, string tenNguoiNhan, string soDienThoai,
        string diaChi, string phuongThuc, string? ghiChu, int? maNguoiDung,
        decimal soTienGiam = 0, string? maGiamGia = null)
    {
        var items = gioHang.ChiTiet(db);
        if (items.Count == 0) return (null, "Giỏ hàng trống.");

        // Chỉ còn 2 phương thức: COD và chuyển khoản ngân hàng
        if (phuongThuc != PhuongThucThanhToan.Cod && phuongThuc != PhuongThucThanhToan.ChuyenKhoan)
            return (null, "Phương thức thanh toán không hợp lệ.");

        // Sản phẩm ngừng bán trong lúc nằm trong giỏ?
        var spNgung = items.FirstOrDefault(x => x.SanPham.TrangThai != TrangThaiSanPham.DangBan);
        if (spNgung.SanPham != null) return (null, $"'{spNgung.SanPham.TenSanPham}' vừa ngừng bán, vui lòng xóa khỏi giỏ hàng.");

        var tong = gioHang.TinhTong(db);
        var maCuaHang = gioHang.CuaHangDangChon();

        await using var tx = await db.Database.BeginTransactionAsync();

        // Trừ tồn kho từng sản phẩm (có kiểm tra đủ hàng bằng UPDATE có điều kiện)
        foreach (var (item, sp, _) in items)
        {
            if (!TruTonKho(db, maCuaHang, item.MaSanPham, item.SoLuong))
            {
                await tx.RollbackAsync();
                var ton = await db.TonKhos.FirstOrDefaultAsync(t => t.MaCuaHang == maCuaHang && t.MaSanPham == item.MaSanPham);
                return (null, $"'{sp.TenSanPham}' chỉ còn {ton?.SoLuongTon ?? 0} {sp.DonViTinh}, không đủ số lượng bạn yêu cầu.");
            }
        }

        var don = new DonHang
        {
            MaNguoiDung = maNguoiDung,
            MaCuaHang = maCuaHang,
            NgayDat = DateTime.Now,
            TongTien = Math.Max(0, tong.TongCong - soTienGiam),
            TrangThai = TrangThaiDonHang.ChoXuLy,
            GhiChu = TaoGhiChuDon(ghiChu, maGiamGia, soTienGiam)
        };
        db.DonHangs.Add(don);
        await db.SaveChangesAsync();   // có ma_don_hang

        foreach (var (item, sp, _) in items)
            db.ChiTietDonHangs.Add(new ChiTietDonHang { MaDonHang = don.MaDonHang, MaSanPham = item.MaSanPham, SoLuong = item.SoLuong, DonGia = sp.GiaBan });

        db.DiaChiNguoiNhans.Add(new DiaChiNguoiNhan
        {
            MaDonHang = don.MaDonHang,
            TenNguoiNhan = tenNguoiNhan,
            SoDienThoai = soDienThoai,
            DiaChi = diaChi
        });

        db.ThanhToans.Add(new ThanhToan
        {
            MaDonHang = don.MaDonHang,
            PhuongThuc = phuongThuc,
            MaGiaoDich = "TT" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
            TrangThai = TrangThaiThanhToan.ChoXacNhan,
            NgayThanhToan = DateTime.Now,
            GhiChu = phuongThuc == PhuongThucThanhToan.Cod ? "Thu tiền khi giao hàng" : "Chờ chuyển khoản"
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        gioHang.XoaHet();
        return (don, "");
    }

    /// <summary>Ghi chú đơn = ghi chú khách + mã giảm giá (nếu có) để lưu vết khuyến mãi.</summary>
    private static string? TaoGhiChuDon(string? ghiChu, string? maGiamGia, decimal soTienGiam)
    {
        var goc = (ghiChu ?? string.Empty).Trim();
        if (soTienGiam > 0 && !string.IsNullOrWhiteSpace(maGiamGia))
        {
            var ma = $"Mã giảm giá {MaGiamGiaService.GhiChu(maGiamGia, soTienGiam)}";
            goc = goc.Length == 0 ? ma : $"{goc} | {ma}";
        }
        return goc.Length == 0 ? null : goc;
    }

    /// <summary>Bán tại quầy (khách vãng lai): tạo đơn hoàn tất + thanh toán thành công ngay lập tức.</summary>
    public static async Task<(DonHang? Don, string Loi)> BanTaiQuay(
        AppDbContext db, int maCuaHang, List<(int MaSanPham, int SoLuong)> mons, int maNhanVien)
    {
        // Gộp dòng trùng sản phẩm, bỏ dòng không hợp lệ để tránh lỗi khóa chính / truy vấn rỗng
        mons = (mons ?? new()).Where(m => m.MaSanPham > 0 && m.SoLuong > 0)
            .GroupBy(m => m.MaSanPham)
            .Select(g => (MaSanPham: g.Key, SoLuong: g.Sum(x => x.SoLuong)))
            .ToList();
        if (mons.Count == 0) return (null, "Chưa chọn sản phẩm nào.");

        var ids = mons.Select(m => m.MaSanPham).ToList();
        var sps = await db.SanPhams.Where(p => ids.Contains(p.MaSanPham)).ToListAsync();
        var thieu = ids.FirstOrDefault(id => sps.All(p => p.MaSanPham != id));
        if (thieu != 0) return (null, $"Sản phẩm #{thieu} không tồn tại.");
        var ngungBan = sps.FirstOrDefault(p => p.TrangThai != TrangThaiSanPham.DangBan);
        if (ngungBan != null) return (null, $"'{ngungBan.TenSanPham}' đã ngừng bán.");
        var tienHang = mons.Sum(m => sps.First(p => p.MaSanPham == m.MaSanPham).GiaBan * m.SoLuong);

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var (maSp, soLuong) in mons)
            if (!TruTonKho(db, maCuaHang, maSp, soLuong))
            {
                await tx.RollbackAsync();
                var sp = sps.First(p => p.MaSanPham == maSp);
                return (null, $"'{sp.TenSanPham}' không đủ tồn kho tại cửa hàng.");
            }

        var don = new DonHang
        {
            MaNguoiDung = null,                    // khách vãng lai
            MaCuaHang = maCuaHang,
            NgayDat = DateTime.Now,
            TongTien = tienHang,                   // mua tại quầy không có phí giao hàng
            TrangThai = TrangThaiDonHang.DaGiao,
            GhiChu = "Bán tại quầy"
        };
        db.DonHangs.Add(don);
        await db.SaveChangesAsync();

        foreach (var (maSp, soLuong) in mons)
            db.ChiTietDonHangs.Add(new ChiTietDonHang { MaDonHang = don.MaDonHang, MaSanPham = maSp, SoLuong = soLuong, DonGia = sps.First(p => p.MaSanPham == maSp).GiaBan });

        db.DiaChiNguoiNhans.Add(new DiaChiNguoiNhan { MaDonHang = don.MaDonHang, TenNguoiNhan = "Khách vãng lai", SoDienThoai = "", DiaChi = "Mua tại quầy" });

        db.ThanhToans.Add(new ThanhToan
        {
            MaDonHang = don.MaDonHang,
            MaNguoiXacNhan = maNhanVien,
            PhuongThuc = PhuongThucThanhToan.Cod,
            MaGiaoDich = "POS" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
            TrangThai = TrangThaiThanhToan.ThanhCong,
            NgayThanhToan = DateTime.Now,
            NgayXacNhan = DateTime.Now,
            GhiChu = "Thu tiền tại quầy"
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (don, "");
    }

    // ---------- Trạng thái ----------
    /// <summary>Chuyển trạng thái đơn hàng theo luồng cho phép. Trả về chuỗi lỗi nếu không hợp lệ.</summary>
    public static async Task<string> DoiTrangThai(AppDbContext db, int maDonHang, string trangThaiMoi, int? maNguoiXacNhan = null)
    {
        var don = await db.DonHangs.Include(d => d.ThanhToan).FirstOrDefaultAsync(d => d.MaDonHang == maDonHang);
        if (don == null) return "Không tìm thấy đơn hàng.";
        if (!TrangThaiDonHang.BuocTiepTheo.TryGetValue(don.TrangThai, out var duocPhep) || !duocPhep.Contains(trangThaiMoi))
            return $"Không thể chuyển từ '{don.TrangThai}' sang '{trangThaiMoi}'.";

        if (trangThaiMoi == TrangThaiDonHang.DaHuy) return await HuyDon(db, don);

        don.TrangThai = trangThaiMoi;
        // Giao xong mà là COD chưa thu tiền → thu tiền luôn
        if (trangThaiMoi == TrangThaiDonHang.DaGiao && don.ThanhToan != null
            && don.ThanhToan.PhuongThuc == PhuongThucThanhToan.Cod
            && don.ThanhToan.TrangThai == TrangThaiThanhToan.ChoXacNhan)
        {
            don.ThanhToan.TrangThai = TrangThaiThanhToan.ThanhCong;
            don.ThanhToan.NgayXacNhan = DateTime.Now;
            don.ThanhToan.MaNguoiXacNhan = maNguoiXacNhan;
            don.ThanhToan.GhiChu = "Đã thu tiền mặt khi giao";
        }
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Xác nhận đã nhận tiền (COD khi giao / chuyển khoản / ví điện tử).</summary>
    public static async Task<string> XacNhanThanhToan(AppDbContext db, int maDonHang, int maNguoiXacNhan)
    {
        var don = await db.DonHangs.Include(d => d.ThanhToan).FirstOrDefaultAsync(d => d.MaDonHang == maDonHang);
        if (don == null) return "Không tìm thấy đơn hàng.";
        var tt = don.ThanhToan;
        if (tt == null) return "Đơn hàng chưa có thông tin thanh toán.";
        if (tt.TrangThai != TrangThaiThanhToan.ChoXacNhan) return $"Thanh toán đang ở trạng thái '{tt.TrangThai}', không thể xác nhận.";

        // COD chỉ thu tiền khi đơn đang giao; tránh nhảy thẳng từ "chờ xử lý" sang "đã giao"
        if (tt.PhuongThuc == PhuongThucThanhToan.Cod && don.TrangThai != TrangThaiDonHang.DangGiao)
            return "Chỉ xác nhận thu tiền COD khi đơn đang ở trạng thái “Đang giao”.";

        tt.TrangThai = TrangThaiThanhToan.ThanhCong;
        tt.NgayXacNhan = DateTime.Now;
        tt.MaNguoiXacNhan = maNguoiXacNhan;
        tt.GhiChu = PhuongThucThanhToan.Ten(tt.PhuongThuc) + " — đã nhận tiền";

        if (tt.PhuongThuc == PhuongThucThanhToan.Cod)
            don.TrangThai = TrangThaiDonHang.DaGiao;                       // COD: nhận tiền = giao xong
        else if (don.TrangThai == TrangThaiDonHang.ChoXuLy)
            don.TrangThai = TrangThaiDonHang.DaXacNhan;                    // online: đã xác nhận → chuẩn bị giao

        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Ký nhận đã giao hàng (chuyển khoản / ví đã thu trước).</summary>
    public static async Task<string> XacNhanGiao(AppDbContext db, int maDonHang)
        => await DoiTrangThai(db, maDonHang, TrangThaiDonHang.DaGiao);

    /// <summary>Hủy đơn: hoàn tồn kho; đơn chưa thu tiền → thanh toán thất bại. Đơn đã thu tiền không hủy tự động.</summary>
    private static async Task<string> HuyDon(AppDbContext db, DonHang don)
    {
        if (don.ThanhToan?.TrangThai == TrangThaiThanhToan.ThanhCong)
            return $"Đơn hàng #{don.MaDonHang} đã được thu tiền nên không thể hủy tự động. Vui lòng liên hệ quản trị viên để được hoàn tiền.";

        var chiTiets = await db.ChiTietDonHangs.Where(c => c.MaDonHang == don.MaDonHang).ToListAsync();
        foreach (var ct in chiTiets)
            CongTonKho(db, don.MaCuaHang, ct.MaSanPham, ct.SoLuong);

        don.TrangThai = TrangThaiDonHang.DaHuy;
        if (don.ThanhToan != null)
        {
            if (don.ThanhToan.TrangThai == TrangThaiThanhToan.ChoXacNhan)
                don.ThanhToan.TrangThai = TrangThaiThanhToan.ThatBai;
            don.ThanhToan.GhiChu = (don.ThanhToan.GhiChu + " | Đơn bị hủy").Trim(' ', '|');
        }
        await db.SaveChangesAsync();
        return "";
    }
}
