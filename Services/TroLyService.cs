using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>Một sản phẩm gợi ý trả về cho khung chat.</summary>
public sealed record SanPhamGoiY(
    int MaSanPham,
    string Ten,
    string DonViTinh,
    decimal GiaBan,
    string HinhAnh,
    int TonKho);

/// <summary>Kết quả trợ lý trả về: câu trả lời, gợi ý nhanh và danh sách sản phẩm (nếu có).</summary>
public sealed class KetQuaTroLy
{
    public string TraLoi { get; init; } = string.Empty;
    public List<string> GoiY { get; init; } = new();
    public List<SanPhamGoiY> SanPhams { get; init; } = new();

    /// <summary>True khi câu trả lời do AI bên ngoài diễn đạt (dữ liệu vẫn lấy từ hệ thống).</summary>
    public bool DungAiNgoai { get; init; }

    /// <summary>True khi phiên đang bật AI nhưng gọi AI thất bại và phải dùng câu offline.</summary>
    public bool AiLoi { get; init; }
}

/// <summary>
/// "Trợ lý ảo" nội bộ của chuỗi: nhận diện ý định câu hỏi rồi trả lời dựa trên dữ liệu thật
/// (sản phẩm, cửa hàng, nhà cung cấp, đơn hàng, tồn kho, doanh thu...). Mỗi vai trò nhận
/// câu trả lời và gợi ý phù hợp; không gọi dịch vụ AI bên ngoài.
/// </summary>
public class TroLyService
{
    private readonly AppDbContext _db;

    public TroLyService(AppDbContext db) => _db = db;

    // Những từ không mang nghĩa tìm kiếm khi tách từ khóa.
    private static readonly HashSet<string> TuChung = new(StringComparer.Ordinal)
    {
        "goi", "y", "san", "pham", "mua", "tim", "giup", "cho", "toi", "minh", "ban", "co", "gi", "nao",
        "la", "va", "voi", "cua", "nha", "nhe", "a", "duoc", "khong", "muon", "thich", "dung", "loai",
        "hang", "cac", "nhung", "mot", "vai", "hay", "lieu", "ve", "thi", "se", "dang", "can", "lay",
        "dat", "bao", "nhieu", "the", "roi", "xin", "chao", "hello", "hi", "thank", "thanks", "cam",
        "on", "vui", "long", "ho", "tro", "tu", "van", "biet", "hoi", "xem", "kiem", "tra", "thong",
        "tin", "nay", "do", "day", "khi", "ma", "de", "lam", "sao", "ha", "nhi", "roi", "nua", "nhat",
        "minh", "oi", "nhi", "vay", "a", "ak", "oi"
    };

    /// <summary>Gợi ý nhanh hiển thị ban đầu, khác nhau theo vai trò đăng nhập.</summary>
    public static List<string> GoiYTheoVaiTro(string? vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.Admin => new()
        {
            "Tài khoản chờ duyệt", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết"
        },
        VaiTroNguoiDung.NhaCungCap => new()
        {
            "Phiếu nhập chờ tôi xác nhận", "Tồn kho của tôi", "Gợi ý hải sản", "Sản phẩm sắp hết"
        },
        VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho => new()
        {
            "Đơn hàng chờ xử lý", "Tồn kho thấp", "Phiếu nhập chờ nhận", "Sản phẩm sắp hết"
        },
        _ => new()
        {
            "Gợi ý rau củ hữu cơ", "Cửa hàng gần tôi", "Đơn hàng của tôi", "Sản phẩm dưới 50k"
        }
    };

    public async Task<KetQuaTroLy> HoiAsync(string tinNhan, int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        var goc = (tinNhan ?? string.Empty).Trim();
        if (goc.Length == 0)
            return TraLoi("Bạn hãy nhập câu hỏi nhé. Mình có thể gợi ý sản phẩm, cửa hàng, nhà cung cấp, kiểm tra đơn hàng và tồn kho.", vaiTro);

        var kd = KhongDau(goc);
        var tu = TrichTuKhoa(kd);

        // Chào hỏi / cảm ơn / trợ giúp
        if (kd.Length <= 24 && (BatDau(kd, "chao") || BatDau(kd, "hello") || BatDau(kd, "hi")))
            return await ChaoAsync(maNguoiDung, vaiTro);
        if (CoCum(kd, "cam on", "thank"))
            return TraLoi("Rất vui được giúp bạn! Nếu cần thêm gì cứ nhắn mình nhé.", vaiTro);
        if (CoCum(kd, "giup gi", "lam duoc gi", "huong dan", "tro giup", "ban la ai"))
            return TraLoi(HelpText(vaiTro), vaiTro);

        // Quản trị viên: duyệt thành viên, doanh thu
        if (vaiTro == VaiTroNguoiDung.Admin)
        {
            if (CoCum(kd, "cho duyet", "phe duyet") || (tu.Contains("duyet") && tu.Contains("tai")))
                return await TaiKhoanChoDuyetAsync();
            if (CoCum(kd, "doanh thu", "loi nhuan", "ban chay", "thong ke"))
                return await DoanhThuAsync(maCuaHang, toanChuoi: true);
        }
        if (vaiTro == VaiTroNguoiDung.CuaHangTruong && CoCum(kd, "doanh thu", "loi nhuan", "ban chay"))
            return await DoanhThuAsync(maCuaHang, toanChuoi: false);

        if (CoCum(kd, "don hang", "don cua toi", "trang thai don", "kiem tra don"))
            return await DonHangAsync(maNguoiDung, vaiTro, maCuaHang);
        if (CoCum(kd, "thanh toan", "giao dich", "hoa don"))
            return await ThanhToanAsync(maNguoiDung, vaiTro);
        if (CoCum(kd, "phieu nhap", "nhap hang", "nhap kho"))
            return await PhieuNhapAsync(maNguoiDung, vaiTro, maCuaHang);
        if (CoCum(kd, "cua hang", "chi nhanh", "dia chi", "he thong cua hang"))
            return await CuaHangAsync(kd, tu);
        if (CoCum(kd, "nha cung cap", "nguon hang", "doi tac", "ncc"))
            return await NhaCungCapAsync(kd, tu);
        if (CoCum(kd, "ton kho", "het hang", "sap het", "con bao nhieu", "so luong"))
            return await TonKhoAsync(maNguoiDung, vaiTro, maCuaHang, kd);
        if (CoCum(kd, "dinh duong", "calo", "kcal", "protein", "vitamin", "chat xo", "omega", "nang luong"))
            return await DinhDuongAsync(kd, tu, vaiTro, maCuaHang);

        // Câu hỏi về sản phẩm / gợi ý mua sắm
        if (CoCum(kd, "san pham", "goi y", "tu van", "an gi", "nau gi", "mua gi") || CoTuSanPham(tu))
            return await SanPhamAsync(goc, kd, tu, vaiTro, maCuaHang);

        return TraLoi(
            "Mình chưa hiểu rõ câu này. Bạn có thể hỏi về: sản phẩm (vd: “gợi ý rau củ hữu cơ”), cửa hàng, " +
            "nhà cung cấp, đơn hàng, thanh toán, tồn kho, phiếu nhập hoặc doanh thu.",
            vaiTro);
    }

