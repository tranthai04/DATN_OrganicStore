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
        return phieu;
    }

    /// <summary>Nhà cung cấp xác nhận xuất hàng (điền so_luong_xuat từng dòng).</summary>
    public static async Task<string> NhaCungCapXacNhanXuat(AppDbContext db, int maPhieu, int maNhaCungCap,
        Dictionary<int, int> soLuongXuat)
    {
        var phieu = await db.phieu_nhap_khos.Include(p => p.chi_tiets).ThenInclude(c => c.san_pham).FirstOrDefaultAsync(p => p.ma_phieu_nhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.ma_nha_cung_cap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{Organic.Helpers.HienThi.TenTrangThaiPhieuNhap(phieu.trang_thai)}', không thể xác nhận.";

        foreach (var ct in phieu.chi_tiets)
        {
            var xuat = soLuongXuat.GetValueOrDefault(ct.ma_san_pham, ct.so_luong_yeu_cau);
            if (xuat < 0 || xuat > ct.so_luong_yeu_cau) return $"Số lượng xuất của '{ct.san_pham?.ten_san_pham}' phải từ 0 đến {ct.so_luong_yeu_cau}.";
            ct.so_luong_xuat = xuat;
        }
        phieu.trang_thai = TrangThaiPhieuNhap.DaXacNhan;
        phieu.ngay_xac_nhan_xuat = DateTime.Now;
        phieu.tong_tien = phieu.chi_tiets.Sum(c => (c.so_luong_xuat ?? 0) * c.don_gia_nhap);
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Nhà cung cấp từ chối phiếu.</summary>
    public static async Task<string> NhaCungCapTuChoi(AppDbContext db, int maPhieu, int maNhaCungCap, string lyDo)
    {
        var phieu = await db.phieu_nhap_khos.FirstOrDefaultAsync(p => p.ma_phieu_nhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.ma_nha_cung_cap != maNhaCungCap) return "Phiếu này không phải của nhà cung cấp bạn.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{phieu.trang_thai}'.";
        phieu.trang_thai = TrangThaiPhieuNhap.BiTuChoi;
        phieu.ghi_chu = (phieu.ghi_chu + " | NCC từ chối: " + lyDo).Trim(' ', '|');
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
        var phieu = await db.phieu_nhap_khos.Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .FirstOrDefaultAsync(p => p.ma_phieu_nhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.DaXacNhan) return $"Phiếu đang ở trạng thái '{phieu.trang_thai}', chưa thể nhập hàng.";

        // Kiểm tra toàn bộ trước khi cộng tồn kho (tránh cộng một phần rồi báo lỗi)
        var toiDa = phieu.chi_tiets.ToDictionary(c => c.ma_san_pham, c => c.so_luong_xuat ?? c.so_luong_yeu_cau);
        foreach (var ct in phieu.chi_tiets)
        {
            var nhap = soLuongThucNhan.GetValueOrDefault(ct.ma_san_pham, toiDa[ct.ma_san_pham]);
            if (nhap < 0) return "Số lượng nhận không thể âm.";
            if (nhap > toiDa[ct.ma_san_pham])
                return $"Số lượng thực nhận của '{ct.san_pham?.ten_san_pham}' không được vượt số lượng nhà cung cấp đã xuất ({toiDa[ct.ma_san_pham]}).";
        }

        foreach (var ct in phieu.chi_tiets)
        {
            var nhap = soLuongThucNhan.GetValueOrDefault(ct.ma_san_pham, toiDa[ct.ma_san_pham]);
            ct.so_luong_thuc_nhan = nhap;
            if (nhap > 0) DonHangService.CongTonKho(db, phieu.ma_cua_hang, ct.ma_san_pham, nhap);
        }
        phieu.trang_thai = TrangThaiPhieuNhap.HoanThanh;
        phieu.ngay_xac_nhan_nhap = DateTime.Now;
        phieu.ma_nhan_vien_kho = maNhanVienKho;
        phieu.tong_tien = phieu.chi_tiets.Sum(c => (c.so_luong_thuc_nhan ?? 0) * c.don_gia_nhap);
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Hủy phiếu (người tạo, khi chưa được xác nhận xuất).</summary>
    public static async Task<string> Huy(AppDbContext db, int maPhieu, int maNhanVien)
    {
        var phieu = await db.phieu_nhap_khos.FirstOrDefaultAsync(p => p.ma_phieu_nhap == maPhieu);
        if (phieu == null) return "Không tìm thấy phiếu nhập.";
        if (phieu.trang_thai != TrangThaiPhieuNhap.ChoDuyet) return $"Phiếu đang ở trạng thái '{phieu.trang_thai}'.";
        phieu.trang_thai = TrangThaiPhieuNhap.DaHuy;
        await db.SaveChangesAsync();
        return "";
    }
}
