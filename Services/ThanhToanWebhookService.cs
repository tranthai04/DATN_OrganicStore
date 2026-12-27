using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>
/// Xác nhận thanh toán chuyển khoản khi webhook ngân hàng (SePay/Casso) báo có tiền vào.
/// Chỉ xác nhận khi đúng mã đơn, đúng số tiền và đơn chưa bị hủy.
/// Khóa dòng đơn hàng + cập nhật có điều kiện trong giao dịch để gọi lặp/đồng thời không ghi nhận trùng.
/// </summary>
public static class ThanhToanWebhookService
{
    public static async Task<(bool Ok, string ThongBao)> XacNhanChuyenKhoan(
        AppDbContext db, int maDonHang, decimal soTien, string maGiaoDich, string nguon)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var don = await DonHangService.KhoaDonAsync(db, maDonHang);
        if (don == null)
            return (false, $"Không tìm thấy đơn hàng {HienThi.MaDonHang(maDonHang)}.");

        var tt = await db.thanh_toans.AsNoTracking()
            .FirstOrDefaultAsync(t => t.ma_don_hang == maDonHang);
        if (tt == null)
            return (false, $"Đơn hàng {HienThi.MaDonHang(maDonHang)} chưa có thông tin thanh toán.");

        if (don.trang_thai == TrangThaiDonHang.DaHuy)
            return (false, $"Đơn hàng {HienThi.MaDonHang(maDonHang)} đã hủy.");

        if (tt.phuong_thuc != PhuongThucThanhToan.ChuyenKhoan)
            return (false, $"Đơn hàng {HienThi.MaDonHang(maDonHang)} không phải chuyển khoản ngân hàng.");

        // Webhook có thể được gọi lại nhiều lần → không cộng nhận trùng
        if (tt.trang_thai == TrangThaiThanhToan.ThanhCong)
            return (true, $"Đơn hàng {HienThi.MaDonHang(maDonHang)} đã được xác nhận trước đó.");

        if (tt.trang_thai != TrangThaiThanhToan.ChoXacNhan)
            return (false, $"Thanh toán đơn {HienThi.MaDonHang(maDonHang)} đang ở trạng thái '{tt.trang_thai}'.");

        if (soTien < don.tong_tien)
            return (false, $"Số tiền nhận {soTien:N0}₫ chưa đủ {don.tong_tien:N0}₫ của đơn {HienThi.MaDonHang(maDonHang)}.");

        var bayGio = DateTime.Now;
        var ghiChu = $"{nguon} — đã nhận tiền";
        if (ghiChu.Length > 255) ghiChu = ghiChu[..255];
        var soTt = await db.thanh_toans
            .Where(t => t.ma_don_hang == maDonHang && t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.trang_thai, TrangThaiThanhToan.ThanhCong)
                .SetProperty(t => t.ngay_xac_nhan, bayGio)
                .SetProperty(t => t.ma_giao_dich, maGiaoDich)
                .SetProperty(t => t.ghi_chu, ghiChu));
        if (soTt == 0)
            return (false, $"Thanh toán đơn {HienThi.MaDonHang(maDonHang)} vừa được cập nhật bởi thao tác khác, vui lòng thử lại.");

        // Đơn online vừa thanh toán xong → chuyển sang "Đã xác nhận" để cửa hàng chuẩn bị hàng
        if (don.trang_thai == TrangThaiDonHang.ChoXuLy)
            await db.don_hangs
                .Where(d => d.ma_don_hang == maDonHang && d.trang_thai == TrangThaiDonHang.ChoXuLy)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.trang_thai, TrangThaiDonHang.DaXacNhan));

        await tx.CommitAsync();
        return (true, $"Đã xác nhận thanh toán đơn {HienThi.MaDonHang(maDonHang)}.");
    }
}
