using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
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
        decimal soTienGiam = 0, string? maGiamGia = null, bool luuDiaChi = false)
    {
        var laMuaNgay = gioHang.DangMuaNgay();
        var items = gioHang.ChiTietThanhToan(db);
        if (items.Count == 0)
            return (null, laMuaNgay
                ? "Sản phẩm bạn chọn mua ngay không còn bán hoặc đã hết hạn sử dụng."
                : "Giỏ hàng trống.");

        // Chỉ còn 2 phương thức: COD và chuyển khoản ngân hàng
        if (phuongThuc != PhuongThucThanhToan.Cod && phuongThuc != PhuongThucThanhToan.ChuyenKhoan)
            return (null, "Phương thức thanh toán không hợp lệ.");

        // Sản phẩm ngừng bán hoặc đã hết hạn sử dụng trong lúc nằm trong giỏ?
        var spNgung = items.FirstOrDefault(x => x.SanPham.trang_thai != TrangThaiSanPham.DangBan);
        if (spNgung.SanPham != null) return (null, $"'{spNgung.SanPham.ten_san_pham}' vừa ngừng bán, vui lòng xóa khỏi giỏ hàng.");
        var spHetHan = items.FirstOrDefault(x => x.SanPham.da_het_han);
        if (spHetHan.SanPham != null)
            return (null, $"'{spHetHan.SanPham.ten_san_pham}' đã hết hạn sử dụng, không thể đặt hàng. Vui lòng xóa khỏi giỏ hàng.");

        var tong = gioHang.TinhTongThanhToan(db);
        var maCuaHang = gioHang.CuaHangDangChon();

        await using var tx = await db.Database.BeginTransactionAsync();

        // Trừ tồn kho từng sản phẩm (có kiểm tra đủ hàng bằng UPDATE có điều kiện)
        foreach (var (item, sp, _) in items)
        {
            if (!TruTonKho(db, maCuaHang, item.ma_san_pham, item.so_luong))
            {
                await tx.RollbackAsync();
                var ton = await db.ton_khos.FirstOrDefaultAsync(t => t.ma_cua_hang == maCuaHang && t.ma_san_pham == item.ma_san_pham);
                return (null, $"'{sp.ten_san_pham}' chỉ còn {ton?.so_luong_ton ?? 0} {sp.don_vi_tinh}, không đủ số lượng bạn yêu cầu.");
            }
        }

        var don = new DonHang
        {
            ma_nguoi_dung = maNguoiDung,
            ma_cua_hang = maCuaHang,
            ngay_dat = DateTime.Now,
            tong_tien = Math.Max(0, tong.tong_cong - soTienGiam),
            trang_thai = TrangThaiDonHang.ChoXuLy,
            ghi_chu = TaoGhiChuDon(ghiChu, maGiamGia, soTienGiam)
        };
        db.don_hangs.Add(don);
        await db.SaveChangesAsync();   // có ma_don_hang

        foreach (var (item, sp, _) in items)
            db.chi_tiet_don_hangs.Add(new ChiTietDonHang { ma_don_hang = don.ma_don_hang, ma_san_pham = item.ma_san_pham, so_luong = item.so_luong, don_gia = sp.gia_ban });

        db.dia_chi_nguoi_nhans.Add(new DiaChiNguoiNhan
        {
            ma_don_hang = don.ma_don_hang,
            ten_nguoi_nhan = tenNguoiNhan,
            so_dien_thoai = soDienThoai,
            dia_chi = diaChi
        });

        db.thanh_toans.Add(new ThanhToan
        {
            ma_don_hang = don.ma_don_hang,
            phuong_thuc = phuongThuc,
            ma_giao_dich = "TT" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
            trang_thai = TrangThaiThanhToan.ChoXacNhan,
            ngay_thanh_toan = DateTime.Now,
            ghi_chu = phuongThuc == PhuongThucThanhToan.Cod ? "Thu tiền khi giao hàng" : "Chờ chuyển khoản"
        });

        // Lưu số điện thoại + địa chỉ làm mặc định cho lần mua sau, cùng giao dịch với việc tạo đơn
        // để không xảy ra trường hợp đơn đã tạo nhưng thông tin hồ sơ không được cập nhật.
        if (luuDiaChi && maNguoiDung.HasValue)
        {
            var nd = await db.nguoi_dungs.FirstOrDefaultAsync(n => n.ma_nguoi_dung == maNguoiDung.Value);
            if (nd != null)
            {
                nd.so_dien_thoai = soDienThoai;
                nd.dia_chi = diaChi;
                nd.ngay_cap_nhat = DateTime.Now;
            }
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        // Mua ngay: giỏ hàng hiện có giữ nguyên. Thanh toán từ giỏ: chỉ xóa đúng những dòng đã đặt.
        if (!laMuaNgay) gioHang.XoaKhoiGio(items.Select(x => x.Item.ma_san_pham));
        gioHang.XoaChonThanhToan();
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
        if (goc.Length > 500) goc = goc[..500];   // cột don_hang.ghi_chu tối đa 500 ký tự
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
        var sps = await db.san_phams.Where(p => ids.Contains(p.ma_san_pham)).ToListAsync();
        var thieu = ids.FirstOrDefault(id => sps.All(p => p.ma_san_pham != id));
        if (thieu != 0) return (null, $"Sản phẩm {HienThi.MaSanPham(thieu)} không tồn tại.");
        var ngungBan = sps.FirstOrDefault(p => p.trang_thai != TrangThaiSanPham.DangBan);
        if (ngungBan != null) return (null, $"'{ngungBan.ten_san_pham}' đã ngừng bán.");
        var hetHan = sps.FirstOrDefault(p => p.da_het_han);
        if (hetHan != null) return (null, $"'{hetHan.ten_san_pham}' đã hết hạn sử dụng, không thể bán.");
        var tienHang = mons.Sum(m => sps.First(p => p.ma_san_pham == m.MaSanPham).gia_ban * m.SoLuong);

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var (maSp, soLuong) in mons)
            if (!TruTonKho(db, maCuaHang, maSp, soLuong))
            {
                await tx.RollbackAsync();
                var sp = sps.First(p => p.ma_san_pham == maSp);
                return (null, $"'{sp.ten_san_pham}' không đủ tồn kho tại cửa hàng.");
            }

        var don = new DonHang
        {
            ma_nguoi_dung = null,                    // khách vãng lai
            ma_cua_hang = maCuaHang,
            ngay_dat = DateTime.Now,
            tong_tien = tienHang,                   // mua tại quầy không có phí giao hàng
            trang_thai = TrangThaiDonHang.DaGiao,
            ghi_chu = "Bán tại quầy"
        };
        db.don_hangs.Add(don);
        await db.SaveChangesAsync();

        foreach (var (maSp, soLuong) in mons)
            db.chi_tiet_don_hangs.Add(new ChiTietDonHang { ma_don_hang = don.ma_don_hang, ma_san_pham = maSp, so_luong = soLuong, don_gia = sps.First(p => p.ma_san_pham == maSp).gia_ban });

        db.dia_chi_nguoi_nhans.Add(new DiaChiNguoiNhan { ma_don_hang = don.ma_don_hang, ten_nguoi_nhan = "Khách vãng lai", so_dien_thoai = "", dia_chi = "Mua tại quầy" });

        db.thanh_toans.Add(new ThanhToan
        {
            ma_don_hang = don.ma_don_hang,
            ma_nguoi_xac_nhan = maNhanVien,
            phuong_thuc = PhuongThucThanhToan.Cod,
            ma_giao_dich = "POS" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
            trang_thai = TrangThaiThanhToan.ThanhCong,
            ngay_thanh_toan = DateTime.Now,
            ngay_xac_nhan = DateTime.Now,
            ghi_chu = "Thu tiền tại quầy"
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (don, "");
    }

    // ---------- Trạng thái ----------
    private const string LoiCapNhatDongThoi = "Đơn hàng vừa được cập nhật bởi thao tác khác, vui lòng tải lại trang.";

    /// <summary>
    /// Khóa dòng đơn hàng trong giao dịch hiện tại (SELECT ... FOR UPDATE) và trả về bản mới nhất (không theo dõi thay đổi).
    /// Dùng chung cho đổi trạng thái / hủy đơn / xác nhận thanh toán / webhook để các thao tác trên cùng đơn không chạy chồng nhau.
    /// </summary>
    internal static async Task<DonHang?> KhoaDonAsync(AppDbContext db, int maDonHang)
    {
        var ds = await db.don_hangs
            .FromSql($"SELECT * FROM don_hang WHERE ma_don_hang = {maDonHang} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();
        return ds.FirstOrDefault();
    }

    /// <summary>Chuyển trạng thái đơn hàng theo luồng cho phép. Trả về chuỗi lỗi nếu không hợp lệ.</summary>
    public static async Task<string> DoiTrangThai(AppDbContext db, int maDonHang, string trangThaiMoi, int? maNguoiXacNhan = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var don = await KhoaDonAsync(db, maDonHang);
        if (don == null) return "Không tìm thấy đơn hàng.";
        if (!TrangThaiDonHang.BuocTiepTheo.TryGetValue(don.trang_thai, out var duocPhep) || !duocPhep.Contains(trangThaiMoi))
            return $"Không thể chuyển từ '{don.trang_thai}' sang '{trangThaiMoi}'.";

        var tt = await db.thanh_toans.AsNoTracking().FirstOrDefaultAsync(t => t.ma_don_hang == maDonHang);

        if (trangThaiMoi == TrangThaiDonHang.DaHuy)
        {
            var loi = await HuyDonTrongGiaoDichAsync(db, don, tt);
            if (loi.Length > 0) return loi;
            await tx.CommitAsync();
            return "";
        }

        var soDon = await db.don_hangs
            .Where(d => d.ma_don_hang == maDonHang && d.trang_thai == don.trang_thai)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.trang_thai, trangThaiMoi));
        if (soDon == 0) return LoiCapNhatDongThoi;

        // Giao xong mà là COD chưa thu tiền → thu tiền luôn
        if (trangThaiMoi == TrangThaiDonHang.DaGiao && tt != null
            && tt.phuong_thuc == PhuongThucThanhToan.Cod
            && tt.trang_thai == TrangThaiThanhToan.ChoXacNhan)
        {
            var bayGio = DateTime.Now;
            var soTt = await db.thanh_toans
                .Where(t => t.ma_don_hang == maDonHang && t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.trang_thai, TrangThaiThanhToan.ThanhCong)
                    .SetProperty(t => t.ngay_xac_nhan, bayGio)
                    .SetProperty(t => t.ma_nguoi_xac_nhan, maNguoiXacNhan)
                    .SetProperty(t => t.ghi_chu, "Đã thu tiền mặt khi giao"));
            if (soTt == 0) return LoiCapNhatDongThoi;
        }

        await tx.CommitAsync();
        return "";
    }

    /// <summary>Xác nhận đã nhận tiền (COD khi giao / chuyển khoản; giữ nhánh ví điện tử cũ để đọc dữ liệu lịch sử).</summary>
    public static async Task<string> XacNhanThanhToan(AppDbContext db, int maDonHang, int maNguoiXacNhan)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var don = await KhoaDonAsync(db, maDonHang);
        if (don == null) return "Không tìm thấy đơn hàng.";
        var tt = await db.thanh_toans.AsNoTracking().FirstOrDefaultAsync(t => t.ma_don_hang == maDonHang);
        if (tt == null) return "Đơn hàng chưa có thông tin thanh toán.";
        if (tt.trang_thai != TrangThaiThanhToan.ChoXacNhan) return $"Thanh toán đang ở trạng thái '{tt.trang_thai}', không thể xác nhận.";

        // COD chỉ thu tiền khi đơn đang giao; tránh nhảy thẳng từ "chờ xử lý" sang "đã giao"
        if (tt.phuong_thuc == PhuongThucThanhToan.Cod && don.trang_thai != TrangThaiDonHang.DangGiao)
            return "Chỉ xác nhận thu tiền COD khi đơn đang ở trạng thái “Đang giao”.";

        var bayGio = DateTime.Now;
        var ghiChu = PhuongThucThanhToan.Ten(tt.phuong_thuc) + " — đã nhận tiền";
        if (ghiChu.Length > 255) ghiChu = ghiChu[..255];
        var soTt = await db.thanh_toans
            .Where(t => t.ma_don_hang == maDonHang && t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.trang_thai, TrangThaiThanhToan.ThanhCong)
                .SetProperty(t => t.ngay_xac_nhan, bayGio)
                .SetProperty(t => t.ma_nguoi_xac_nhan, maNguoiXacNhan)
                .SetProperty(t => t.ghi_chu, ghiChu));
        if (soTt == 0) return LoiCapNhatDongThoi;

        string? trangThaiMoi = tt.phuong_thuc == PhuongThucThanhToan.Cod
            ? TrangThaiDonHang.DaGiao                                          // COD: nhận tiền = giao xong
            : don.trang_thai == TrangThaiDonHang.ChoXuLy ? TrangThaiDonHang.DaXacNhan : null; // online: đã xác nhận → chuẩn bị giao
        if (trangThaiMoi != null)
        {
            var soDon = await db.don_hangs
                .Where(d => d.ma_don_hang == maDonHang && d.trang_thai == don.trang_thai)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.trang_thai, trangThaiMoi));
            if (soDon == 0) return LoiCapNhatDongThoi;
        }

        await tx.CommitAsync();
        return "";
    }

    /// <summary>Ký nhận đã giao hàng (chuyển khoản / ví đã thu trước).</summary>
    public static async Task<string> XacNhanGiao(AppDbContext db, int maDonHang)
        => await DoiTrangThai(db, maDonHang, TrangThaiDonHang.DaGiao);

    /// <summary>
    /// Hủy đơn trong giao dịch hiện tại (đã khóa dòng đơn): hoàn tồn kho đúng một lần;
    /// đơn chưa thu tiền → thanh toán thất bại. Đơn đã thu tiền không hủy tự động.
    /// </summary>
    private static async Task<string> HuyDonTrongGiaoDichAsync(AppDbContext db, DonHang don, ThanhToan? tt)
    {
        if (tt?.trang_thai == TrangThaiThanhToan.ThanhCong)
            return $"Đơn hàng {HienThi.MaDonHang(don.ma_don_hang)} đã được thu tiền nên không thể hủy tự động. Vui lòng liên hệ quản trị viên để được hoàn tiền.";

        var chiTiets = await db.chi_tiet_don_hangs.AsNoTracking()
            .Where(c => c.ma_don_hang == don.ma_don_hang).ToListAsync();

        var soDon = await db.don_hangs
            .Where(d => d.ma_don_hang == don.ma_don_hang && d.trang_thai == don.trang_thai)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.trang_thai, TrangThaiDonHang.DaHuy));
        if (soDon == 0) return LoiCapNhatDongThoi;

        foreach (var ct in chiTiets)
            CongTonKho(db, don.ma_cua_hang, ct.ma_san_pham, ct.so_luong);

        if (tt != null)
        {
            var ghiChuMoi = ((tt.ghi_chu ?? "") + " | Đơn bị hủy").Trim(' ', '|');
            if (ghiChuMoi.Length > 255) ghiChuMoi = ghiChuMoi[..255];
            if (tt.trang_thai == TrangThaiThanhToan.ChoXacNhan)
            {
                await db.thanh_toans
                    .Where(t => t.ma_don_hang == don.ma_don_hang && t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(t => t.trang_thai, TrangThaiThanhToan.ThatBai)
                        .SetProperty(t => t.ghi_chu, ghiChuMoi));
            }
            else
            {
                await db.thanh_toans
                    .Where(t => t.ma_don_hang == don.ma_don_hang)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.ghi_chu, ghiChuMoi));
            }
        }
        return "";
    }
}
