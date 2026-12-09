using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;

namespace Organic.Services;

/// <summary>Nghiệp vụ đánh giá sản phẩm: khách viết/sửa 1 đánh giá mỗi sản phẩm, cửa hàng phản hồi, admin ẩn/hiện.</summary>
public static class DanhGiaService
{
    /// <summary>Khách đã nhận hàng (đơn da_giao) có sản phẩm này chưa? Dùng để chặn đánh giá khi chưa mua.</summary>
    public static async Task<bool> DaMuaSanPham(AppDbContext db, int maNguoiDung, int maSanPham)
    {
        return await db.DonHangs.AnyAsync(d => d.MaNguoiDung == maNguoiDung
            && d.TrangThai == TrangThaiDonHang.DaGiao
            && d.ChiTiets.Any(c => c.MaSanPham == maSanPham));
    }

    /// <summary>Khách hàng đánh giá sản phẩm (1 người dùng - 1 đánh giá mỗi sản phẩm; viết lại là cập nhật).</summary>
    public static async Task<(bool ThanhCong, string ThongBao)> DanhGia(AppDbContext db, int maNguoiDung, int maSanPham, int soSao, string noiDung)
    {
        if (soSao < 1 || soSao > 5) return (false, "Số sao phải từ 1 đến 5.");
        var sp = await db.SanPhams.FirstOrDefaultAsync(p => p.MaSanPham == maSanPham);
        if (sp == null) return (false, "Sản phẩm không tồn tại.");
        noiDung = noiDung.Trim();
        if (noiDung.Length < 5) return (false, "Nội dung đánh giá quá ngắn.");

        var cu = await db.DanhGiaSanPhams.FirstOrDefaultAsync(g => g.MaNguoiDung == maNguoiDung && g.MaSanPham == maSanPham);
        if (cu == null)
        {
            db.DanhGiaSanPhams.Add(new DanhGiaSanPham
            {
                MaNguoiDung = maNguoiDung,
                MaSanPham = maSanPham,
                SoSao = soSao,
                NoiDung = noiDung,
                NgayDanhGia = DateTime.Now,
                TrangThai = TrangThaiDanhGia.HienThi
            });
            await db.SaveChangesAsync();
            return (true, "Cảm ơn bạn đã đánh giá sản phẩm!");
        }
        cu.SoSao = soSao;
        cu.NoiDung = noiDung;
        cu.NgayDanhGia = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật đánh giá của bạn.");
    }

    /// <summary>Cửa hàng trưởng / nhân viên bán hàng / admin phản hồi đánh giá.</summary>
    public static async Task<string> TraLoi(AppDbContext db, int maDanhGia, int maNguoiTraLoi, string phanHoi)
    {
        var dg = await db.DanhGiaSanPhams.FirstOrDefaultAsync(g => g.MaDanhGia == maDanhGia);
        if (dg == null) return "Không tìm thấy đánh giá.";
        phanHoi = phanHoi.Trim();
        if (phanHoi.Length == 0) return "Nội dung phản hồi trống.";
        dg.PhanHoi = phanHoi;
        dg.MaNguoiPhanHoi = maNguoiTraLoi;
        dg.NgayPhanHoi = DateTime.Now;
        await db.SaveChangesAsync();
        return "";
    }

    /// <summary>Khách phản hồi lại đánh giá của mình sau khi cửa hàng đã trả lời.</summary>
    public static async Task<(bool ThanhCong, string ThongBao)> PhanHoiKhach(AppDbContext db, int maDanhGia,
        int maNguoiDung, string noiDung)
    {
        var dg = await db.DanhGiaSanPhams.FirstOrDefaultAsync(g => g.MaDanhGia == maDanhGia);
        if (dg == null) return (false, "Không tìm thấy đánh giá.");
        if (dg.MaNguoiDung != maNguoiDung) return (false, "Bạn chỉ có thể phản hồi đánh giá của chính mình.");
        if (string.IsNullOrWhiteSpace(dg.PhanHoi))
            return (false, "Cửa hàng chưa trả lời đánh giá này nên chưa thể phản hồi.");

        noiDung = noiDung.Trim();
        if (noiDung.Length < 5) return (false, "Nội dung phản hồi quá ngắn.");
        if (noiDung.Length > 1000) return (false, "Nội dung phản hồi quá dài.");

        dg.PhanHoiKhach = noiDung;
        dg.NgayPhanHoiKhach = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, "Đã gửi phản hồi của bạn.");
    }

    /// <summary>Ẩn / hiện đánh giá (admin).</summary>
    public static async Task DoiTrangThai(AppDbContext db, int maDanhGia)
    {
        var dg = await db.DanhGiaSanPhams.FirstOrDefaultAsync(g => g.MaDanhGia == maDanhGia);
        if (dg == null) return;
        dg.TrangThai = dg.TrangThai == TrangThaiDanhGia.HienThi ? TrangThaiDanhGia.An : TrangThaiDanhGia.HienThi;
        await db.SaveChangesAsync();
    }

    /// <summary>Điểm trung bình và số đánh giá hiển thị của sản phẩm.</summary>
    public static async Task<(double TrungBinh, int SoLuong)> ThongKe(AppDbContext db, int maSanPham)
    {
        var q = db.DanhGiaSanPhams.Where(g => g.MaSanPham == maSanPham && g.TrangThai == TrangThaiDanhGia.HienThi);
        var n = await q.CountAsync();
        if (n == 0) return (0, 0);
        return (await q.AverageAsync(g => (double)g.SoSao), n);
    }
}