    // ================= Các nhóm trả lời =================

    private async Task<KetQuaTroLy> ChaoAsync(int? maNguoiDung, string? vaiTro)
    {
        var ten = maNguoiDung is int ma
            ? await _db.NguoiDungs.Where(n => n.MaNguoiDung == ma).Select(n => n.HoTen).FirstOrDefaultAsync()
            : null;
        var gio = DateTime.Now.Hour;
        var bua = gio < 11 ? "Chào buổi sáng" : gio < 14 ? "Chào buổi trưa" : gio < 18 ? "Chào buổi chiều" : "Chào buổi tối";
        var noiDung = $"{bua}, {ten ?? "bạn"}! Mình là Trợ lý Organic. " +
                      "Mình có thể gợi ý sản phẩm, cửa hàng, nhà cung cấp, kiểm tra đơn hàng và tồn kho theo đúng vai trò của bạn. " +
                      "Bạn cần mình giúp gì?";
        return TraLoi(noiDung, vaiTro);
    }

    private async Task<KetQuaTroLy> TaiKhoanChoDuyetAsync()
    {
        var tong = await _db.NguoiDungs.CountAsync(n => n.TrangThai == TrangThaiTaiKhoan.ChoDuyet);
        var cho = await _db.NguoiDungs.AsNoTracking()
            .Where(n => n.TrangThai == TrangThaiTaiKhoan.ChoDuyet)
            .OrderBy(n => n.NgayTao).Take(6).ToListAsync();

        if (tong == 0)
            return new KetQuaTroLy
            {
                TraLoi = "Hiện không có tài khoản nào đang chờ duyệt. Bạn có thể xem toàn bộ người dùng ở mục Quản lý người dùng.",
                GoiY = new() { "Người dùng", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
            };

        var sb = new StringBuilder($"Có {tong} tài khoản đang chờ duyệt:\n");
        foreach (var n in cho)
            sb.AppendLine($"• {n.HoTen} — {HienThi.NhanVaiTro(n.VaiTro)} ({n.Email})");
        sb.Append("Bạn vào Quản lý người dùng để bấm Duyệt hoặc Từ chối.");

        return new KetQuaTroLy
        {
            TraLoi = sb.ToString(),
            GoiY = new() { "Người dùng", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> DoanhThuAsync(int maCuaHang, bool toanChuoi)
    {
        var donHang = _db.DonHangs.AsNoTracking().Where(d => d.TrangThai != TrangThaiDonHang.DaHuy);
        if (!toanChuoi) donHang = donHang.Where(d => d.MaCuaHang == maCuaHang);

        var tong = await _db.ThanhToans.AsNoTracking()
            .Where(t => t.TrangThai == TrangThaiThanhToan.ThanhCong)
            .Join(donHang, t => t.MaDonHang, d => d.MaDonHang, (t, d) => d.TongTien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var tuNgay = DateTime.Today.AddDays(-30);
        var tong30 = await _db.ThanhToans.AsNoTracking()
            .Where(t => t.TrangThai == TrangThaiThanhToan.ThanhCong)
            .Join(donHang.Where(d => d.NgayDat >= tuNgay), t => t.MaDonHang, d => d.MaDonHang, (t, d) => d.TongTien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var soDon = await donHang.CountAsync();
        var phamVi = toanChuoi ? "toàn chuỗi" : "cửa hàng của bạn";
        var noiDung = $"Doanh thu đã xác nhận của {phamVi}: {HienThi.Tien(tong)}\n" +
                      $"• 30 ngày gần nhất: {HienThi.Tien(tong30)}\n" +
                      $"• Tổng đơn (không tính đơn hủy): {soDon} đơn\n" +
                      "Bạn có thể xem chi tiết theo ngày và top sản phẩm ở trang Báo cáo doanh thu.";

        return new KetQuaTroLy
        {
            TraLoi = noiDung,
            GoiY = new() { "Đơn hàng chờ xử lý", "Sản phẩm sắp hết", "Tài khoản chờ duyệt" }
        };
    }

    private async Task<KetQuaTroLy> DonHangAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap && maNguoiDung is int maNcc)
            return await PhieuNhapAsync(maNcc, vaiTro, maCuaHang);

        if (vaiTro == VaiTroNguoiDung.KhachHang && maNguoiDung is int maKh)
        {
            var dons = await _db.DonHangs.AsNoTracking().Include(d => d.CuaHang)
                .Where(d => d.MaNguoiDung == maKh)
                .OrderByDescending(d => d.NgayDat).Take(6).ToListAsync();

            if (dons.Count == 0)
                return new KetQuaTroLy
                {
                    TraLoi = "Bạn chưa có đơn hàng nào. Bạn có thể xem sản phẩm và đặt hàng ngay trên website nhé.",
                    GoiY = new() { "Gợi ý rau củ hữu cơ", "Cửa hàng gần tôi", "Sản phẩm dưới 50k" }
                };

            var sb = new StringBuilder("Đơn hàng gần đây của bạn:\n");
            foreach (var d in dons)
                sb.AppendLine($"• Đơn #{d.MaDonHang} — {d.NgayDat:dd/MM/yyyy} — {HienThi.TenTrangThaiDonHang(d.TrangThai)} — {HienThi.Tien(d.TongTien)} ({d.CuaHang?.TenCuaHang})");
            sb.Append("Bạn xem chi tiết và hủy đơn (khi còn Chờ xử lý) ở mục Đơn hàng của tôi.");

            return new KetQuaTroLy
            {
                TraLoi = sb.ToString(),
                GoiY = new() { "Đơn hàng của tôi", "Sản phẩm hữu cơ", "Cửa hàng gần tôi" }
            };
        }

        // Nhân viên / quản trị: tổng quan đơn hàng
        var qDon = _db.DonHangs.AsNoTracking();
        if (vaiTro != VaiTroNguoiDung.Admin) qDon = qDon.Where(d => d.MaCuaHang == maCuaHang);

        var choXuLy = await qDon.CountAsync(d => d.TrangThai == TrangThaiDonHang.ChoXuLy);
        var dangGiao = await qDon.CountAsync(d => d.TrangThai == TrangThaiDonHang.DangGiao);
        var moiNhat = await qDon.Include(d => d.CuaHang).Include(d => d.NguoiDung)
            .Where(d => d.TrangThai == TrangThaiDonHang.ChoXuLy)
            .OrderByDescending(d => d.NgayDat).Take(5).ToListAsync();

        var nd = new StringBuilder($"Đơn đang chờ xử lý: {choXuLy} — đang giao: {dangGiao}.\n");
        if (moiNhat.Count > 0)
        {
            nd.AppendLine("Đơn chờ xử lý mới nhất:");
            foreach (var d in moiNhat)
                nd.AppendLine($"• #{d.MaDonHang} — {d.NguoiDung?.HoTen ?? "Khách vãng lai"} — {HienThi.Tien(d.TongTien)} ({d.CuaHang?.TenCuaHang})");
        }
        nd.Append("Vào mục Đơn hàng để cập nhật trạng thái hoặc xác nhận thanh toán.");

        return new KetQuaTroLy
        {
            TraLoi = nd.ToString(),
            GoiY = new() { "Tồn kho thấp", "Phiếu nhập chờ nhận", "Sản phẩm sắp hết", "Doanh thu" }
        };
    }

    private async Task<KetQuaTroLy> ThanhToanAsync(int? maNguoiDung, string? vaiTro)
    {
        if (vaiTro == VaiTroNguoiDung.Admin)
        {
            var soCho = await _db.ThanhToans.CountAsync(t => t.TrangThai == TrangThaiThanhToan.ChoXacNhan);
            var tongCho = await _db.ThanhToans.AsNoTracking()
                .Where(t => t.TrangThai == TrangThaiThanhToan.ChoXacNhan)
                .Join(_db.DonHangs, t => t.MaDonHang, d => d.MaDonHang, (t, d) => d.TongTien)
                .SumAsync(x => (decimal?)x) ?? 0;
            var cho = await _db.ThanhToans.AsNoTracking().Include(t => t.DonHang)
                .Where(t => t.TrangThai == TrangThaiThanhToan.ChoXacNhan)
                .OrderByDescending(t => t.NgayThanhToan).Take(5).ToListAsync();

            var sb = new StringBuilder($"Có {soCho} giao dịch đang chờ xác nhận");
            if (soCho > 0) sb.Append($", tổng {HienThi.Tien(tongCho)}");
            sb.AppendLine(".");
            foreach (var t in cho)
                sb.AppendLine($"• {t.MaGiaoDich} — đơn #{t.MaDonHang} — {HienThi.Tien(t.DonHang?.TongTien)}");
            sb.Append("Bạn xác nhận ngay ở trang Thanh toán (nút Xác nhận) hoặc trong chi tiết đơn hàng.");

            return new KetQuaTroLy
            {
                TraLoi = sb.ToString(),
                GoiY = new() { "Đơn hàng chờ xử lý", "Doanh thu", "Tài khoản chờ duyệt" }
            };
        }

        if (vaiTro == VaiTroNguoiDung.KhachHang && maNguoiDung is int maKh)
        {
            var tts = await _db.ThanhToans.AsNoTracking().Include(t => t.DonHang)
                .Where(t => t.DonHang != null && t.DonHang.MaNguoiDung == maKh)
                .OrderByDescending(t => t.NgayThanhToan).Take(5).ToListAsync();
            if (tts.Count == 0)
                return new KetQuaTroLy
                {
                    TraLoi = "Bạn chưa có giao dịch thanh toán nào. Khi đặt hàng, bạn có thể chọn thanh toán khi nhận hàng hoặc chuyển khoản.",
                    GoiY = new() { "Đơn hàng của tôi", "Gợi ý rau củ hữu cơ" }
                };

            var sb = new StringBuilder("Giao dịch gần đây của bạn:\n");
            foreach (var t in tts)
                sb.AppendLine($"• Đơn #{t.MaDonHang} — {HienThi.TenTrangThaiThanhToan(t.TrangThai)} — {HienThi.Tien(t.DonHang?.TongTien)}");
            return new KetQuaTroLy { TraLoi = sb.ToString(), GoiY = new() { "Đơn hàng của tôi", "Cửa hàng gần tôi" } };
        }

        return new KetQuaTroLy
        {
            TraLoi = "Bạn có thể xác nhận thanh toán trong trang Đơn hàng: mở đơn đang ở trạng thái “Chờ xác nhận thanh toán” rồi bấm Xác nhận thanh toán.",
            GoiY = new() { "Đơn hàng chờ xử lý", "Phiếu nhập chờ nhận" }
        };
    }

    private async Task<KetQuaTroLy> PhieuNhapAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap && maNguoiDung is int maNcc)
        {
            var soCho = await _db.PhieuNhapKhos.CountAsync(p => p.MaNhaCungCap == maNcc && p.TrangThai == TrangThaiPhieuNhap.ChoDuyet);
            var phieus = await _db.PhieuNhapKhos.AsNoTracking().Include(p => p.CuaHang)
                .Where(p => p.MaNhaCungCap == maNcc)
                .OrderByDescending(p => p.NgayTao).Take(6).ToListAsync();

            if (phieus.Count == 0)
                return new KetQuaTroLy
                {
                    TraLoi = "Hiện chưa có phiếu nhập nào gửi cho bạn.",
                    GoiY = new() { "Tồn kho của tôi", "Gợi ý hải sản", "Sản phẩm sắp hết" }
                };

            var sb = new StringBuilder($"Bạn có {soCho} phiếu đang chờ xác nhận xuất hàng. Các phiếu gần đây:\n");
            foreach (var p in phieus)
                sb.AppendLine($"• Phiếu #{p.MaPhieuNhap} — {HienThi.TenTrangThaiPhieuNhap(p.TrangThai)} — {p.CuaHang?.TenCuaHang} — {HienThi.Tien(p.TongTien)}");
            sb.Append("Vào mục Phiếu nhập để xem chi tiết và xác nhận xuất hàng.");

            return new KetQuaTroLy
            {
                TraLoi = sb.ToString(),
                GoiY = new() { "Tồn kho của tôi", "Gợi ý hải sản", "Sản phẩm sắp hết" }
            };
        }

        var q = _db.PhieuNhapKhos.AsNoTracking().Include(p => p.CuaHang).Include(p => p.NhaCungCap).AsQueryable();
        if (vaiTro is VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho)
            q = q.Where(p => p.MaCuaHang == maCuaHang);

        var ds = await q.OrderByDescending(p => p.NgayTao).Take(8).ToListAsync();
        var choNhan = await q.CountAsync(p => p.TrangThai == TrangThaiPhieuNhap.DaXacNhan);

        if (ds.Count == 0)
            return new KetQuaTroLy
            {
                TraLoi = "Hiện chưa có phiếu nhập nào.",
                GoiY = new() { "Đơn hàng chờ xử lý", "Tồn kho thấp" }
            };

        var nd = new StringBuilder($"Có {choNhan} phiếu NCC đã duyệt đang chờ nhận hàng. Phiếu gần đây:\n");
        foreach (var p in ds)
            nd.AppendLine($"• #{p.MaPhieuNhap} — {HienThi.TenTrangThaiPhieuNhap(p.TrangThai)} — {p.NhaCungCap?.TenNhaCungCap} — {HienThi.Tien(p.TongTien)}");
        nd.Append("Vào mục Phiếu nhập để xem và xác nhận nhập kho.");

        return new KetQuaTroLy
        {
            TraLoi = nd.ToString(),
            GoiY = new() { "Tồn kho thấp", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> CuaHangAsync(string kd, HashSet<string> tu)
    {
        var ds = await _db.CuaHangs.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.MaCuaHang).ToListAsync();

        var loc = ds.Where(c => tu.Any(w => w.Length >= 3
                && (KhongDau(c.TenCuaHang).Contains(w) || KhongDau(c.DiaChi).Contains(w))))
            .ToList();
        if (loc.Count > 0 && loc.Count < ds.Count) ds = loc;

        var sb = new StringBuilder($"Hệ thống có {ds.Count} cửa hàng đang hoạt động:\n");
        foreach (var c in ds.Take(8))
        {
            sb.Append($"• {c.TenCuaHang} — {c.DiaChi}");
            if (!string.IsNullOrWhiteSpace(c.SoDienThoai)) sb.Append($" (ĐT: {c.SoDienThoai})");
            sb.AppendLine();
        }
        sb.Append("Bạn có thể đổi cửa hàng ở thanh “Bạn đang mua tại” phía trên để xem đúng giá và tồn kho.");

        return new KetQuaTroLy
        {
            TraLoi = sb.ToString(),
            GoiY = new() { "Gợi ý rau củ hữu cơ", "Sản phẩm dưới 50k", "Nhà cung cấp" }
        };
    }

    private async Task<KetQuaTroLy> NhaCungCapAsync(string kd, HashSet<string> tu)
    {
        var ds = await _db.NhaCungCaps.AsNoTracking().Include(n => n.NguoiDung)
            .Where(n => n.TrangThai == TrangThaiNhaCungCap.DangHopTac)
            .OrderBy(n => n.MaNhaCungCap).ToListAsync();

        var loc = ds.Where(n => tu.Any(w => w.Length >= 3
                && (KhongDau(n.TenNhaCungCap).Contains(w)
                    || KhongDau(n.XuatXu).Contains(w)
                    || KhongDau(LoaiNhaCungCap.Ten(n.LoaiNhaCungCap)).Contains(w)
                    || KhongDau(LoaiNhaCungCap.NhomHang(n.LoaiNhaCungCap)).Contains(w))))
            .ToList();
        if (loc.Count > 0 && loc.Count < ds.Count) ds = loc;

        var sb = new StringBuilder($"Chuỗi đang hợp tác với {ds.Count} nhà cung cấp:\n");
        foreach (var n in ds.Take(8))
            sb.AppendLine($"• {n.TenNhaCungCap} — {LoaiNhaCungCap.Ten(n.LoaiNhaCungCap)}, xuất xứ: {n.XuatXu ?? "đang cập nhật"}");
        sb.Append("Mỗi nhà cung cấp chỉ cung cấp đúng nhóm hàng theo loại hình đã đăng ký.");

        return new KetQuaTroLy
        {
            TraLoi = sb.ToString(),
            GoiY = new() { "Gợi ý hải sản", "Gợi ý rau củ", "Cửa hàng gần tôi" }
        };
    }

    private async Task<KetQuaTroLy> TonKhoAsync(int? maNguoiDung, string? vaiTro, int maCuaHang, string kd)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap && maNguoiDung is int maNcc)
        {
            var ds = await _db.TonKhoNhaCungCaps.AsNoTracking().Include(t => t.SanPham)
                .Where(t => t.MaNhaCungCap == maNcc)
                .OrderBy(t => t.SoLuong).Take(8).ToListAsync();
            if (ds.Count == 0)
                return new KetQuaTroLy
                {
                    TraLoi = "Bạn chưa khai báo tồn kho. Vào mục Kho hàng để cập nhật số lượng sản phẩm cung cấp.",
                    GoiY = new() { "Sản phẩm sắp hết", "Phiếu nhập chờ tôi xác nhận" }
                };

            var sb = new StringBuilder("Tồn kho của bạn (thấp nhất trước):\n");
            foreach (var t in ds)
                sb.AppendLine($"• {t.SanPham?.TenSanPham}: {t.SoLuong} {t.SanPham?.DonViTinh}");
            return new KetQuaTroLy { TraLoi = sb.ToString(), GoiY = new() { "Phiếu nhập chờ tôi xác nhận", "Gợi ý hải sản" } };
        }

        if (vaiTro is VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho)
        {
            var ds = await _db.TonKhos.AsNoTracking().Include(t => t.SanPham)
                .Where(t => t.MaCuaHang == maCuaHang && t.SoLuongTon <= 5)
                .OrderBy(t => t.SoLuongTon).Take(8).ToListAsync();
            if (ds.Count == 0)
                return new KetQuaTroLy
                {
                    TraLoi = "Tồn kho tại cửa hàng của bạn đang ổn: không có mặt hàng nào dưới 5 đơn vị.",
                    GoiY = new() { "Đơn hàng chờ xử lý", "Phiếu nhập chờ nhận" }
                };

            var sb = new StringBuilder("Mặt hàng sắp hết tại cửa hàng của bạn:\n");
            foreach (var t in ds)
                sb.AppendLine($"• {t.SanPham?.TenSanPham}: còn {t.SoLuongTon} {t.SanPham?.DonViTinh}");
            sb.Append("Bạn có thể đề xuất cửa hàng trưởng tạo phiếu nhập bổ sung.");
            return new KetQuaTroLy { TraLoi = sb.ToString(), GoiY = new() { "Phiếu nhập chờ nhận", "Đơn hàng chờ xử lý" } };
        }

        // Admin / khách hàng: tổng tồn toàn chuỗi
        var tons = await _db.TonKhos.AsNoTracking().Include(t => t.SanPham).ToListAsync();
        var thap = tons.GroupBy(t => t.MaSanPham)
            .Select(g => new { Ten = g.First().SanPham?.TenSanPham ?? "—", DonVi = g.First().SanPham?.DonViTinh, Tong = g.Sum(x => x.SoLuongTon) })
            .Where(x => x.Tong <= 5)
            .OrderBy(x => x.Tong).Take(8).ToList();

        if (thap.Count == 0)
            return new KetQuaTroLy
            {
                TraLoi = "Toàn chuỗi không có mặt hàng nào sắp hết (tổng tồn trên 5 đơn vị).",
                GoiY = new() { "Gợi ý sản phẩm", "Cửa hàng gần tôi" }
            };

        var nd = new StringBuilder("Mặt hàng sắp hết trên toàn chuỗi:\n");
        foreach (var x in thap)
            nd.AppendLine($"• {x.Ten}: tổng còn {x.Tong} {x.DonVi}");
        return new KetQuaTroLy { TraLoi = nd.ToString(), GoiY = new() { "Gợi ý sản phẩm", "Doanh thu" } };
    }

    private async Task<KetQuaTroLy> SanPhamAsync(string goc, string kd, HashSet<string> tu, string? vaiTro, int maCuaHang)
    {
        var ds = await _db.SanPhams.AsNoTracking()
            .Include(p => p.DanhMuc).Include(p => p.HinhAnhs).Include(p => p.TonKhos)
            .Where(p => p.TrangThai == TrangThaiSanPham.DangBan)
            .ToListAsync();

        // Ngân sách: "dưới 50k", "dưới 100000"...
        decimal? giaToiDa = null;
        var mGia = Regex.Match(kd, @"duoi\s*(\d+)\s*(k|nghin|ngan)?");
        if (mGia.Success && int.TryParse(mGia.Groups[1].Value, out var so))
        {
            var donVi = mGia.Groups[2].Value;
            giaToiDa = (donVi.Length > 0 || so < 1000) ? so * 1000m : so;
        }
        if (giaToiDa.HasValue) ds = ds.Where(p => p.GiaBan <= giaToiDa.Value).ToList();

        var reNhat = CoCum(kd, "gia re", "re nhat", "tiet kiem", "sinh vien");
        var huuCo = CoCum(kd, "huu co", "organic", "sach");
        var loc = TuKhoaTimKiem(tu);

        int Diem(SanPham p)
        {
            var ten = KhongDau(p.TenSanPham);
            var dm = KhongDau(p.DanhMuc?.TenDanhMuc);
            var mo = KhongDau(p.MoTa);
            var d = 0;
            foreach (var w in loc)
            {
                if (ten.Contains(w)) d += 3;
                if (dm.Contains(w)) d += 2;
                if (mo.Contains(w)) d += 1;
            }
            if (huuCo && p.LaHuuCo == true) d += 2;
            return d;
        }

        var xep = ds.Select(p => new { SanPham = p, Diem = Diem(p) }).Where(x => loc.Count == 0 || x.Diem > 0).ToList();
        var sapTheoGia = reNhat || (giaToiDa.HasValue && loc.Count == 0);
        if (sapTheoGia)
            xep = xep.OrderBy(x => x.SanPham.GiaBan).ThenByDescending(x => x.Diem).ToList();
        else if (loc.Count == 0)
            xep = xep.OrderByDescending(x => x.SanPham.LaHuuCo)
                .ThenByDescending(x => x.SanPham.TonKhos.Sum(t => t.SoLuongTon))
                .ThenBy(x => x.SanPham.TenSanPham).ToList();
        else
            xep = xep.OrderByDescending(x => x.Diem).ThenBy(x => x.SanPham.TenSanPham).ToList();

        var chon = xep.Take(5).Select(x => new SanPhamGoiY(
            x.SanPham.MaSanPham,
            x.SanPham.TenSanPham,
            x.SanPham.DonViTinh,
            x.SanPham.GiaBan,
            x.SanPham.HinhChinh,
            x.SanPham.TonKhos.FirstOrDefault(t => t.MaCuaHang == maCuaHang)?.SoLuongTon ?? 0
        )).ToList();

        if (chon.Count == 0)
            return new KetQuaTroLy
            {
                TraLoi = "Mình chưa tìm thấy sản phẩm phù hợp. Bạn thử từ khóa khác như “rau củ”, “hải sản”, “trái cây”, " +
                          "hoặc “sản phẩm dưới 100k” nhé.",
                GoiY = new() { "Gợi ý rau củ hữu cơ", "Gợi ý hải sản", "Sản phẩm dưới 50k" },
                SanPhams = new()
            };

        var sb = new StringBuilder($"Mình gợi ý {chon.Count} sản phẩm phù hợp");
        if (giaToiDa.HasValue) sb.Append($" trong khoảng dưới {HienThi.Tien(giaToiDa)}");
        if (reNhat) sb.Append(" (giá tốt nhất trước)");
        sb.Append(" — giá và tồn kho theo cửa hàng đang chọn. Bấm vào sản phẩm để xem chi tiết nhé.");

        return new KetQuaTroLy
        {
            TraLoi = sb.ToString(),
            GoiY = new() { "Sản phẩm hữu cơ", "Sản phẩm dưới 100k", "Cửa hàng gần tôi" },
            SanPhams = chon
        };
    }

    /// <summary>
    /// Danh sách tên sản phẩm ĐANG BÁN (tối đa <paramref name="toiDa"/>) để đưa vào ngữ cảnh cho AI.
    /// Nhờ vậy AI chỉ được nhắc sản phẩm có thật trong CSDL, không tự bịa tên.
    /// </summary>
    public async Task<List<string>> DanhMucChoAiAsync(string? cauHoi, int maCuaHang, int toiDa = 40)
    {
        var kd = KhongDau(cauHoi);
        var tu = TrichTuKhoa(kd);

        var ds = await _db.SanPhams.AsNoTracking()
            .Where(p => p.TrangThai == TrangThaiSanPham.DangBan)
            .Select(p => new
            {
                p.TenSanPham,
                DanhMuc = p.DanhMuc != null ? p.DanhMuc.TenDanhMuc : null,
                p.LaHuuCo
            })
            .ToListAsync();

        if (ds.Count == 0) return new();

        var loc = TuKhoaTimKiem(tu);

        int Diem(string ten, string? dm)
        {
            var t = KhongDau(ten);
            var d = KhongDau(dm);
            var diem = 0;
            foreach (var w in loc)
            {
                if (t.Contains(w)) diem += 3;
                if (d.Contains(w)) diem += 2;
            }
            return diem;
        }

        return ds
            .Select(p => new { p.TenSanPham, Diem = Diem(p.TenSanPham, p.DanhMuc), p.LaHuuCo })
            .Where(x => loc.Count == 0 || x.Diem > 0)
            .OrderByDescending(x => x.Diem)
            .ThenByDescending(x => x.LaHuuCo)
            .ThenBy(x => x.TenSanPham)
            .Select(x => x.TenSanPham)
            .Distinct()
            .Take(Math.Clamp(toiDa, 5, 80))
            .ToList();
    }

    /// <summary>Tìm sản phẩm đang bán có tên khớp các từ khoá (dùng cho câu hỏi dinh dưỡng + giá).</summary>
    private async Task<List<SanPhamGoiY>> TimSanPhamTheoTuAsync(HashSet<string> tu, int maCuaHang, int toiDa = 3)
    {
        var loc = TuKhoaTimKiem(tu, 3);
        if (loc.Count == 0) return new();

        var ds = await _db.SanPhams.AsNoTracking()
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == TrangThaiSanPham.DangBan)
            .ToListAsync();

        int Diem(SanPham p)
        {
            var ten = KhongDau(p.TenSanPham);
            return loc.Count(w => ten.Contains(w));
        }

        return ds.Select(p => new { p, D = Diem(p) })
            .Where(x => x.D > 0)
            .OrderByDescending(x => x.D)
            .ThenBy(x => x.p.GiaBan)
            .Take(Math.Clamp(toiDa, 1, 6))
            .Select(x => new SanPhamGoiY(
                x.p.MaSanPham,
                x.p.TenSanPham,
                x.p.DonViTinh,
                x.p.GiaBan,
                x.p.HinhChinh,
                x.p.TonKhos.FirstOrDefault(t => t.MaCuaHang == maCuaHang)?.SoLuongTon ?? 0
            )).ToList();
    }

    private async Task<KetQuaTroLy> DinhDuongAsync(string kd, HashSet<string> tu, string? vaiTro, int maCuaHang)
    {
        var hoiNangLuong = CoCum(kd, "calo", "kcal", "kj", "nang luong");
        var mon = TimMonTheoTuKhoa(kd, tu);
        var loiKhuyen = LoiKhuyenDinhDuong(kd, tu);

        var sb = new StringBuilder();
        if (mon.Ten != null)
        {
            sb.Append($"{mon.Ten}: khoảng {mon.Kcal} kcal/100 g");
            if (!string.IsNullOrEmpty(mon.GhiChu)) sb.Append($" ({mon.GhiChu})");
            sb.AppendLine(".");
            if (hoiNangLuong)
                sb.AppendLine("Giá trị có thể thay đổi theo giống, độ chín và cách chế biến.");
        }

        // Câu hỏi dinh dưỡng thường kèm ý hỏi giá → tra luôn sản phẩm thật trong CSDL
        // để không trả lời "chưa cập nhật" khi cửa hàng đang bán món đó.
        var sanPhams = await TimSanPhamTheoTuAsync(tu, maCuaHang);
        if (sanPhams.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Sản phẩm có trong cửa hàng:");
            foreach (var sp in sanPhams)
                sb.AppendLine($"- {sp.Ten} ({sp.DonViTinh}): {sp.GiaBan.ToString("N0")}đ — còn {sp.TonKho}");
        }

        sb.AppendLine(loiKhuyen);
        sb.Append("Lưu ý: đây là thông tin tham khảo chung, không thay thế tư vấn của bác sĩ/dinh dưỡng viên.");

        return new KetQuaTroLy
        {
            TraLoi = sb.ToString(),
            GoiY = new() { "Gợi ý rau củ hữu cơ", "Gợi ý hải sản", "Gợi ý sản phẩm" },
            SanPhams = sanPhams
        };
    }

    /// <summary>
    /// Nhận diện món ăn theo TỪ NGUYÊN VẸN (không so chuỗi con) để tránh nhầm
    /// "cam"/"calo" thành "cá". Giá trị kcal là tham khảo cho 100 g phần ăn được.
    /// </summary>
    private static (string? Ten, int Kcal, string? GhiChu) TimMonTheoTuKhoa(string kd, HashSet<string> tu)
    {
        // Cụm nhiều từ phải kiểm tra trước từ đơn.
        if (CoCum(kd, "ca chua")) return ("Cà chua", 18, null);
        if (CoCum(kd, "ca rot")) return ("Cà rốt", 41, null);
        if (CoCum(kd, "ca phe")) return ("Cà phê (không đường)", 2, "một tách 200 ml gần như không đáng kể");
        if (CoCum(kd, "dau tay")) return ("Dâu tây", 32, null);
        if (CoCum(kd, "dua hau")) return ("Dưa hấu", 30, null);
        if (CoCum(kd, "du du")) return ("Đu đủ", 43, null);
        if (CoCum(kd, "dau hu")) return ("Đậu hũ", 76, null);
        if (CoCum(kd, "dau phong")) return ("Đậu phộng", 567, "giàu chất béo và đạm thực vật");
        if (CoCum(kd, "sua chua")) return ("Sữa chua (không đường)", 59, "một hộp 100 g khoảng 59 kcal");
        if (CoCum(kd, "banh mi")) return ("Bánh mì", 265, "một ổ ~100 g khoảng 265 kcal");
        if (CoCum(kd, "khoai lang")) return ("Khoai lang", 86, null);
        if (CoCum(kd, "khoai tay")) return ("Khoai tây", 77, null);
        if (CoCum(kd, "yen mach")) return ("Yến mạch", 389, "một chén yến mạch nấu chín ~234 g khoảng 154 kcal");

        // Các món đang bán trong chuỗi nhưng chưa có trong bảng trên.
        if (CoCum(kd, "rau bina", "bina", "spinach", "rau chan vit", "chan vit"))
            return ("Rau bina (rau chân vịt)", 23, "giàu sắt, folate và vitamin K");
        if (CoCum(kd, "can tay")) return ("Cần tây", 16, "nhiều nước và chất xơ, rất ít năng lượng");
        if (CoCum(kd, "pho mai")) return ("Phô mai", 402, "giàu canxi và đạm, nên dùng lượng vừa");
        if (CoCum(kd, "socola")) return ("Socola đen", 546, "nên chọn loại trên 70% ca cao");
        if (CoCum(kd, "hat dieu")) return ("Hạt điều", 553, "giàu chất béo tốt, nên ăn vừa phải");

        if (tu.Contains("cam")) return ("Cam tươi", 47, "một quả cỡ vừa ~130 g khoảng 60 kcal");
        if (tu.Contains("chuoi")) return ("Chuối", 89, "một quả cỡ vừa ~120 g khoảng 105 kcal");
        if (tu.Contains("tao")) return ("Táo", 52, "một quả cỡ vừa ~180 g khoảng 95 kcal");
        if (tu.Contains("xoai")) return ("Xoài", 60, null);
        if (tu.Contains("nho")) return ("Nho", 69, null);
        if (tu.Contains("thom")) return ("Dứa (thơm)", 50, null);
        if (tu.Contains("dua")) return ("Dừa (cơm dừa)", 354, "giàu chất béo, nên ăn lượng nhỏ");
        if (tu.Contains("rau") || tu.Contains("cai")) return ("Rau cải", 20, null);
        if (tu.Contains("bi")) return ("Bí đỏ", 26, null);
        if (tu.Contains("trung")) return ("Trứng gà", 155, "một quả ~50 g khoảng 78 kcal");
        if (tu.Contains("ga")) return ("Ức gà", 165, null);
        if (tu.Contains("heo")) return ("Thịt heo nạc", 242, null);
        if (tu.Contains("bo")) return ("Thịt bò", 250, null);
        if (tu.Contains("tom")) return ("Tôm", 99, null);
        if (tu.Contains("cua")) return ("Cua", 87, null);
        if (tu.Contains("muc")) return ("Mực", 92, null);
        if (tu.Contains("ca")) return ("Cá", 130, "cá béo như cá hồi khoảng 208 kcal/100 g");
        if (tu.Contains("sua")) return ("Sữa tươi", 61, null);
        if (tu.Contains("gao") || tu.Contains("com")) return ("Cơm trắng (chín)", 130, null);
        if (tu.Contains("mi")) return ("Mì sợi (nấu chín)", 138, null);

        return (null, 0, null);
    }

    private static string LoiKhuyenDinhDuong(string kd, HashSet<string> tu)
    {
        if (CoCum(kd, "hai san") || tu.Overlaps(new[] { "ca", "tom", "cua", "muc", "ngheu", "so", "hau" }))
            return "Cá và hải sản giàu đạm, omega-3, kẽm và i-ốt — tốt cho tim mạch và não bộ; nên ăn 2–3 bữa/tuần.";
        if (tu.Overlaps(new[] { "thit", "heo", "bo", "ga", "trung", "vit" }))
            return "Thịt và trứng là nguồn đạm, sắt, kẽm và vitamin B12 quan trọng; nên chọn phần nạc và ăn điều độ.";
        if (CoCum(kd, "sua chua", "pho mai") || tu.Overlaps(new[] { "sua", "yaourt" }))
            return "Sữa và chế phẩm từ sữa giàu canxi, đạm và vitamin D — hỗ trợ xương chắc khỏe.";
        if (CoCum(kd, "ngu coc", "banh mi", "yen mach") || tu.Overlaps(new[] { "gao", "com", "mi", "banh", "khoai" }))
            return "Ngũ cốc và tinh bột cung cấp carbohydrate, chất xơ và vitamin nhóm B; nên ưu tiên ngũ cốc nguyên hạt.";
        if (CoCum(kd, "trai cay") || tu.Overlaps(new[] { "cam", "chuoi", "tao", "xoai", "nho", "thom", "dua", "vai", "mit" }))
            return "Trái cây giàu vitamin C, kali và chất chống oxy hóa; nên ăn 2–3 phần trái cây mỗi ngày.";
        return "Rau củ quả giàu vitamin, khoáng chất và chất xơ — nên chiếm khoảng một nửa khẩu phần mỗi bữa.";
    }

    private static KetQuaTroLy TraLoi(string noiDung, string? vaiTro) => new()
    {
        TraLoi = noiDung,
        GoiY = GoiYTheoVaiTro(vaiTro)
    };

    private static string HelpText(string? vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.Admin =>
            "Mình có thể giúp bạn: xem tài khoản chờ duyệt, doanh thu, đơn hàng chờ xử lý, thanh toán chờ xác nhận, tồn kho toàn chuỗi và gợi ý sản phẩm.",
        VaiTroNguoiDung.NhaCungCap =>
            "Mình có thể giúp bạn: kiểm tra phiếu nhập chờ xác nhận xuất hàng, tồn kho của bạn, sản phẩm sắp hết và gợi ý sản phẩm theo loại hình.",
        VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho =>
            "Mình có thể giúp bạn: đơn hàng chờ xử lý, tồn kho thấp tại cửa hàng, phiếu nhập chờ nhận, doanh thu (cửa hàng trưởng) và gợi ý sản phẩm.",
        _ =>
            "Mình có thể giúp bạn: gợi ý sản phẩm theo nhu cầu/ngân sách, tìm cửa hàng, xem đơn hàng và tình trạng thanh toán, hoặc thông tin dinh dưỡng cơ bản."
    };

    // ================= Tiện ích xử lý chữ =================

    private static string KhongDau(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        var tmp = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(tmp.Length);
        foreach (var c in tmp)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC).Replace('đ', 'd');
    }

