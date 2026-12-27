using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>
/// Nghiệp vụ phiếu nhập kho theo luồng ERD:
///   cửa hàng tạo (cho_duyet) → nhà cung cấp xác nhận xuất (da_xac_nhan, có so_luong_xuat)
///   → nhân viên kho xác nhận nhập (hoan_thanh, có so_luong_thuc_nhan) → tồn kho tăng.
/// Các thao tác đổi trạng thái phiếu đều khóa dòng phiếu trong giao dịch để tránh xử lý trùng khi bấm đồng thời.
/// </summary>
public static class PhieuNhapService
{
    private const string LoiCapNhatDongThoi = "Phiếu nhập vừa được cập nhật bởi thao tác khác, vui lòng tải lại trang.";

    /// <summary>Khóa dòng phiếu nhập trong giao dịch hiện tại (SELECT ... FOR UPDATE) và trả về phiếu (không theo dõi thay đổi).</summary>
    private static async Task<PhieuNhapKho?> KhoaPhieuAsync(AppDbContext db, int maPhieu)
    {
        var ds = await db.phieu_nhap_khos
            .FromSql($"SELECT * FROM phieu_nhap_kho WHERE ma_phieu_nhap = {maPhieu} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync();
        return ds.FirstOrDefault();
    }

    /// <summary>Cửa hàng tạo phiếu nhập mới (trạng thái cho_duyet).</summary>
    public static async Task<PhieuNhapKho> TaoPhieu(AppDbContext db, int maCuaHang, int maNhaCungCap,
        int maNhanVienTao, DateTime? ngayNhanDuKien, string? ghiChu, List<(int MaSanPham, int SoLuong, decimal DonGiaNhap)> items)
    {
        if (ghiChu is { Length: > 500 }) ghiChu = ghiChu[..500];   // cột phieu_nhap_kho.ghi_chu tối đa 500 ký tự

        await using var tx = await db.Database.BeginTransactionAsync();

        var phieu = new PhieuNhapKho
        {
            ma_cua_hang = maCuaHang,
            ma_nha_cung_cap = maNhaCungCap,
            ma_nhan_vien_tao = maNhanVienTao,
            ngay_tao = DateTime.Now,
            ngay_nhan_du_kien = ngayNhanDuKien,
            trang_thai = TrangThaiPhieuNhap.ChoDuyet,
            ghi_chu = ghiChu,
            tong_tien = items.Sum(i => i.SoLuong * i.DonGiaNhap)
        };
        db.phieu_nhap_khos.Add(phieu);
        await db.SaveChangesAsync();

        foreach (var (maSp, soLuong, donGia) in items)
            db.chi_tiet_phieu_nhaps.Add(new ChiTietPhieuNhap
            {
                ma_phieu_nhap = phieu.ma_phieu_nhap,
                ma_san_pham = maSp,
                so_luong_yeu_cau = soLuong,
                don_gia_nhap = donGia
            });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return phieu;
    }

    /// <summary>Nhà cung cấp xác nhận xuất hàng (điền so_luong_xuat từng dòng).</summary>
    public static async Task<string> NhaCungCapXacNhanXuat(AppDbContext db, int maPhieu, int maNhaCungCap,
        Dictionary<int, int> soLuongXuat)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var phieu = await KhoaPhieuAsync(db, maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.ma_nha_cung_cap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet)
            return $"Phiếu đang ở trạng thái '{HienThi.TenTrangThaiPhieuNhap(phieu.trang_thai)}', không thể xác nhận.";

        var chiTiets = await db.chi_tiet_phieu_nhaps.AsNoTracking()
            .Where(c => c.ma_phieu_nhap == maPhieu).ToListAsync();
        if (chiTiets.Count == 0) return "Phiếu nhập không có sản phẩm nào.";
        var maSps = chiTiets.Select(c => c.ma_san_pham).ToList();
        var tenSps = await db.san_phams.AsNoTracking()
            .Where(p => maSps.Contains(p.ma_san_pham))
            .ToDictionaryAsync(p => p.ma_san_pham, p => p.ten_san_pham);

        var dsCapNhat = new List<(int MaSanPham, int SoLuongXuat)>();
        foreach (var ct in chiTiets)
        {
            if (!soLuongXuat.TryGetValue(ct.ma_san_pham, out var xuat))
                return $"Thiếu số lượng xuất cho sản phẩm {HienThi.MaSanPham(ct.ma_san_pham)}.";
            if (xuat < 0 || xuat > ct.so_luong_yeu_cau)
                return $"Số lượng xuất của '{tenSps.GetValueOrDefault(ct.ma_san_pham)}' phải từ 0 đến {ct.so_luong_yeu_cau}.";
            dsCapNhat.Add((ct.ma_san_pham, xuat));
        }

        var tongTien = chiTiets.Sum(c => (decimal)soLuongXuat[c.ma_san_pham] * c.don_gia_nhap);
        var bayGio = DateTime.Now;
        var soPhieu = await db.phieu_nhap_khos
            .Where(p => p.ma_phieu_nhap == maPhieu && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.trang_thai, TrangThaiPhieuNhap.DaXacNhan)
                .SetProperty(p => p.ngay_xac_nhan_xuat, bayGio)
                .SetProperty(p => p.tong_tien, tongTien));
        if (soPhieu == 0) return LoiCapNhatDongThoi;

