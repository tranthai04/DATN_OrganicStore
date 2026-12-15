using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;

namespace Organic.Services;

/// <summary>
/// Nghiệp vụ phiếu nhập kho theo luồng ERD:
///   cửa hàng tạo (cho_duyet) → nhà cung cấp xác nhận xuất (da_xac_nhan, có so_luong_xuat)
///   → nhân viên kho xác nhận nhập (hoan_thanh, có so_luong_thuc_nhan) → tồn kho tăng.
/// </summary>
public static class PhieuNhapService
{
    /// <summary>Cửa hàng tạo phiếu nhập mới (trạng thái cho_duyet).</summary>
    public static async Task<PhieuNhapKho> TaoPhieu(AppDbContext db, int maCuaHang, int maNhaCungCap,
        int maNhanVienTao, DateTime? ngayNhanDuKien, string? ghiChu, List<(int MaSanPham, int SoLuong, decimal DonGiaNhap)> items)
    {
        var phieu = new PhieuNhapKho
        {
            MaCuaHang = maCuaHang,
            MaNhaCungCap = maNhaCungCap,
            MaNhanVienTao = maNhanVienTao,
            NgayTao = DateTime.Now,
            NgayNhanDuKien = ngayNhanDuKien,
            TrangThai = TrangThaiPhieuNhap.ChoDuyet,
            GhiChu = ghiChu,
            TongTien = items.Sum(i => i.SoLuong * i.DonGiaNhap)
        };
        db.PhieuNhapKhos.Add(phieu);
        await db.SaveChangesAsync();

        foreach (var (maSp, soLuong, donGia) in items)
            db.ChiTietPhieuNhaps.Add(new ChiTietPhieuNhap
            {
                MaPhieuNhap = phieu.MaPhieuNhap,
                MaSanPham = maSp,
                SoLuongYeuCau = soLuong,
                DonGiaNhap = donGia
            });
        await db.SaveChangesAsync();
        return phieu;
    }

    /// <summary>Nhà cung cấp xác nhận xuất hàng (điền so_luong_xuat từng dòng).</summary>
    public static async Task<string> NhaCungCapXacNhanXuat(AppDbContext db, int maPhieu, int maNhaCungCap,
        Dictionary<int, int> soLuongXuat)
    {
        var phieu = await db.PhieuNhapKhos.Include(p => p.ChiTiets).ThenInclude(c => c.SanPham).FirstOrDefaultAsync(p => p.MaPhieuNhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.MaNhaCungCap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.TrangThai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{Organic.Helpers.HienThi.TenTrangThaiPhieuNhap(phieu.TrangThai)}', không thể xác nhận.";

        foreach (var ct in phieu.ChiTiets)
        {
            var xuat = soLuongXuat.GetValueOrDefault(ct.MaSanPham, ct.SoLuongYeuCau);
            if (xuat < 0 || xuat > ct.SoLuongYeuCau) return $"Số lượng xuất của '{ct.SanPham?.TenSanPham}' phải từ 0 đến {ct.SoLuongYeuCau}.";
            ct.SoLuongXuat = xuat;
        }
        phieu.TrangThai = TrangThaiPhieuNhap.DaXacNhan;
        phieu.NgayXacNhanXuat = DateTime.Now;
        phieu.TongTien = phieu.ChiTiets.Sum(c => (c.SoLuongXuat ?? 0) * c.DonGiaNhap);
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Nhà cung cấp từ chối phiếu.</summary>
    public static async Task<string> NhaCungCapTuChoi(AppDbContext db, int maPhieu, int maNhaCungCap, string lyDo)
    {
        var phieu = await db.PhieuNhapKhos.FirstOrDefaultAsync(p => p.MaPhieuNhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.MaNhaCungCap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.TrangThai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{phieu.TrangThai}'.";
        phieu.TrangThai = TrangThaiPhieuNhap.BiTuChoi;
        phieu.GhiChu = (phieu.GhiChu + " | NCC từ chối: " + lyDo).Trim(' ', '|');
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>
    /// Nhân viên kho xác nhận đã nhận hàng: điền so_luong_thuc_nhan, phiếu hoàn_thành
    /// và tồn kho của cửa hàng + số lượng chung của sản phẩm được cộng lên.
    /// </summary>
    public static async Task<string> KhoXacNhanNhap(AppDbContext db, int maPhieu, int maNhanVienKho,
        Dictionary<int, int> soLuongThucNhan)
    {
        var phieu = await db.PhieuNhapKhos.Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.TrangThai != TrangThaiPhieuNhap.DaXacNhan) return $"Phiếu đang ở trạng thái '{phieu.TrangThai}', chưa thể nhập hàng.";

        // Kiểm tra toàn bộ trước khi cộng tồn kho (tránh cộng một phần rồi báo lỗi)
        var toiDa = phieu.ChiTiets.ToDictionary(c => c.MaSanPham, c => c.SoLuongXuat ?? c.SoLuongYeuCau);
        foreach (var ct in phieu.ChiTiets)
        {
            var nhap = soLuongThucNhan.GetValueOrDefault(ct.MaSanPham, toiDa[ct.MaSanPham]);
            if (nhap < 0) return "Số lượng nhận không thể âm.";
            if (nhap > toiDa[ct.MaSanPham])
                return $"Số lượng thực nhận của '{ct.SanPham?.TenSanPham}' không được vượt số lượng nhà cung cấp đã xuất ({toiDa[ct.MaSanPham]}).";
        }

        foreach (var ct in phieu.ChiTiets)
        {
            var nhap = soLuongThucNhan.GetValueOrDefault(ct.MaSanPham, toiDa[ct.MaSanPham]);
            ct.SoLuongThucNhan = nhap;
            if (nhap > 0) DonHangService.CongTonKho(db, phieu.MaCuaHang, ct.MaSanPham, nhap);
        }
        phieu.TrangThai = TrangThaiPhieuNhap.HoanThanh;
        phieu.NgayXacNhanNhap = DateTime.Now;
        phieu.MaNhanVienKho = maNhanVienKho;
        phieu.TongTien = phieu.ChiTiets.Sum(c => (c.SoLuongThucNhan ?? 0) * c.DonGiaNhap);
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Hủy phiếu (người tạo, khi chưa được xác nhận xuất).</summary>
    public static async Task<string> Huy(AppDbContext db, int maPhieu, int maNhanVien)
    {
        var phieu = await db.PhieuNhapKhos.FirstOrDefaultAsync(p => p.MaPhieuNhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.TrangThai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{phieu.TrangThai}'.";
        phieu.TrangThai = TrangThaiPhieuNhap.DaHuy;
        await db.SaveChangesAsync();
        return "";
    }
}
