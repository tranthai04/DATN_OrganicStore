using Microsoft.EntityFrameworkCore;
using Organic.Models;

namespace Organic.Services;

public static class TongQuanDon
{
    public static IQueryable<DonHang> LocDon(this IQueryable<DonHang> dons, string? tim, DateTime? ngay)
    {
        if (ngay.HasValue)
        {
            var tu = ngay.Value.Date;
            dons = dons.Where(d => d.ngay_dat >= tu && d.ngay_dat < tu.AddDays(1));
        }
        if (string.IsNullOrWhiteSpace(tim)) return dons;
        var tuKhoa = tim.Trim();
        int.TryParse(tuKhoa.TrimStart('M', 'm', 'D', 'd', 'H', 'h'), out var ma);
        return dons.Where(d => d.ma_don_hang == ma
            || (d.nguoi_dung != null && d.nguoi_dung.ho_ten.Contains(tuKhoa))
            || (d.dia_chi != null && (d.dia_chi.ten_nguoi_nhan.Contains(tuKhoa) || d.dia_chi.so_dien_thoai.Contains(tuKhoa))));
    }

    public static Task<Dictionary<string, int>> DemTrangThai(this IQueryable<DonHang> dons)
        => dons.GroupBy(d => d.trang_thai)
            .Select(g => new { ma = g.Key, so_don = g.Count() })
            .ToDictionaryAsync(x => x.ma, x => x.so_don);

    public static Task<Dictionary<DateTime, decimal>> DoanhThuTuan(this IQueryable<DonHang> dons)
    {
        var tuNgay = DateTime.Today.AddDays(-6);
        return dons.Where(d => d.ngay_dat >= tuNgay && d.trang_thai != TrangThaiDonHang.DaHuy
                && d.thanh_toan != null && d.thanh_toan.trang_thai == TrangThaiThanhToan.ThanhCong)
            .GroupBy(d => d.ngay_dat.Date)
            .Select(g => new { ngay = g.Key, tien = g.Sum(d => d.tong_tien) })
            .ToDictionaryAsync(x => x.ngay, x => x.tien);
    }
}
