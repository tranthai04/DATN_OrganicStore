using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Trang chủ, giới thiệu, blog, liên hệ, hệ thống cửa hàng và chọn cửa hàng.</summary>
public class HomeController : BaseController
{
    private readonly GioHangService _gioHang;

    public HomeController(AppDbContext db, GioHangService gioHang) : base(db)
    {
        _gioHang = gioHang;
    }

    /// <summary>Bài viết blog tĩnh của trang (không nằm trong ERD, chỉ là nội dung hiển thị).</summary>
    public static readonly (int Id, string TieuDe, string Ngay, string ChuyenMuc, string Hinh, string MoTa, string[] NoiDung)[] BaiViets =
    {
        (1, "5 mẹo chọn rau củ sạch tươi ngon cho gia đình", "22/08/2026", "Mẹo hay", "/images/post-thumbnail-1.jpg",
         "Làm sao để phân biệt rau củ sạch và rau củ phun thuốc? Cùng tìm hiểu những mẹo đơn giản khi đi chợ.",
         new[] { "Rau củ sạch thường có màu sắc tự nhiên, không quá bóng bẩy hay xanh đậm bất thường. Khi cầm lên, rau có độ tươi giòn và mùi thơm đặc trưng.",
                 "Nên ưu tiên chọn rau theo mùa, có nguồn gốc rõ ràng, tem truy xuất và chứng nhận VietGAP hoặc hữu cơ.",
                 "Sau khi mua về, hãy ngâm rau với nước muối loãng 10 phút, rửa lại dưới vòi nước chảy rồi bảo quản ngăn mát tủ lạnh.",
                 "Tại Organic, mọi sản phẩm đều được kiểm định chất lượng và có thông tin nguồn gốc nông trại để bạn hoàn toàn yên tâm." }),
        (2, "Thực đơn eat clean một tuần cho người bận rộn", "25/08/2026", "Thực đơn", "/images/post-thumbnail-2.jpg",
         "Gợi ý thực đơn eat clean đơn giản, dễ nấu với nguyên liệu sạch dành cho dân văn phòng.",
         new[] { "Eat clean không có nghĩa là kiêng khem quá mức. Điều quan trọng là chọn thực phẩm nguyên bản, ít chế biến.",
                 "Bữa sáng: yến mạch với sữa chua Hy Lạp và trái cây. Bữa trưa: cá hồi áp chảo, salad rau bina. Bữa tối: ức gà luộc và rau củ hấp.",
                 "Chuẩn bị nguyên liệu vào cuối tuần giúp bạn tiết kiệm thời gian nấu nướng trong những ngày bận rộn." }),
        (3, "Vì sao nên chọn thực phẩm hữu cơ?", "28/08/2026", "Kiến thức", "/images/post-thumbnail-3.jpg",
         "Thực phẩm hữu cơ khác gì so với thực phẩm thông thường? Lợi ích với sức khỏe và môi trường.",
         new[] { "Thực phẩm hữu cơ được sản xuất không sử dụng thuốc trừ sâu hóa học, phân bón tổng hợp hay chất kích thích tăng trưởng.",
                 "Việc tiêu thụ thực phẩm hữu cơ giúp giảm lượng tồn dư hóa chất trong cơ thể và góp phần bảo vệ đất, nguồn nước.",
                 "Dù giá thành cao hơn một chút, đây là khoản đầu tư xứng đáng cho sức khỏe lâu dài của cả gia đình." })
    };

    public async Task<IActionResult> Index()
    {
        var maCh = _gioHang.CuaHangDangChon();

        // Danh mục + số sản phẩm đang bán
        var danhMucs = await Db.DanhMucSanPhams
            .Select(d => new { d.MaDanhMuc, d.TenDanhMuc, SoSp = d.SanPhams.Count(p => p.TrangThai == TrangThaiSanPham.DangBan) })
            .OrderBy(d => d.MaDanhMuc).ToListAsync();

        // Sản phẩm bán chạy theo số lượng đã bán (không tính đơn đã hủy)
        var idBanChay = await Db.ChiTietDonHangs
            .Where(c => c.DonHang.TrangThai != TrangThaiDonHang.DaHuy)
            .GroupBy(c => c.MaSanPham)
            .OrderByDescending(g => g.Sum(x => x.SoLuong))
            .Take(10).Select(g => g.Key).ToListAsync();

        var cards = await SanPhamQueries.TruVan(() => Db.SanPhams, maCh, null, YeuThich());
        ViewBag.DanhMucs = danhMucs;
        ViewBag.BanChay = cards.Where(c => idBanChay.Contains(c.MaSanPham))
                               .OrderBy(c => idBanChay.IndexOf(c.MaSanPham)).Take(10).ToList();
        ViewBag.NoiBat = cards.OrderByDescending(c => c.DiemDanhGia).ThenByDescending(c => c.SoDanhGia).Take(10).ToList();
        ViewBag.MoiVe = cards.OrderByDescending(c => c.MaSanPham).Take(10).ToList();
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }

    public IActionResult GioiThieu() => View();

    public async Task<IActionResult> Blog() => View(await LayBaiVietsAsync());

