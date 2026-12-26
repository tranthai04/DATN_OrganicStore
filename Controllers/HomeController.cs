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

    /// <summary>Bài viết blog mẫu — dùng khi bảng bai_viet chưa có dữ liệu.</summary>
    public static readonly List<BaiVietHienThi> BaiViets = new()
    {
        new BaiVietHienThi
        {
            ma_bai_viet = 1,
            tieu_de = "5 mẹo chọn rau củ sạch tươi ngon cho gia đình",
            ngay_dang = "22/08/2026",
            chuyen_muc = "Mẹo hay",
            hinh_anh = new() { "/images/post-thumbnail-1.jpg" },
            mo_ta = "Làm sao để phân biệt rau củ sạch và rau củ phun thuốc? Cùng tìm hiểu những mẹo đơn giản khi đi chợ.",
            noi_dung = new()
            {
                "Rau củ sạch thường có màu sắc tự nhiên, không quá bóng bẩy hay xanh đậm bất thường. Khi cầm lên, rau có độ tươi giòn và mùi thơm đặc trưng.",
                "Nên ưu tiên chọn rau theo mùa, có nguồn gốc rõ ràng, tem truy xuất và chứng nhận VietGAP hoặc hữu cơ.",
                "Sau khi mua về, hãy ngâm rau với nước muối loãng 10 phút, rửa lại dưới vòi nước chảy rồi bảo quản ngăn mát tủ lạnh.",
                "Tại Organic, mọi sản phẩm đều được kiểm định chất lượng và có thông tin nguồn gốc nông trại để bạn hoàn toàn yên tâm."
            }
        },
        new BaiVietHienThi
        {
            ma_bai_viet = 2,
            tieu_de = "Thực đơn eat clean một tuần cho người bận rộn",
            ngay_dang = "25/08/2026",
            chuyen_muc = "Thực đơn",
            hinh_anh = new() { "/images/post-thumbnail-2.jpg" },
            mo_ta = "Gợi ý thực đơn eat clean đơn giản, dễ nấu với nguyên liệu sạch dành cho dân văn phòng.",
            noi_dung = new()
            {
                "Eat clean không có nghĩa là kiêng khem quá mức. Điều quan trọng là chọn thực phẩm nguyên bản, ít chế biến.",
                "Bữa sáng: sữa chua Hy Lạp với trái cây tươi. Bữa trưa: cá hồi áp chảo, salad rau bina. Bữa tối: ức gà luộc và rau củ hấp.",
                "Chuẩn bị nguyên liệu vào cuối tuần giúp bạn tiết kiệm thời gian nấu nướng trong những ngày bận rộn."
            }
        },
        new BaiVietHienThi
        {
            ma_bai_viet = 3,
            tieu_de = "Vì sao nên chọn thực phẩm hữu cơ?",
            ngay_dang = "28/08/2026",
            chuyen_muc = "Kiến thức",
            hinh_anh = new() { "/images/post-thumbnail-3.jpg" },
            mo_ta = "Thực phẩm hữu cơ khác gì so với thực phẩm thông thường? Lợi ích với sức khỏe và môi trường.",
            noi_dung = new()
            {
                "Thực phẩm hữu cơ được sản xuất không sử dụng thuốc trừ sâu hóa học, phân bón tổng hợp hay chất kích thích tăng trưởng.",
                "Việc tiêu thụ thực phẩm hữu cơ giúp giảm lượng tồn dư hóa chất trong cơ thể và góp phần bảo vệ đất, nguồn nước.",
                "Dù giá thành cao hơn một chút, đây là khoản đầu tư xứng đáng cho sức khỏe lâu dài của cả gia đình."
            }
        }
    };

    public async Task<IActionResult> Index()
    {
        var maCh = _gioHang.CuaHangDangChon();
        var homNay = DateTime.Today;

        // Danh mục + số sản phẩm đang bán còn hạn sử dụng
        var danhMucs = await Db.danh_muc_san_phams
            .Select(d => new
            {
                d.ma_danh_muc,
                d.ten_danh_muc,
                so_sp = d.san_phams.Count(p => p.trang_thai == TrangThaiSanPham.DangBan
                                            && (p.han_su_dung == null || p.han_su_dung >= homNay))
            })
            .OrderBy(d => d.ma_danh_muc).ToListAsync();

        // Sản phẩm bán chạy theo số lượng đã bán (không tính đơn đã hủy)
        var idBanChay = await Db.chi_tiet_don_hangs
            .Where(c => c.don_hang.trang_thai != TrangThaiDonHang.DaHuy)
            .GroupBy(c => c.ma_san_pham)
            .OrderByDescending(g => g.Sum(x => x.so_luong))
            .Take(10).Select(g => g.Key).ToListAsync();

        var cards = await SanPhamQueries.TruVan(() => Db.san_phams, maCh, null, YeuThich());
        ViewBag.DanhMucs = danhMucs;
        ViewBag.BanChay = cards.Where(c => idBanChay.Contains(c.ma_san_pham))
                               .OrderBy(c => idBanChay.IndexOf(c.ma_san_pham)).Take(10).ToList();
        ViewBag.NoiBat = cards.OrderByDescending(c => c.diem_danh_gia).ThenByDescending(c => c.so_danh_gia).Take(10).ToList();
        ViewBag.MoiVe = cards.OrderByDescending(c => c.ma_san_pham).Take(10).ToList();
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }

    public IActionResult GioiThieu() => View();

    public async Task<IActionResult> Blog() => View(await LayBaiVietsAsync());

    public async Task<IActionResult> BaiViet(int id)
    {
        var ds = await LayBaiVietsAsync();
        var bv = ds.FirstOrDefault(x => x.ma_bai_viet == id);
        if (bv == null) return NotFound();
        ViewBag.BaiVietKhac = ds.Where(x => x.ma_bai_viet != id).Take(3).ToList();
        return View(bv);
    }

    /// <summary>
    /// Bài viết lấy từ bảng bai_viet (nhân viên bán hàng đăng).
    /// Khi CSDL chưa có bài nào thì dùng nội dung mẫu tĩnh ở trên để trang không bị trống.
    /// </summary>
    private async Task<List<BaiVietHienThi>> LayBaiVietsAsync()
    {
        var rows = await Db.bai_viets
            .Include(x => x.nguoi_dung)
            .Where(x => x.trang_thai == TrangThaiBaiViet.HienThi)
            .OrderByDescending(x => x.ngay_tao)
            .ToListAsync();

        if (rows.Count == 0) return BaiViets;

        return rows.Select(x => new BaiVietHienThi
        {
            ma_bai_viet = x.ma_bai_viet,
            tieu_de = x.tieu_de,
            ngay_dang = x.ngay_tao.ToString("dd/MM/yyyy"),
            chuyen_muc = string.IsNullOrWhiteSpace(x.chuyen_muc) ? "Tin tức" : x.chuyen_muc!,
            hinh_anh = x.danh_sach_hinh_anh.ToList(),
            mo_ta = x.mo_ta ?? string.Empty,
            noi_dung = x.noi_dung
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            tac_gia = string.IsNullOrWhiteSpace(x.nguoi_dung?.ho_ten)
                ? "Ban biên tập Organic"
                : x.nguoi_dung!.ho_ten
        }).ToList();
    }

    public IActionResult LienHe() => View();

    /// <summary>Danh sách các cửa hàng của chuỗi — nơi khách chọn cửa hàng gần mình.</summary>
    public async Task<IActionResult> HeThongCuaHang()
    {
        var homNay = DateTime.Today;
        var chs = await Db.cua_hangs
            .Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
            .Select(c => new
            {
                c.ma_cua_hang,
                c.ten_cua_hang,
                c.dia_chi,
                c.so_dien_thoai,
                so_sp = c.ton_khos.Count(t => t.so_luong_ton > 0
                                           && t.san_pham.trang_thai == TrangThaiSanPham.DangBan
                                           && (t.san_pham.han_su_dung == null || t.san_pham.han_su_dung >= homNay))
            })
            .ToListAsync();
        return View(chs);
    }

    /// <summary>Chọn cửa hàng (từ ô chọn ở header hoặc trang hệ thống cửa hàng).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChonCuaHang(int maCuaHang, string? troVe)
    {
        var tonTai = await Db.cua_hangs.AnyAsync(c => c.ma_cua_hang == maCuaHang && c.trang_thai == TrangThaiCuaHang.HoatDong);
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
        var homNay = DateTime.Today;
        // Chỉ sản phẩm đang bán và còn hạn sử dụng mới hiển thị ở khu vực mua hàng
        var q = nguon().Where(p => p.trang_thai == TrangThaiSanPham.DangBan
                                && (p.han_su_dung == null || p.han_su_dung >= homNay));
        if (locDanhMuc.HasValue) q = q.Where(p => p.ma_danh_muc == locDanhMuc.Value);
        var ds = await q.Select(p => new SanPhamCard
        {
            ma_san_pham = p.ma_san_pham,
            ten_san_pham = p.ten_san_pham,
            hinh = p.hinh_anhs.OrderBy(h => h.ma_hinh_anh).Select(h => h.duong_dan_hinh_anh).FirstOrDefault() ?? "/images/sample-image.jpg",
            gia_ban = p.gia_ban,
            don_vi_tinh = p.don_vi_tinh,
            la_huu_co = p.la_huu_co,
            ten_danh_muc = p.danh_muc.ten_danh_muc,
            diem_danh_gia = p.danh_gias.Where(g => g.trang_thai == TrangThaiDanhGia.HienThi)
                                    .Select(g => (double?)g.so_sao).Average() ?? 0,
            so_danh_gia = p.danh_gias.Count(g => g.trang_thai == TrangThaiDanhGia.HienThi),
            ton_kho = p.ton_khos.Where(t => t.ma_cua_hang == maCuaHang)
                              .Select(t => (int?)t.so_luong_ton).FirstOrDefault() ?? 0,
            han_su_dung = p.han_su_dung
        }).ToListAsync();

        if (yeuThich != null)
        {
            foreach (var c in ds)
                c.da_yeu_thich = yeuThich.Contains(c.ma_san_pham);
        }
        return ds;
    }
}