        foreach (var (maSp, xuat) in dsCapNhat)
        {
            var soDong = await db.chi_tiet_phieu_nhaps
                .Where(c => c.ma_phieu_nhap == maPhieu && c.ma_san_pham == maSp && c.so_luong_xuat == null)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.so_luong_xuat, xuat));
            if (soDong == 0) return LoiCapNhatDongThoi;
        }

        await tx.CommitAsync();
        return "";
    }

    /// <summary>Nhà cung cấp từ chối phiếu.</summary>
    public static async Task<string> NhaCungCapTuChoi(AppDbContext db, int maPhieu, int maNhaCungCap, string lyDo)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var phieu = await KhoaPhieuAsync(db, maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.ma_nha_cung_cap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet)
            return $"Phiếu đang ở trạng thái '{HienThi.TenTrangThaiPhieuNhap(phieu.trang_thai)}', không thể từ chối.";

        var ghiChuMoi = ((phieu.ghi_chu ?? "") + " | NCC từ chối: " + lyDo).Trim(' ', '|');
        if (ghiChuMoi.Length > 500) ghiChuMoi = ghiChuMoi[..500];
        var soPhieu = await db.phieu_nhap_khos
            .Where(p => p.ma_phieu_nhap == maPhieu && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.trang_thai, TrangThaiPhieuNhap.BiTuChoi)
                .SetProperty(p => p.ghi_chu, ghiChuMoi));
        if (soPhieu == 0) return LoiCapNhatDongThoi;

        await tx.CommitAsync();
        return "";
    }

    /// <summary>
    /// Nhân viên kho xác nhận đã nhận hàng: điền so_luong_thuc_nhan, phiếu hoàn_thành
    /// và tồn kho của cửa hàng + số lượng chung của sản phẩm được cộng lên.
    /// </summary>
    public static async Task<string> KhoXacNhanNhap(AppDbContext db, int maPhieu, int maNhanVienKho,
        Dictionary<int, int> soLuongThucNhan, int? maCuaHang = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var phieu = await KhoaPhieuAsync(db, maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (maCuaHang.HasValue && phieu.ma_cua_hang != maCuaHang.Value)
            return "Phiếu này không thuộc cửa hàng của bạn.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.DaXacNhan)
            return $"Phiếu đang ở trạng thái '{HienThi.TenTrangThaiPhieuNhap(phieu.trang_thai)}', chưa thể nhập hàng.";

        var chiTiets = await db.chi_tiet_phieu_nhaps.AsNoTracking()
            .Where(c => c.ma_phieu_nhap == maPhieu).ToListAsync();
        if (chiTiets.Count == 0) return "Phiếu nhập không có sản phẩm nào.";
        var maSps = chiTiets.Select(c => c.ma_san_pham).ToList();
        var tenSps = await db.san_phams.AsNoTracking()
            .Where(p => maSps.Contains(p.ma_san_pham))
            .ToDictionaryAsync(p => p.ma_san_pham, p => p.ten_san_pham);

        // Kiểm tra toàn bộ trước khi cộng tồn kho (tránh cộng một phần rồi báo lỗi)
        var dsNhap = new List<(int MaSanPham, int Nhap)>();
        foreach (var ct in chiTiets)
        {
            var toiDa = ct.so_luong_xuat ?? ct.so_luong_yeu_cau;
            if (!soLuongThucNhan.TryGetValue(ct.ma_san_pham, out var nhap))
                return $"Thiếu số lượng thực nhận cho sản phẩm {HienThi.MaSanPham(ct.ma_san_pham)}.";
            if (nhap < 0) return "Số lượng nhận không thể âm.";
            if (nhap > toiDa)
                return $"Số lượng thực nhận của '{tenSps.GetValueOrDefault(ct.ma_san_pham)}' không được vượt số lượng nhà cung cấp đã xuất ({toiDa}).";
            dsNhap.Add((ct.ma_san_pham, nhap));
        }

        var tongTien = chiTiets.Sum(c => (decimal)soLuongThucNhan[c.ma_san_pham] * c.don_gia_nhap);
        var bayGio = DateTime.Now;
        var soPhieu = await db.phieu_nhap_khos
            .Where(p => p.ma_phieu_nhap == maPhieu && p.trang_thai == TrangThaiPhieuNhap.DaXacNhan)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.trang_thai, TrangThaiPhieuNhap.HoanThanh)
                .SetProperty(p => p.ngay_xac_nhan_nhap, bayGio)
                .SetProperty(p => p.ma_nhan_vien_kho, maNhanVienKho)
                .SetProperty(p => p.tong_tien, tongTien));
        if (soPhieu == 0) return LoiCapNhatDongThoi;

        foreach (var (maSp, nhap) in dsNhap)
        {
            var soDong = await db.chi_tiet_phieu_nhaps
                .Where(c => c.ma_phieu_nhap == maPhieu && c.ma_san_pham == maSp && c.so_luong_thuc_nhan == null)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.so_luong_thuc_nhan, nhap));
            if (soDong == 0) return LoiCapNhatDongThoi;
            if (nhap > 0) DonHangService.CongTonKho(db, phieu.ma_cua_hang, maSp, nhap);
        }

        await tx.CommitAsync();
        return "";
    }

    /// <summary>Hủy phiếu (người tạo, khi chưa được xác nhận xuất).</summary>
    public static async Task<string> Huy(AppDbContext db, int maPhieu, int maNhanVien)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var phieu = await KhoaPhieuAsync(db, maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet)
            return $"Phiếu đang ở trạng thái '{HienThi.TenTrangThaiPhieuNhap(phieu.trang_thai)}', không thể hủy.";

        var soPhieu = await db.phieu_nhap_khos
            .Where(p => p.ma_phieu_nhap == maPhieu && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.trang_thai, TrangThaiPhieuNhap.DaHuy));
        if (soPhieu == 0) return LoiCapNhatDongThoi;

        await tx.CommitAsync();
        return "";
    }
}