    private static HashSet<string> TrichTuKhoa(string kd) =>
        Regex.Split(kd, @"[^a-z0-9]+")
            .Where(w => w.Length >= 2)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>Tách từ khoá có nghĩa để tìm sản phẩm (bỏ từ chung, số, đơn vị giá).</summary>
    private static List<string> TuKhoaTimKiem(HashSet<string> tu, int doDaiToiThieu = 2) => tu
        .Where(w => w.Length >= doDaiToiThieu && !TuChung.Contains(w)
            && !w.All(char.IsDigit)
            && w is not ("duoi" or "tren" or "khoang" or "tam" or "k" or "nghin" or "ngan"
                         or "gia" or "dinh" or "duong" or "trong" or "tai" or "hien" or "chua"
                         or "cap" or "nhat" or "bao" or "nhieu" or "phai" or "sao" or "nao"))
        .Distinct()
        .ToList();

    private static bool CoCum(string kd, params string[] cum) => cum.Any(kd.Contains);
    private static bool BatDau(string kd, string dau) => kd.StartsWith(dau, StringComparison.Ordinal);

    private static bool CoTuSanPham(HashSet<string> tu)
    {
        string[] nhom = { "rau", "cu", "qua", "thit", "ca", "tom", "muc", "cua", "ngheu", "so", "trung",
                          "sua", "gao", "mi", "banh", "keo", "nuoc", "tra", "hat", "dau", "nam", "bi",
                          "cai", "khoai", "xoai", "chuoi", "cam", "tao", "nho", "dua", "huu", "organic" };
        return nhom.Any(tu.Contains);
    }
}