    public async Task<IActionResult> BaiViet(int id)
    {
        var ds = await LayBaiVietsAsync();
        var bv = Array.Find(ds, x => x.Id == id);
        if (bv.Id == 0) return NotFound();
        return View(bv);
    }

    /// <summary>
    /// Bài viết lấy từ bảng bai_viet (nhân viên bán hàng đăng).
    /// Khi CSDL chưa có bài nào thì dùng nội dung mẫu tĩnh ở trên để trang không bị trống.
    /// </summary>
    private async Task<(int Id, string TieuDe, string Ngay, string ChuyenMuc, string Hinh, string MoTa, string[] NoiDung)[]> LayBaiVietsAsync()
    {
        var rows = await Db.BaiViets
            .Where(x => x.TrangThai == TrangThaiBaiViet.HienThi)
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync();

        if (rows.Count == 0) return BaiViets;

        return rows.Select(x => (
            x.MaBaiViet,
            x.TieuDe,
            x.NgayTao.ToString("dd/MM/yyyy"),
            string.IsNullOrWhiteSpace(x.ChuyenMuc) ? "Tin tức" : x.ChuyenMuc!,
            string.IsNullOrWhiteSpace(x.HinhAnh) ? "/images/post-thumbnail-1.jpg" : x.HinhAnh!,
            x.MoTa ?? "",
            x.NoiDung.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        )).ToArray();
    }

    public IActionResult LienHe() => View();

    /// <summary>Danh sách các cửa hàng của chuỗi — nơi khách chọn cửa hàng gần mình.</summary>
    public async Task<IActionResult> HeThongCuaHang()
    {
        var chs = await Db.CuaHangs
            .Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong)
            .Select(c => new { c.MaCuaHang, c.TenCuaHang, c.DiaChi, c.SoDienThoai, SoSp = c.TonKhos.Count(t => t.SoLuongTon > 0) })
            .ToListAsync();
        return View(chs);
    }

    /// <summary>Chọn cửa hàng (từ ô chọn ở header hoặc trang hệ thống cửa hàng).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChonCuaHang(int maCuaHang, string? troVe)
    {
        var tonTai = await Db.CuaHangs.AnyAsync(c => c.MaCuaHang == maCuaHang && c.TrangThai == TrangThaiCuaHang.HoatDong);
        if (tonTai)
        {
            _gioHang.ChonCuaHang(maCuaHang);
            var (soXoa, soDieuChinh) = _gioHang.DieuChinhGioTheoCuaHang();
            var tb = "Đã chuyển cửa hàng.";
            if (soXoa > 0) tb += $" Đã xóa {soXoa} sản phẩm không còn bán/hết hàng tại cửa hàng này khỏi giỏ.";
            if (soDieuChinh > 0) tb += $" Đã điều chỉnh số lượng {soDieuChinh} sản phẩm theo tồn kho của cửa hàng này.";
            TempData["ThongBao"] = tb;
            TempData["Loai"] = "info";
        }
        return Redirect(Url.IsLocalUrl(troVe) ? troVe! : Url.Action("Index")!);
    }

    /// <summary>Trang lỗi chung (404, 500, ...).</summary>
    [HttpGet]
    public IActionResult Loi(int? statusCode)
    {
        ViewBag.StatusCode = statusCode ?? 500;
        return View(statusCode == 404 ? "Loi404" : "Loi");
    }
}

/// <summary>Truy vấn chung cho thẻ sản phẩm (điểm đánh giá trung bình + tồn kho cửa hàng đang chọn).</summary>
public static class SanPhamQueries
{
    public static async Task<List<SanPhamCard>> TruVan(Func<IQueryable<SanPham>> nguon, int maCuaHang, int? locDanhMuc,
        IReadOnlyCollection<int>? yeuThich = null)
    {
        var q = nguon().Where(p => p.TrangThai == TrangThaiSanPham.DangBan);
        if (locDanhMuc.HasValue) q = q.Where(p => p.MaDanhMuc == locDanhMuc.Value);
        var ds = await q.Select(p => new SanPhamCard
        {
            MaSanPham = p.MaSanPham,
            TenSanPham = p.TenSanPham,
            Hinh = p.HinhAnhs.OrderBy(h => h.MaHinhAnh).Select(h => h.DuongDanHinhAnh).FirstOrDefault() ?? "/images/sample-image.jpg",
            GiaBan = p.GiaBan,
            DonViTinh = p.DonViTinh,
            LaHuuCo = p.LaHuuCo,
            TenDanhMuc = p.DanhMuc.TenDanhMuc,
            DiemDanhGia = p.DanhGias.Where(g => g.TrangThai == TrangThaiDanhGia.HienThi)
                                    .Select(g => (double?)g.SoSao).Average() ?? 0,
            SoDanhGia = p.DanhGias.Count(g => g.TrangThai == TrangThaiDanhGia.HienThi),
            TonKho = p.TonKhos.Where(t => t.MaCuaHang == maCuaHang)
                              .Select(t => (int?)t.SoLuongTon).FirstOrDefault() ?? 0,
            HanSuDung = p.HanSuDung
        }).ToListAsync();

        if (yeuThich != null)
        {
            foreach (var c in ds)
                c.DaYeuThich = yeuThich.Contains(c.MaSanPham);
        }
        return ds;
    }
}
