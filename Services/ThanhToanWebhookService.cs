using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>
/// Xác nhận thanh toán chuyển khoản khi webhook ngân hàng (SePay/Casso) báo có tiền vào.
/// Chỉ xác nhận khi đúng mã đơn, đúng số tiền và đơn chưa bị hủy.
/// </summary>
public static class ThanhToanWebhookService
{
    public static async Task<(bool Ok, string ThongBao)> XacNhanChuyenKhoan(
        AppDbContext db, int maDonHang, decimal soTien, string maGiaoDich, string nguon)
    {
        var don = await db.don_hangs
            .Include(d => d.thanh_toan)
            .FirstOrDefaultAsync(d => d.ma_don_hang == maDonHang);

        if (don == null)
            return (false, $"Không tìm thấy đơn hàng {HienThi.MaDonHang(maDonHang)}.");

        var tt = don.thanh_toan;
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

        tt.trang_thai = TrangThaiThanhToan.ThanhCong;
        tt.ngay_xac_nhan = DateTime.Now;
        tt.ma_giao_dich = maGiaoDich;
        tt.ghi_chu = $"{nguon} — đã nhận tiền";

        // Đơn online vừa thanh toán xong → chuyển sang "Đã xác nhận" để cửa hàng chuẩn bị hàng
        if (don.trang_thai == TrangThaiDonHang.ChoXuLy)
            don.trang_thai = TrangThaiDonHang.DaXacNhan;

        await db.SaveChangesAsync();
        return (true, $"Đã xác nhận thanh toán đơn {HienThi.MaDonHang(maDonHang)}.");
    }
}
