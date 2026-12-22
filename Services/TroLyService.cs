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
    int ma_san_pham,
    string ten,
    string don_vi_tinh,
    decimal gia_ban,
    string hinh_anh,
    int ton_kho);

/// <summary>Kết quả trợ lý trả về: câu trả lời, gợi ý nhanh và danh sách sản phẩm (nếu có).</summary>
public sealed class KetQuaTroLy
{
    public string tra_loi { get; init; } = string.Empty;
    public List<string> goi_y { get; init; } = new();
    public List<SanPhamGoiY> san_phams { get; init; } = new();

    /// <summary>True khi câu trả lời do AI bên ngoài diễn đạt (dữ liệu vẫn lấy từ hệ thống).</summary>
    public bool dung_ai_ngoai { get; init; }

    /// <summary>True khi phiên đang bật AI nhưng gọi AI thất bại và phải dùng câu offline.</summary>
    public bool ai_loi { get; init; }
}

/// <summary>
/// "Trợ lý ảo" nội bộ của chuỗi: nhận diện ý định câu hỏi rồi trả lời dựa trên dữ liệu thật
/// (sản phẩm, cửa hàng, nhà cung cấp, đơn hàng, tồn kho, doanh thu...). Mỗi vai trò nhận
/// câu trả lời và gợi ý phù hợp; không gọi dịch vụ AI bên ngoài.
/// </summary>
public partial class TroLyService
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
            "Tổng quan hôm nay", "Top sản phẩm bán chạy", "Doanh thu", "Tài khoản đang hoạt động"
        },
        VaiTroNguoiDung.NhaCungCap => new()
        {
            "Tổng quan của tôi", "Phiếu nhập chờ tôi xác nhận", "Tồn kho của tôi", "Sản phẩm sắp hết"
        },
        VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho => new()
        {
            "Tổng quan hôm nay", "Đơn hàng chờ xử lý", "Tồn kho thấp", "Phiếu nhập chờ nhận"
        },
        _ => new()
        {
            "Gợi ý rau củ hữu cơ", "Đơn hàng của tôi", "Tổng chi tiêu của tôi", "Cửa hàng gần tôi"
        }
    };

    public async Task<KetQuaTroLy> HoiAsync(string tinNhan, int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        // Nhân viên luôn bị giới hạn theo cửa hàng ghi trong hồ sơ nhân viên (không tin cửa hàng đang chọn trên trình duyệt).
        if (VaiTroNguoiDung.LaNhanVien(vaiTro) && maNguoiDung is int maNv)
        {
            var chNv = await _db.nhan_viens.AsNoTracking()
                .Where(n => n.nguoi_dung.ma_nguoi_dung == maNv)
                .Select(n => (int?)n.ma_cua_hang)
                .FirstOrDefaultAsync();
            if (chNv.HasValue) maCuaHang = chNv.Value;
        }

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

        // Tổng quan nhanh theo vai trò
        if (CoCum(kd, "tong quan", "bao cao nhanh", "tinh hinh", "viec can lam", "can xu ly", "hom nay the nao", "hom nay co gi"))
            return await TongQuanAsync(maNguoiDung, vaiTro, maCuaHang);

        // Top sản phẩm bán chạy
        if (CoCum(kd, "ban chay", "ban nhieu nhat", "top san pham", "san pham hot"))
            return await TopSanPhamAsync(vaiTro, maCuaHang);

        // Hướng dẫn về tài khoản
        if (CoCum(kd, "mat khau", "doi mat khau", "quen mat khau"))
            return TraLoi(MatKhauText(vaiTro), vaiTro);
        if (CoCum(kd, "quyen han", "duoc lam gi", "pham vi quyen"))
            return TraLoi(QuyenText(vaiTro), vaiTro);
        if (!CoCum(kd, "bao nhieu", "so luong", "tong") && CoCum(kd, "bi khoa", "mo khoa"))
            return TraLoi(KhoaTaiKhoanText(vaiTro), vaiTro);

        // Nhân viên của cửa hàng (cửa hàng trưởng) / chi tiêu của khách
        if (vaiTro == VaiTroNguoiDung.CuaHangTruong && CoCum(kd, "nhan vien", "danh sach nhan vien", "ai dang lam"))
            return await DanhSachNhanVienAsync(maCuaHang);
        if (vaiTro == VaiTroNguoiDung.KhachHang && CoCum(kd, "chi tieu", "da mua", "tong tien", "mua bao nhieu"))
            return await ChiTieuCuaToiAsync(maNguoiDung, vaiTro);

        // Quản trị viên: duyệt thành viên, doanh thu
        if (vaiTro == VaiTroNguoiDung.Admin)
        {
            if (CoCum(kd, "cho duyet", "phe duyet") || (tu.Contains("duyet") && tu.Contains("tai")))
                return await TaiKhoanChoDuyetAsync();
            if (CoCum(kd, "tai khoan", "nguoi dung", "thanh vien"))
                return await TaiKhoanTongQuanAsync();
            if (CoCum(kd, "doanh thu", "loi nhuan", "thong ke"))
                return await DoanhThuAsync(maCuaHang, toanChuoi: true);
        }

        // Câu hỏi về tài khoản của các vai trò còn lại
        if (CoCum(kd, "tai khoan", "nguoi dung", "thanh vien"))
        {
            if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
                return await TaiKhoanCuaHangAsync(maCuaHang);
            return await TaiKhoanCaNhanAsync(maNguoiDung, vaiTro);
        }
        if (vaiTro == VaiTroNguoiDung.CuaHangTruong && CoCum(kd, "doanh thu", "loi nhuan"))
            return await DoanhThuAsync(maCuaHang, toanChuoi: false);

        if (CoCum(kd, "don hang", "don cua toi", "trang thai don", "kiem tra don"))
            return await DonHangAsync(maNguoiDung, vaiTro, maCuaHang);
        if (CoCum(kd, "thanh toan", "giao dich", "hoa don"))
            return await ThanhToanAsync(maNguoiDung, vaiTro, maCuaHang);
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
            ? await _db.nguoi_dungs.Where(n => n.ma_nguoi_dung == ma).Select(n => n.ho_ten).FirstOrDefaultAsync()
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
        var tong = await _db.nguoi_dungs.CountAsync(n => n.trang_thai == TrangThaiTaiKhoan.ChoDuyet);
        var cho = await _db.nguoi_dungs.AsNoTracking()
            .Where(n => n.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
            .OrderBy(n => n.ngay_tao).Take(6).ToListAsync();

        if (tong == 0)
            return new KetQuaTroLy
            {
                tra_loi = "Hiện không có tài khoản nào đang chờ duyệt. Bạn có thể xem toàn bộ người dùng ở mục Quản lý người dùng.",
                goi_y = new() { "Người dùng", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
            };

        var sb = new StringBuilder($"Có {tong} tài khoản đang chờ duyệt:\n");
        foreach (var n in cho)
            sb.AppendLine($"• {n.ho_ten} — {HienThi.NhanVaiTro(n.vai_tro)} ({n.email})");
        sb.Append("Bạn vào Quản lý người dùng để bấm Duyệt hoặc Từ chối.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Người dùng", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> TaiKhoanTongQuanAsync()
    {
        var ds = await _db.nguoi_dungs.AsNoTracking()
            .Select(n => new { n.trang_thai, n.vai_tro })
            .ToListAsync();

        int DemTrangThai(string trangThai) => ds.Count(n => n.trang_thai == trangThai);
        int DemVaiTro(string vaiTro) => ds.Count(n => n.vai_tro == vaiTro);

        var sb = new StringBuilder($"Tổng cộng có {ds.Count} tài khoản:\n");
        sb.AppendLine($"• Đang hoạt động: {DemTrangThai(TrangThaiTaiKhoan.HoatDong)}");
        sb.AppendLine($"• Chờ duyệt: {DemTrangThai(TrangThaiTaiKhoan.ChoDuyet)}");
        sb.AppendLine($"• Bị khóa: {DemTrangThai(TrangThaiTaiKhoan.BiKhoa)}");
        sb.AppendLine("Theo vai trò:");
        sb.AppendLine($"• Khách hàng: {DemVaiTro(VaiTroNguoiDung.KhachHang)}");
        sb.AppendLine($"• Cửa hàng trưởng: {DemVaiTro(VaiTroNguoiDung.CuaHangTruong)}");
        sb.AppendLine($"• Nhân viên bán hàng: {DemVaiTro(VaiTroNguoiDung.NhanVienBanHang)}");
        sb.AppendLine($"• Nhân viên kho: {DemVaiTro(VaiTroNguoiDung.NhanVienKho)}");
        sb.AppendLine($"• Nhà cung cấp: {DemVaiTro(VaiTroNguoiDung.NhaCungCap)}");
        sb.AppendLine($"• Quản trị viên: {DemVaiTro(VaiTroNguoiDung.Admin)}");
        sb.Append("Bạn xem chi tiết và khóa/mở khóa ở mục Quản lý người dùng.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Tài khoản chờ duyệt", "Doanh thu", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> TaiKhoanCuaHangAsync(int maCuaHang)
    {
        var cuaHang = await _db.cua_hangs.AsNoTracking().FirstOrDefaultAsync(c => c.ma_cua_hang == maCuaHang);
        var nvs = await _db.nhan_viens.AsNoTracking()
            .Include(n => n.nguoi_dung)
            .Where(n => n.ma_cua_hang == maCuaHang)
            .ToListAsync();

        int DemVaiTro(string vaiTro) => nvs.Count(n => n.nguoi_dung.vai_tro == vaiTro);

        var sb = new StringBuilder($"Tài khoản nhân viên tại {cuaHang?.ten_cua_hang ?? "cửa hàng của bạn"}: {nvs.Count} tài khoản\n");
        sb.AppendLine($"• Đang làm việc: {nvs.Count(n => n.trang_thai == TrangThaiNhanVien.DangLam)} " +
                      $"— Đã nghỉ: {nvs.Count(n => n.trang_thai == TrangThaiNhanVien.NghieViec)}");
        sb.AppendLine($"• Tài khoản bị khóa: {nvs.Count(n => n.nguoi_dung.trang_thai == TrangThaiTaiKhoan.BiKhoa)} " +
                      $"— Chờ duyệt: {nvs.Count(n => n.nguoi_dung.trang_thai == TrangThaiTaiKhoan.ChoDuyet)}");
        sb.AppendLine($"• Cửa hàng trưởng: {DemVaiTro(VaiTroNguoiDung.CuaHangTruong)} " +
                      $"— Bán hàng: {DemVaiTro(VaiTroNguoiDung.NhanVienBanHang)} " +
                      $"— Kho: {DemVaiTro(VaiTroNguoiDung.NhanVienKho)}");
        sb.Append("Bạn xem và quản lý ở mục Danh sách nhân viên. Số liệu toàn hệ thống chỉ quản trị viên mới xem được.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Danh sách nhân viên", "Đơn hàng chờ xử lý", "Tồn kho thấp", "Doanh thu" }
        };
    }

    private async Task<KetQuaTroLy> TaiKhoanCaNhanAsync(int? maNguoiDung, string? vaiTro)
    {
        if (maNguoiDung is not int ma)
            return TraLoi("Bạn chưa đăng nhập nên mình chưa xem được thông tin tài khoản. Bạn hãy đăng nhập rồi hỏi lại nhé.", vaiTro);

        var nd = await _db.nguoi_dungs.AsNoTracking().FirstOrDefaultAsync(n => n.ma_nguoi_dung == ma);
        if (nd == null)
            return TraLoi("Mình không tìm thấy tài khoản của bạn.", vaiTro);

        var sb = new StringBuilder("Bạn không có quyền xem thống kê toàn bộ tài khoản. Thông tin tài khoản của bạn:\n");
        sb.AppendLine($"• Họ tên: {nd.ho_ten}");
        sb.AppendLine($"• Vai trò: {HienThi.NhanVaiTro(nd.vai_tro)}");
        sb.AppendLine($"• Trạng thái: {TrangThaiTaiKhoan.Ten(nd.trang_thai)}");
        sb.AppendLine($"• Email: {nd.email}");
        sb.Append($"• Ngày tạo: {nd.ngay_tao:dd/MM/yyyy}");

        if (nd.vai_tro == VaiTroNguoiDung.NhaCungCap)
        {
            var ncc = await _db.nha_cung_caps.AsNoTracking()
                .FirstOrDefaultAsync(n => n.nguoi_dung!.ma_nguoi_dung == ma);
            if (ncc != null)
            {
                var trangThaiNcc = ncc.trang_thai == TrangThaiNhaCungCap.DangHopTac ? "Đang hợp tác" : "Tạm ngưng";
                sb.Append($"\n• Nhà cung cấp: {ncc.ten_nha_cung_cap} — {LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)} — {trangThaiNcc}");
            }
        }

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Đơn hàng của tôi", "Cửa hàng gần tôi", "Gợi ý rau củ hữu cơ", "Sản phẩm dưới 50k" }
        };
    }

    private async Task<KetQuaTroLy> TongQuanAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        var homNay = DateTime.Today;
        var sb = new StringBuilder();
        List<string> goiY;

        switch (vaiTro)
        {
            case VaiTroNguoiDung.Admin:
            {
                var soCuaHang = await _db.cua_hangs.CountAsync(c => c.trang_thai == TrangThaiCuaHang.HoatDong);
                var soNcc = await _db.nha_cung_caps.CountAsync(n => n.trang_thai == TrangThaiNhaCungCap.DangHopTac);
                var soSp = await _db.san_phams.CountAsync(p => p.trang_thai == TrangThaiSanPham.DangBan);
                var soTk = await _db.nguoi_dungs.CountAsync(n => n.trang_thai == TrangThaiTaiKhoan.HoatDong);
                var qDon = _db.don_hangs.AsNoTracking();
                var donHomNay = await qDon.CountAsync(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy);
                var tienHomNay = await qDon.Where(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy)
                    .SumAsync(d => (decimal?)d.tong_tien) ?? 0;
                var choXuLy = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.ChoXuLy);
                var choThanhToan = await _db.thanh_toans.CountAsync(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan);
                var choNhap = await _db.phieu_nhap_khos.CountAsync(p => p.trang_thai == TrangThaiPhieuNhap.DaXacNhan);

                sb.AppendLine("Tổng quan toàn chuỗi hôm nay:");
                sb.AppendLine($"• Cửa hàng hoạt động: {soCuaHang} — Nhà cung cấp hợp tác: {soNcc}");
                sb.AppendLine($"• Sản phẩm đang bán: {soSp} — Tài khoản hoạt động: {soTk}");
                sb.AppendLine($"• Đơn hôm nay: {donHomNay} đơn, tổng {HienThi.Tien(tienHomNay)}");
                sb.AppendLine($"• Chờ xử lý: {choXuLy} đơn — Thanh toán chờ xác nhận: {choThanhToan} — Phiếu nhập chờ nhận: {choNhap}");
                goiY = new() { "Doanh thu", "Top sản phẩm bán chạy", "Tài khoản đang hoạt động", "Đơn hàng chờ xử lý" };
                break;
            }
            case VaiTroNguoiDung.CuaHangTruong:
            case VaiTroNguoiDung.NhanVienBanHang:
            case VaiTroNguoiDung.NhanVienKho:
            {
                var qDon = _db.don_hangs.AsNoTracking().Where(d => d.ma_cua_hang == maCuaHang);
                var donHomNay = await qDon.CountAsync(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy);
                var tienHomNay = await qDon.Where(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy)
                    .SumAsync(d => (decimal?)d.tong_tien) ?? 0;
                var choXuLy = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.ChoXuLy);
                var choThanhToan = await _db.thanh_toans.CountAsync(t =>
                    t.trang_thai == TrangThaiThanhToan.ChoXacNhan && t.don_hang!.ma_cua_hang == maCuaHang);
                var tonThap = await _db.ton_khos.CountAsync(t => t.ma_cua_hang == maCuaHang && t.so_luong_ton <= 5);
                var choNhan = await _db.phieu_nhap_khos.CountAsync(p =>
                    p.ma_cua_hang == maCuaHang && p.trang_thai == TrangThaiPhieuNhap.DaXacNhan);

                sb.AppendLine("Tổng quan cửa hàng hôm nay:");
                sb.AppendLine($"• Đơn hôm nay: {donHomNay} đơn, tổng {HienThi.Tien(tienHomNay)}");
                sb.AppendLine($"• Đơn chờ xử lý: {choXuLy} — Thanh toán chờ xác nhận: {choThanhToan}");
                sb.AppendLine($"• Mặt hàng tồn thấp (≤5): {tonThap} — Phiếu nhập chờ nhận: {choNhan}");

                if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
                {
                    var soNv = await _db.nhan_viens.CountAsync(n =>
                        n.ma_cua_hang == maCuaHang && n.trang_thai == TrangThaiNhanVien.DangLam);
                    sb.Append($"• Nhân viên đang làm việc: {soNv}");
                    goiY = new() { "Đơn hàng chờ xử lý", "Tồn kho thấp", "Nhân viên của tôi", "Top sản phẩm bán chạy" };
                }
                else if (vaiTro == VaiTroNguoiDung.NhanVienKho)
                {
                    sb.Append("• Bạn nên kiểm tra các phiếu nhập chờ nhận và mặt hàng tồn thấp trước.");
                    goiY = new() { "Phiếu nhập chờ nhận", "Tồn kho thấp", "Đơn hàng chờ xử lý", "Top sản phẩm bán chạy" };
                }
                else
                {
                    sb.Append("• Bạn nên xử lý đơn chờ và xác nhận thanh toán trước.");
                    goiY = new() { "Đơn hàng chờ xử lý", "Thanh toán chờ xác nhận", "Tồn kho thấp", "Top sản phẩm bán chạy" };
                }
                break;
            }
            case VaiTroNguoiDung.NhaCungCap:
            {
                var ncc = maNguoiDung is int maNcc
                    ? await _db.nha_cung_caps.AsNoTracking().FirstOrDefaultAsync(n => n.nguoi_dung!.ma_nguoi_dung == maNcc)
                    : null;
                if (ncc == null)
                {
                    sb.Append("Mình chưa xác định được hồ sơ nhà cung cấp của bạn.");
                    goiY = new() { "Phiếu nhập chờ tôi xác nhận", "Tồn kho của tôi" };
                    break;
                }

                var choXuat = await _db.phieu_nhap_khos.CountAsync(p =>
                    p.ma_nha_cung_cap == ncc.ma_nha_cung_cap && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet);
                var tongPhieu = await _db.phieu_nhap_khos.CountAsync(p => p.ma_nha_cung_cap == ncc.ma_nha_cung_cap);
                var soSp = await _db.ton_kho_nha_cung_caps.CountAsync(t => t.ma_nha_cung_cap == ncc.ma_nha_cung_cap);
                var sapHet = await _db.ton_kho_nha_cung_caps.CountAsync(t =>
                    t.ma_nha_cung_cap == ncc.ma_nha_cung_cap && t.so_luong <= 5);

                sb.AppendLine($"Tổng quan nhà cung cấp {ncc.ten_nha_cung_cap} ({LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)}):");
                sb.AppendLine($"• Phiếu nhập chờ xác nhận xuất: {choXuat} / tổng {tongPhieu} phiếu");
                sb.AppendLine($"• Sản phẩm đang khai báo tồn: {soSp} — mặt hàng sắp hết (≤5): {sapHet}");
                sb.Append("Bạn nên xác nhận xuất hàng sớm để cửa hàng kịp nhận hàng.");
                goiY = new() { "Phiếu nhập chờ tôi xác nhận", "Tồn kho của tôi", "Sản phẩm sắp hết", "Thông tin tài khoản của tôi" };
                break;
            }
            default:
            {
                if (maNguoiDung is int maKh)
                {
                    var qDon = _db.don_hangs.AsNoTracking().Where(d => d.ma_nguoi_dung == maKh);
                    var tongDon = await qDon.CountAsync(d => d.trang_thai != TrangThaiDonHang.DaHuy);
                    var dangXuLy = await qDon.CountAsync(d =>
                        d.trang_thai == TrangThaiDonHang.ChoXuLy || d.trang_thai == TrangThaiDonHang.DaXacNhan
                        || d.trang_thai == TrangThaiDonHang.DangGiao);
                    var daGiao = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.DaGiao);
                    var chiTieu = await _db.thanh_toans.AsNoTracking()
                        .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
                        .Join(qDon, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
                        .SumAsync(x => (decimal?)x) ?? 0;
                    var ganNhat = await qDon.Include(d => d.cua_hang)
                        .OrderByDescending(d => d.ngay_dat).FirstOrDefaultAsync();

                    sb.AppendLine("Tổng quan mua sắm của bạn:");
                    sb.AppendLine($"• Tổng đơn (không tính hủy): {tongDon} — đang xử lý/giao: {dangXuLy} — đã giao: {daGiao}");
                    sb.AppendLine($"• Tổng chi tiêu đã thanh toán: {HienThi.Tien(chiTieu)}");
                    sb.Append(ganNhat == null
                        ? "• Bạn chưa có đơn hàng nào."
                        : $"• Đơn gần nhất: #{ganNhat.ma_don_hang} — {HienThi.TenTrangThaiDonHang(ganNhat.trang_thai)} — {HienThi.Tien(ganNhat.tong_tien)}");
                    goiY = new() { "Đơn hàng của tôi", "Tổng chi tiêu của tôi", "Gợi ý rau củ hữu cơ", "Cửa hàng gần tôi" };
                }
                else
                {
                    sb.Append("Bạn hãy đăng nhập để mình tổng hợp đơn hàng và chi tiêu của bạn nhé.");
                    goiY = new() { "Gợi ý rau củ hữu cơ", "Cửa hàng gần tôi", "Sản phẩm dưới 50k" };
                }
                break;
            }
        }

        return new KetQuaTroLy { tra_loi = sb.ToString().TrimEnd(), goi_y = goiY };
    }

    private async Task<KetQuaTroLy> TopSanPhamAsync(string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
            return TraLoi("Bạn là nhà cung cấp nên mình không tổng hợp bán chạy toàn chuỗi. " +
                          "Bạn có thể xem tồn kho và phiếu nhập của mình.", vaiTro);
        if (vaiTro is null || vaiTro == VaiTroNguoiDung.KhachHang)
            return TraLoi("Bạn không có quyền xem thống kê sản phẩm bán chạy của cửa hàng. " +
                          "Bạn có thể hỏi gợi ý sản phẩm hoặc danh sách cửa hàng nhé.", vaiTro);

        var q = _db.chi_tiet_don_hangs.AsNoTracking()
            .Where(c => c.don_hang.trang_thai != TrangThaiDonHang.DaHuy);
        var phamVi = "toàn chuỗi";
        if (vaiTro is not null && vaiTro != VaiTroNguoiDung.Admin && vaiTro != VaiTroNguoiDung.KhachHang)
        {
            q = q.Where(c => c.don_hang.ma_cua_hang == maCuaHang);
            phamVi = "cửa hàng của bạn";
        }

        var top = await q.GroupBy(c => c.ma_san_pham)
            .Select(g => new { ma_sp = g.Key, so_luong = g.Sum(x => x.so_luong) })
            .OrderByDescending(x => x.so_luong)
            .Take(5)
            .ToListAsync();

        if (top.Count == 0)
            return TraLoi("Chưa có dữ liệu bán hàng để thống kê sản phẩm bán chạy.", vaiTro);

        var ids = top.Select(x => x.ma_sp).ToList();
        var sps = await _db.san_phams.AsNoTracking()
            .Where(p => ids.Contains(p.ma_san_pham))
            .Select(p => new { p.ma_san_pham, p.ten_san_pham, p.don_vi_tinh })
            .ToDictionaryAsync(p => p.ma_san_pham);

        var sb = new StringBuilder($"Top {top.Count} sản phẩm bán chạy ({phamVi}):\n");
        for (var i = 0; i < top.Count; i++)
        {
            var ten = sps.TryGetValue(top[i].ma_sp, out var sp) ? sp.ten_san_pham : $"Sản phẩm #{top[i].ma_sp}";
            var dvt = sps.TryGetValue(top[i].ma_sp, out var sp2) ? sp2.don_vi_tinh : "";
            sb.AppendLine($"{i + 1}. {ten} — đã bán {top[i].so_luong} {dvt}");
        }
        sb.Append("Bạn xem chi tiết ở trang Báo cáo doanh thu hoặc danh sách sản phẩm.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Doanh thu", "Đơn hàng chờ xử lý", "Tồn kho thấp", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> DanhSachNhanVienAsync(int maCuaHang)
    {
        var nvs = await _db.nhan_viens.AsNoTracking()
            .Include(n => n.nguoi_dung)
            .Where(n => n.ma_cua_hang == maCuaHang)
            .OrderBy(n => n.nguoi_dung.ho_ten)
            .ToListAsync();

        if (nvs.Count == 0)
            return TraLoi("Cửa hàng của bạn chưa có nhân viên nào.", VaiTroNguoiDung.CuaHangTruong);

        static string TenTrangThai(string? tt) => tt == TrangThaiNhanVien.NghieViec ? "Đã nghỉ" : "Đang làm";

        var sb = new StringBuilder($"Cửa hàng có {nvs.Count} nhân viên:\n");
        foreach (var n in nvs.Take(15))
            sb.AppendLine($"• {n.nguoi_dung.ho_ten} — {HienThi.NhanVaiTro(n.nguoi_dung.vai_tro)} — {TenTrangThai(n.trang_thai)}" +
                          $" — TK: {TrangThaiTaiKhoan.Ten(n.nguoi_dung.trang_thai)}");
        sb.Append("Bạn vào mục Danh sách nhân viên để thêm, sửa hoặc ngừng làm việc.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Tổng quan hôm nay", "Đơn hàng chờ xử lý", "Tồn kho thấp", "Doanh thu" }
        };
    }

    private async Task<KetQuaTroLy> ChiTieuCuaToiAsync(int? maNguoiDung, string? vaiTro)
    {
        if (maNguoiDung is not int ma)
            return TraLoi("Bạn hãy đăng nhập để mình xem tổng chi tiêu và đơn hàng của bạn nhé.", vaiTro);

        var qDon = _db.don_hangs.AsNoTracking().Where(d => d.ma_nguoi_dung == ma);
        var tongDon = await qDon.CountAsync(d => d.trang_thai != TrangThaiDonHang.DaHuy);
        var daGiao = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.DaGiao);
        var chiTieu = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(qDon, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var thangNay = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var chiTieuThang = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong && t.ngay_thanh_toan >= thangNay)
            .Join(qDon, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var sb = new StringBuilder("Chi tiêu của bạn tại Organic:\n");
        sb.AppendLine($"• Tổng chi tiêu đã thanh toán: {HienThi.Tien(chiTieu)}");
        sb.AppendLine($"• Chi tiêu từ đầu tháng: {HienThi.Tien(chiTieuThang)}");
        sb.AppendLine($"• Tổng đơn (không tính hủy): {tongDon} — đã giao: {daGiao}");
        sb.Append("Bạn xem chi tiết từng đơn ở mục Đơn hàng của tôi.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Đơn hàng của tôi", "Lịch sử thanh toán", "Gợi ý rau củ hữu cơ" }
        };
    }

    private static string MatKhauText(string? vaiTro) =>
        "Hiện website chưa có chức năng tự đổi mật khẩu. Nếu quên hoặc muốn đổi mật khẩu, bạn liên hệ quản trị viên: " +
        "Admin vào Quản lý người dùng → Đặt lại mật khẩu (mật khẩu tạm là 123456), sau đó đăng nhập lại. " +
        "Bạn nên đổi mật khẩu riêng khi chức năng cập nhật hồ sơ được bổ sung.";

    private static string QuyenText(string? vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.Admin =>
            "Quản trị viên có quyền toàn hệ thống: quản lý người dùng (duyệt/khóa/đặt lại mật khẩu), cửa hàng, nhà cung cấp, " +
            "sản phẩm, đơn hàng, thanh toán, phiếu nhập, đánh giá và báo cáo doanh thu.",
        VaiTroNguoiDung.CuaHangTruong =>
            "Cửa hàng trưởng quản lý cửa hàng mình: đơn hàng, nhân viên, tồn kho, đánh giá, doanh thu; " +
            "là người duy nhất được tạo và hủy phiếu nhập kho.",
        VaiTroNguoiDung.NhanVienBanHang =>
            "Nhân viên bán hàng xử lý đơn hàng, bán tại quầy, xác nhận thanh toán, xem sản phẩm, tồn kho và đánh giá của cửa hàng.",
        VaiTroNguoiDung.NhanVienKho =>
            "Nhân viên kho xác nhận nhận hàng theo phiếu nhập, cập nhật/kiểm tra tồn kho, xem đơn hàng và sản phẩm của cửa hàng.",
        VaiTroNguoiDung.NhaCungCap =>
            "Nhà cung cấp cập nhật thông tin liên hệ, khai báo kho hàng, xác nhận/từ chối xuất hàng theo phiếu nhập " +
            "và chỉ cung cấp nhóm hàng đúng loại hình đã đăng ký (nông trại, chế biến hoặc thủy sản).",
        _ =>
            "Khách hàng được mua sắm, quản lý giỏ hàng, đặt và hủy đơn khi còn chờ xử lý, xem lịch sử đơn/thanh toán, " +
            "đánh giá sản phẩm đã mua và cập nhật hồ sơ cá nhân."
    };

    private static string KhoaTaiKhoanText(string? vaiTro) =>
        vaiTro == VaiTroNguoiDung.Admin
            ? "Bạn vào Quản lý người dùng, lọc trạng thái “Bị khóa” rồi bấm Mở khóa cho tài khoản cần dùng lại."
            : "Nếu tài khoản của bạn bị khóa, hãy liên hệ quản trị viên để được mở khóa. " +
              "Quản trị viên vào Quản lý người dùng → Mở khóa tài khoản.";

    private async Task<KetQuaTroLy> DoanhThuAsync(int maCuaHang, bool toanChuoi)
    {
        var donHang = _db.don_hangs.AsNoTracking().Where(d => d.trang_thai != TrangThaiDonHang.DaHuy);
        if (!toanChuoi) donHang = donHang.Where(d => d.ma_cua_hang == maCuaHang);

        var tong = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(donHang, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var tuNgay = DateTime.Today.AddDays(-30);
        var tong30 = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(donHang.Where(d => d.ngay_dat >= tuNgay), t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;

        var soDon = await donHang.CountAsync();
        var phamVi = toanChuoi ? "toàn chuỗi" : "cửa hàng của bạn";
        var noiDung = $"Doanh thu đã xác nhận của {phamVi}: {HienThi.Tien(tong)}\n" +
                      $"• 30 ngày gần nhất: {HienThi.Tien(tong30)}\n" +
                      $"• Tổng đơn (không tính đơn hủy): {soDon} đơn\n" +
                      "Bạn có thể xem chi tiết theo ngày và top sản phẩm ở trang Báo cáo doanh thu.";

        return new KetQuaTroLy
        {
            tra_loi = noiDung,
            goi_y = new() { "Đơn hàng chờ xử lý", "Sản phẩm sắp hết", "Tài khoản chờ duyệt" }
        };
    }

    private async Task<KetQuaTroLy> DonHangAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
            return await PhieuNhapAsync(maNguoiDung, vaiTro, maCuaHang);

        // Khách hàng / khách vãng lai chỉ xem được đơn của chính mình.
        if (vaiTro != VaiTroNguoiDung.Admin && !VaiTroNguoiDung.LaNhanVien(vaiTro))
        {
            if (maNguoiDung is not int maKh)
                return TraLoi("Bạn hãy đăng nhập để mình kiểm tra đơn hàng của bạn nhé.", vaiTro);

            var dons = await _db.don_hangs.AsNoTracking().Include(d => d.cua_hang)
                .Where(d => d.ma_nguoi_dung == maKh)
                .OrderByDescending(d => d.ngay_dat).Take(6).ToListAsync();

            if (dons.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = "Bạn chưa có đơn hàng nào. Bạn có thể xem sản phẩm và đặt hàng ngay trên website nhé.",
                    goi_y = new() { "Gợi ý rau củ hữu cơ", "Cửa hàng gần tôi", "Sản phẩm dưới 50k" }
                };

            var sb = new StringBuilder("Đơn hàng gần đây của bạn:\n");
            foreach (var d in dons)
                sb.AppendLine($"• Đơn #{d.ma_don_hang} — {d.ngay_dat:dd/MM/yyyy} — {HienThi.TenTrangThaiDonHang(d.trang_thai)} — {HienThi.Tien(d.tong_tien)} ({d.cua_hang?.ten_cua_hang})");
            sb.Append("Bạn xem chi tiết và hủy đơn (khi còn Chờ xử lý) ở mục Đơn hàng của tôi.");

            return new KetQuaTroLy
            {
                tra_loi = sb.ToString(),
                goi_y = new() { "Đơn hàng của tôi", "Sản phẩm hữu cơ", "Cửa hàng gần tôi" }
            };
        }

        // Nhân viên / quản trị: tổng quan đơn hàng
        var qDon = _db.don_hangs.AsNoTracking();
        if (vaiTro != VaiTroNguoiDung.Admin) qDon = qDon.Where(d => d.ma_cua_hang == maCuaHang);

        var choXuLy = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.ChoXuLy);
        var dangGiao = await qDon.CountAsync(d => d.trang_thai == TrangThaiDonHang.DangGiao);
        var moiNhat = await qDon.Include(d => d.cua_hang).Include(d => d.nguoi_dung).Include(d => d.thanh_toan)
            .Where(d => d.trang_thai == TrangThaiDonHang.ChoXuLy)
            .OrderByDescending(d => d.ngay_dat).Take(5).ToListAsync();

        var nd = new StringBuilder($"Đơn đang chờ xử lý: {choXuLy} — đang giao: {dangGiao}.\n");
        if (moiNhat.Count > 0)
        {
            nd.AppendLine("Đơn chờ xử lý mới nhất (trạng thái đơn: Chờ xử lý):");
            foreach (var d in moiNhat)
                nd.AppendLine($"• #{d.ma_don_hang} — {d.nguoi_dung?.ho_ten ?? "Khách vãng lai"} — Chờ xử lý — {HienThi.Tien(d.tong_tien)}" +
                              $" ({d.cua_hang?.ten_cua_hang})" +
                              $"{(d.thanh_toan != null ? $" — TT {HienThi.TenTrangThaiThanhToan(d.thanh_toan.trang_thai)}" : "")}");
        }
        nd.Append(vaiTro == VaiTroNguoiDung.Admin
            ? "Bạn đang giám sát (chỉ xem), không thực hiện cập nhật đơn hay xác nhận thanh toán."
            : "Vào mục Đơn hàng để cập nhật trạng thái hoặc xác nhận thanh toán.");

        return new KetQuaTroLy
        {
            tra_loi = nd.ToString(),
            goi_y = new() { "Tồn kho thấp", "Phiếu nhập chờ nhận", "Sản phẩm sắp hết", "Doanh thu" }
        };
    }

    private async Task<KetQuaTroLy> ThanhToanAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.Admin)
        {
            var soCho = await _db.thanh_toans.CountAsync(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan);
            var tongCho = await _db.thanh_toans.AsNoTracking()
                .Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
                .Join(_db.don_hangs, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
                .SumAsync(x => (decimal?)x) ?? 0;
            var cho = await _db.thanh_toans.AsNoTracking().Include(t => t.don_hang)
                .Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
                .OrderByDescending(t => t.ngay_thanh_toan).Take(5).ToListAsync();

            var sb = new StringBuilder($"Có {soCho} giao dịch đang chờ xác nhận");
            if (soCho > 0) sb.Append($", tổng {HienThi.Tien(tongCho)}");
            sb.AppendLine(".");
            foreach (var t in cho)
                sb.AppendLine($"• {t.ma_giao_dich} — đơn #{t.ma_don_hang} — {HienThi.Tien(t.don_hang?.tong_tien)}");
            sb.Append("Bạn đang ở chế độ giám sát (chỉ xem), không thực hiện xác nhận thanh toán. Nhân viên cửa hàng xử lý xác nhận ở trang Thanh toán hoặc chi tiết đơn hàng.");

            return new KetQuaTroLy
            {
                tra_loi = sb.ToString(),
                goi_y = new() { "Đơn hàng chờ xử lý", "Doanh thu", "Tài khoản chờ duyệt" }
            };
        }

        if (VaiTroNguoiDung.LaNhanVien(vaiTro))
        {
            var ttTk = await _db.thanh_toans.AsNoTracking()
                .Where(t => t.don_hang.ma_cua_hang == maCuaHang)
                .Select(t => new { t.trang_thai, t.don_hang.tong_tien })
                .ToListAsync();
            var choTt = ttTk.Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan).ToList();
            var tts = await _db.thanh_toans.AsNoTracking().Include(t => t.don_hang)
                .Where(t => t.don_hang.ma_cua_hang == maCuaHang)
                .OrderByDescending(t => t.ngay_thanh_toan).Take(8).ToListAsync();

            var sb = new StringBuilder($"Thanh toán của cửa hàng bạn: chờ xác nhận {choTt.Count} giao dịch");
            if (choTt.Count > 0) sb.Append($", tổng {HienThi.Tien(choTt.Sum(t => t.tong_tien))}");
            sb.AppendLine(".");
            if (tts.Count == 0) sb.AppendLine("Chưa có giao dịch thanh toán nào.");
            else foreach (var t in tts)
                sb.AppendLine($"• Đơn #{t.ma_don_hang} — {HienThi.TenTrangThaiThanhToan(t.trang_thai)} — {HienThi.Tien(t.don_hang?.tong_tien)}");
            sb.Append(vaiTro == VaiTroNguoiDung.NhanVienKho
                ? "Bạn có thể xem thông tin này; nhân viên bán hàng/cửa hàng trưởng xác nhận thanh toán."
                : "Bạn xác nhận thanh toán trong trang Đơn hàng hoặc chi tiết đơn.");

            return new KetQuaTroLy
            {
                tra_loi = sb.ToString(),
                goi_y = new() { "Đơn hàng chờ xử lý", "Tồn kho thấp", "Phiếu nhập chờ nhận" }
            };
        }

        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
            return TraLoi("Bạn là nhà cung cấp nên không có quyền xem giao dịch thanh toán của khách hàng. Bạn có thể xem phiếu nhập và tồn kho của mình.", vaiTro);

        if (maNguoiDung is not int maKh)
            return TraLoi("Bạn hãy đăng nhập để mình kiểm tra giao dịch thanh toán của bạn nhé.", vaiTro);

        var ttsKh = await _db.thanh_toans.AsNoTracking().Include(t => t.don_hang)
            .Where(t => t.don_hang != null && t.don_hang.ma_nguoi_dung == maKh)
            .OrderByDescending(t => t.ngay_thanh_toan).Take(5).ToListAsync();
        if (ttsKh.Count == 0)
            return new KetQuaTroLy
            {
                tra_loi = "Bạn chưa có giao dịch thanh toán nào. Khi đặt hàng, bạn có thể chọn thanh toán khi nhận hàng hoặc chuyển khoản.",
                goi_y = new() { "Đơn hàng của tôi", "Gợi ý rau củ hữu cơ" }
            };

        var sbKh = new StringBuilder("Giao dịch gần đây của bạn:\n");
        foreach (var t in ttsKh)
            sbKh.AppendLine($"• Đơn #{t.ma_don_hang} — {HienThi.TenTrangThaiThanhToan(t.trang_thai)} — {HienThi.Tien(t.don_hang?.tong_tien)}");
        return new KetQuaTroLy { tra_loi = sbKh.ToString(), goi_y = new() { "Đơn hàng của tôi", "Cửa hàng gần tôi" } };
    }

    private async Task<KetQuaTroLy> PhieuNhapAsync(int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
        {
            if (maNguoiDung is not int maNcc)
                return TraLoi("Bạn chưa đăng nhập nên mình chưa xem được phiếu nhập của nhà cung cấp.", vaiTro);

            var soCho = await _db.phieu_nhap_khos.CountAsync(p => p.ma_nha_cung_cap == maNcc && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet);
            var phieus = await _db.phieu_nhap_khos.AsNoTracking().Include(p => p.cua_hang)
                .Where(p => p.ma_nha_cung_cap == maNcc)
                .OrderByDescending(p => p.ngay_tao).Take(6).ToListAsync();

            if (phieus.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = "Hiện chưa có phiếu nhập nào gửi cho bạn.",
                    goi_y = new() { "Tồn kho của tôi", "Gợi ý hải sản", "Sản phẩm sắp hết" }
                };

            var choXacNhan = await _db.phieu_nhap_khos.AsNoTracking().Include(p => p.cua_hang)
                .Where(p => p.ma_nha_cung_cap == maNcc && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet)
                .OrderByDescending(p => p.ngay_tao).Take(5).ToListAsync();

            var sb = new StringBuilder($"Bạn có {soCho} phiếu đang chờ xác nhận xuất hàng.\n");
            if (choXacNhan.Count > 0)
            {
                sb.AppendLine("Phiếu đang chờ bạn xác nhận xuất hàng:");
                foreach (var p in choXacNhan)
                    sb.AppendLine($"• Phiếu #{p.ma_phieu_nhap} — Chờ NCC duyệt — {p.cua_hang?.ten_cua_hang} — {HienThi.Tien(p.tong_tien)}");
            }
            sb.AppendLine("Các phiếu gần đây:");
            foreach (var p in phieus)
                sb.AppendLine($"• Phiếu #{p.ma_phieu_nhap} — {HienThi.TenTrangThaiPhieuNhap(p.trang_thai)} — {p.cua_hang?.ten_cua_hang} — {HienThi.Tien(p.tong_tien)}");
            sb.Append("Vào mục Phiếu nhập để xem chi tiết và xác nhận xuất hàng.");

            return new KetQuaTroLy
            {
                tra_loi = sb.ToString(),
                goi_y = new() { "Tồn kho của tôi", "Gợi ý hải sản", "Sản phẩm sắp hết" }
            };
        }

        if (vaiTro != VaiTroNguoiDung.Admin && !VaiTroNguoiDung.LaNhanVien(vaiTro))
            return TraLoi("Bạn không có quyền xem phiếu nhập kho. Phiếu nhập chỉ dành cho quản trị viên và nhân viên cửa hàng.", vaiTro);

        var q = _db.phieu_nhap_khos.AsNoTracking().Include(p => p.cua_hang).Include(p => p.nha_cung_cap).AsQueryable();
        if (VaiTroNguoiDung.LaNhanVien(vaiTro))
            q = q.Where(p => p.ma_cua_hang == maCuaHang);

        var ds = await q.OrderByDescending(p => p.ngay_tao).Take(8).ToListAsync();
        var choNhan = await q.CountAsync(p => p.trang_thai == TrangThaiPhieuNhap.DaXacNhan);
        var choNhanList = await q.Where(p => p.trang_thai == TrangThaiPhieuNhap.DaXacNhan)
            .OrderByDescending(p => p.ngay_tao).Take(8).ToListAsync();

        if (ds.Count == 0)
            return new KetQuaTroLy
            {
                tra_loi = "Hiện chưa có phiếu nhập nào.",
                goi_y = new() { "Đơn hàng chờ xử lý", "Tồn kho thấp" }
            };

        var nd = new StringBuilder($"Có {choNhan} phiếu NCC đã duyệt đang chờ nhận hàng.\n");
        if (choNhanList.Count > 0)
        {
            nd.AppendLine("Phiếu đang chờ nhận hàng (NCC đã xác nhận xuất, chờ nhân viên kho xác nhận nhập):");
            foreach (var p in choNhanList)
                nd.AppendLine($"• Phiếu #{p.ma_phieu_nhap} — NCC đã duyệt/chờ nhận — {p.nha_cung_cap?.ten_nha_cung_cap} — {p.cua_hang?.ten_cua_hang} — {HienThi.Tien(p.tong_tien)}");
        }
        else nd.AppendLine("Không có phiếu nào đang chờ nhận hàng.");
        nd.AppendLine("Các phiếu gần đây:");
        foreach (var p in ds)
            nd.AppendLine($"• #{p.ma_phieu_nhap} — {HienThi.TenTrangThaiPhieuNhap(p.trang_thai)} — {p.nha_cung_cap?.ten_nha_cung_cap} — {HienThi.Tien(p.tong_tien)}");
        nd.Append(vaiTro == VaiTroNguoiDung.Admin
            ? "Bạn đang giám sát (chỉ xem), không thực hiện xác nhận nhập kho."
            : "Vào mục Phiếu nhập để xem và xác nhận nhập kho.");

        return new KetQuaTroLy
        {
            tra_loi = nd.ToString(),
            goi_y = new() { "Tồn kho thấp", "Đơn hàng chờ xử lý", "Sản phẩm sắp hết" }
        };
    }

    private async Task<KetQuaTroLy> CuaHangAsync(string kd, HashSet<string> tu)
    {
        var ds = await _db.cua_hangs.AsNoTracking()
            .Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.ma_cua_hang).ToListAsync();

        var loc = ds.Where(c => tu.Any(w => w.Length >= 3
                && (KhongDau(c.ten_cua_hang).Contains(w) || KhongDau(c.dia_chi).Contains(w))))
            .ToList();
        if (loc.Count > 0 && loc.Count < ds.Count) ds = loc;

        var sb = new StringBuilder($"Hệ thống có {ds.Count} cửa hàng đang hoạt động:\n");
        foreach (var c in ds.Take(8))
        {
            sb.Append($"• {c.ten_cua_hang} — {c.dia_chi}");
            if (!string.IsNullOrWhiteSpace(c.so_dien_thoai)) sb.Append($" (ĐT: {c.so_dien_thoai})");
            sb.AppendLine();
        }
        sb.Append("Bạn có thể đổi cửa hàng ở thanh “Bạn đang mua tại” phía trên để xem đúng giá và tồn kho.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Gợi ý rau củ hữu cơ", "Sản phẩm dưới 50k", "Nhà cung cấp" }
        };
    }

    private async Task<KetQuaTroLy> NhaCungCapAsync(string kd, HashSet<string> tu)
    {
        var ds = await _db.nha_cung_caps.AsNoTracking().Include(n => n.nguoi_dung)
            .Where(n => n.trang_thai == TrangThaiNhaCungCap.DangHopTac)
            .OrderBy(n => n.ma_nha_cung_cap).ToListAsync();

        var loc = ds.Where(n => tu.Any(w => w.Length >= 3
                && (KhongDau(n.ten_nha_cung_cap).Contains(w)
                    || KhongDau(n.xuat_xu).Contains(w)
                    || KhongDau(LoaiNhaCungCap.Ten(n.loai_nha_cung_cap)).Contains(w)
                    || KhongDau(LoaiNhaCungCap.NhomHang(n.loai_nha_cung_cap)).Contains(w))))
            .ToList();
        if (loc.Count > 0 && loc.Count < ds.Count) ds = loc;

        int DemLoai(string loai) => ds.Count(n => n.loai_nha_cung_cap == loai);
        var sb = new StringBuilder($"Chuỗi đang hợp tác với {ds.Count} nhà cung cấp " +
            $"(nông trại: {DemLoai(LoaiNhaCungCap.NongTrai)}, chế biến: {DemLoai(LoaiNhaCungCap.CheBien)}, thủy sản: {DemLoai(LoaiNhaCungCap.ThuySan)}):\n");
        foreach (var n in ds.Take(8))
            sb.AppendLine($"• {n.ten_nha_cung_cap} — {LoaiNhaCungCap.Ten(n.loai_nha_cung_cap)}, xuất xứ: {n.xuat_xu ?? "đang cập nhật"}");
        sb.Append("Mỗi nhà cung cấp chỉ cung cấp đúng nhóm hàng theo loại hình đã đăng ký.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Gợi ý hải sản", "Gợi ý rau củ", "Cửa hàng gần tôi" }
        };
    }

    private async Task<KetQuaTroLy> TonKhoAsync(int? maNguoiDung, string? vaiTro, int maCuaHang, string kd)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
        {
            if (maNguoiDung is not int maNcc)
                return TraLoi("Bạn chưa đăng nhập nên mình chưa xem được tồn kho nhà cung cấp.", vaiTro);

            var ds = await _db.ton_kho_nha_cung_caps.AsNoTracking().Include(t => t.san_pham)
                .Where(t => t.ma_nha_cung_cap == maNcc)
                .OrderBy(t => t.so_luong).Take(8).ToListAsync();
            if (ds.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = "Bạn chưa khai báo tồn kho. Vào mục Kho hàng để cập nhật số lượng sản phẩm cung cấp.",
                    goi_y = new() { "Sản phẩm sắp hết", "Phiếu nhập chờ tôi xác nhận" }
                };

            var sb = new StringBuilder("Tồn kho của bạn (thấp nhất trước):\n");
            foreach (var t in ds)
                sb.AppendLine($"• {t.san_pham?.ten_san_pham}: {t.so_luong} {t.san_pham?.don_vi_tinh}");
            return new KetQuaTroLy { tra_loi = sb.ToString(), goi_y = new() { "Phiếu nhập chờ tôi xác nhận", "Gợi ý hải sản" } };
        }

        if (vaiTro is VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho)
        {
            var ds = await _db.ton_khos.AsNoTracking().Include(t => t.san_pham)
                .Where(t => t.ma_cua_hang == maCuaHang && t.so_luong_ton <= 5)
                .OrderBy(t => t.so_luong_ton).Take(8).ToListAsync();
            if (ds.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = "Tồn kho tại cửa hàng của bạn đang ổn: không có mặt hàng nào dưới 5 đơn vị.",
                    goi_y = new() { "Đơn hàng chờ xử lý", "Phiếu nhập chờ nhận" }
                };

            var sb = new StringBuilder("Mặt hàng sắp hết tại cửa hàng của bạn:\n");
            foreach (var t in ds)
                sb.AppendLine($"• {t.san_pham?.ten_san_pham}: còn {t.so_luong_ton} {t.san_pham?.don_vi_tinh}");
            sb.Append("Bạn có thể đề xuất cửa hàng trưởng tạo phiếu nhập bổ sung.");
            return new KetQuaTroLy { tra_loi = sb.ToString(), goi_y = new() { "Phiếu nhập chờ nhận", "Đơn hàng chờ xử lý" } };
        }

        // Admin: tổng tồn toàn chuỗi
        if (vaiTro == VaiTroNguoiDung.Admin)
        {
            var tons = await _db.ton_khos.AsNoTracking().Include(t => t.san_pham).ToListAsync();
            var thap = tons.GroupBy(t => t.ma_san_pham)
                .Select(g => new { ten = g.First().san_pham?.ten_san_pham ?? "—", don_vi = g.First().san_pham?.don_vi_tinh, tong = g.Sum(x => x.so_luong_ton) })
                .Where(x => x.tong <= 5)
                .OrderBy(x => x.tong).Take(8).ToList();

            if (thap.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = "Toàn chuỗi không có mặt hàng nào sắp hết (tổng tồn trên 5 đơn vị).",
                    goi_y = new() { "Gợi ý sản phẩm", "Cửa hàng gần tôi" }
                };

            var nd = new StringBuilder("Mặt hàng sắp hết trên toàn chuỗi:\n");
            foreach (var x in thap)
                nd.AppendLine($"• {x.ten}: tổng còn {x.tong} {x.don_vi}");
            return new KetQuaTroLy { tra_loi = nd.ToString(), goi_y = new() { "Gợi ý sản phẩm", "Doanh thu" } };
        }

        // Khách hàng / khách vãng lai: chỉ tồn thấp tại cửa hàng đang chọn (dữ liệu công khai trên trang sản phẩm).
        if (maCuaHang > 0)
        {
            var ch = await _db.cua_hangs.AsNoTracking().FirstOrDefaultAsync(c => c.ma_cua_hang == maCuaHang);
            var ds = await _db.ton_khos.AsNoTracking().Include(t => t.san_pham)
                .Where(t => t.ma_cua_hang == maCuaHang && t.so_luong_ton <= 5)
                .OrderBy(t => t.so_luong_ton).Take(8).ToListAsync();
            var tenCh = ch?.ten_cua_hang ?? $"CH{maCuaHang}";
            if (ds.Count == 0)
                return new KetQuaTroLy
                {
                    tra_loi = $"Tại {tenCh} hiện không có mặt hàng nào dưới 5 đơn vị.",
                    goi_y = new() { "Gợi ý sản phẩm", "Cửa hàng gần tôi" }
                };

            var nd = new StringBuilder($"Mặt hàng sắp hết tại {tenCh}:\n");
            foreach (var t in ds)
                nd.AppendLine($"• {t.san_pham?.ten_san_pham}: còn {t.so_luong_ton} {t.san_pham?.don_vi_tinh}");
            return new KetQuaTroLy { tra_loi = nd.ToString(), goi_y = new() { "Gợi ý sản phẩm", "Cửa hàng gần tôi" } };
        }

        return TraLoi("Bạn hãy chọn cửa hàng ở thanh “Bạn đang mua tại” rồi hỏi lại để mình kiểm tra tồn kho tại cửa hàng đó nhé.", vaiTro);
    }

    private async Task<KetQuaTroLy> SanPhamAsync(string goc, string kd, HashSet<string> tu, string? vaiTro, int maCuaHang)
    {
        var ds = await _db.san_phams.AsNoTracking()
            .Include(p => p.danh_muc).Include(p => p.hinh_anhs).Include(p => p.ton_khos)
            .Where(p => p.trang_thai == TrangThaiSanPham.DangBan)
            .ToListAsync();

        // Ngân sách: "dưới 50k", "dưới 100000"...
        decimal? giaToiDa = null;
        var mGia = Regex.Match(kd, @"duoi\s*(\d+)\s*(k|nghin|ngan)?");
        if (mGia.Success && int.TryParse(mGia.Groups[1].Value, out var so))
        {
            var donVi = mGia.Groups[2].Value;
            giaToiDa = (donVi.Length > 0 || so < 1000) ? so * 1000m : so;
        }
        if (giaToiDa.HasValue) ds = ds.Where(p => p.gia_ban <= giaToiDa.Value).ToList();

        var reNhat = CoCum(kd, "gia re", "re nhat", "tiet kiem", "sinh vien");
        var huuCo = CoCum(kd, "huu co", "organic", "sach");
        var loc = TuKhoaTimKiem(tu);

        int Diem(SanPham p)
        {
            var ten = KhongDau(p.ten_san_pham);
            var dm = KhongDau(p.danh_muc?.ten_danh_muc);
            var mo = KhongDau(p.mo_ta);
            var d = 0;
            foreach (var w in loc)
            {
                if (ten.Contains(w)) d += 3;
                if (dm.Contains(w)) d += 2;
                if (mo.Contains(w)) d += 1;
            }
            if (huuCo && p.la_huu_co == true) d += 2;
            return d;
        }

        var xep = ds.Select(p => new { san_pham = p, diem = Diem(p) }).Where(x => loc.Count == 0 || x.diem > 0).ToList();
        var sapTheoGia = reNhat || (giaToiDa.HasValue && loc.Count == 0);
        if (sapTheoGia)
            xep = xep.OrderBy(x => x.san_pham.gia_ban).ThenByDescending(x => x.diem).ToList();
        else if (loc.Count == 0)
            xep = xep.OrderByDescending(x => x.san_pham.la_huu_co)
                .ThenByDescending(x => x.san_pham.ton_khos.Sum(t => t.so_luong_ton))
                .ThenBy(x => x.san_pham.ten_san_pham).ToList();
        else
            xep = xep.OrderByDescending(x => x.diem).ThenBy(x => x.san_pham.ten_san_pham).ToList();

        var chon = xep.Take(5).Select(x => new SanPhamGoiY(
            x.san_pham.ma_san_pham,
            x.san_pham.ten_san_pham,
            x.san_pham.don_vi_tinh,
            x.san_pham.gia_ban,
            x.san_pham.hinh_chinh,
            x.san_pham.ton_khos.FirstOrDefault(t => t.ma_cua_hang == maCuaHang)?.so_luong_ton ?? 0
        )).ToList();

        if (chon.Count == 0)
            return new KetQuaTroLy
            {
                tra_loi = "Mình chưa tìm thấy sản phẩm phù hợp. Bạn thử từ khóa khác như “rau củ”, “hải sản”, “trái cây”, " +
                          "hoặc “sản phẩm dưới 100k” nhé.",
                goi_y = new() { "Gợi ý rau củ hữu cơ", "Gợi ý hải sản", "Sản phẩm dưới 50k" },
                san_phams = new()
            };

        var sb = new StringBuilder($"Mình gợi ý {chon.Count} sản phẩm phù hợp");
        if (giaToiDa.HasValue) sb.Append($" trong khoảng dưới {HienThi.Tien(giaToiDa)}");
        if (reNhat) sb.Append(" (giá tốt nhất trước)");
        sb.Append(" — giá và tồn kho theo cửa hàng đang chọn. Bấm vào sản phẩm để xem chi tiết nhé.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Sản phẩm hữu cơ", "Sản phẩm dưới 100k", "Cửa hàng gần tôi" },
            san_phams = chon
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

        var ds = await _db.san_phams.AsNoTracking()
            .Where(p => p.trang_thai == TrangThaiSanPham.DangBan)
            .Select(p => new
            {
                p.ten_san_pham,
                danh_muc = p.danh_muc != null ? p.danh_muc.ten_danh_muc : null,
                p.la_huu_co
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
            .Select(p => new { p.ten_san_pham, diem = Diem(p.ten_san_pham, p.danh_muc), p.la_huu_co })
            .Where(x => loc.Count == 0 || x.diem > 0)
            .OrderByDescending(x => x.diem)
            .ThenByDescending(x => x.la_huu_co)
            .ThenBy(x => x.ten_san_pham)
            .Select(x => x.ten_san_pham)
            .Distinct()
            .Take(Math.Clamp(toiDa, 5, 80))
            .ToList();
    }

    /// <summary>Tìm sản phẩm đang bán có tên khớp các từ khoá (dùng cho câu hỏi dinh dưỡng + giá).</summary>
    private async Task<List<SanPhamGoiY>> TimSanPhamTheoTuAsync(HashSet<string> tu, int maCuaHang, int toiDa = 3)
    {
        var loc = TuKhoaTimKiem(tu, 3);
        if (loc.Count == 0) return new();

        var ds = await _db.san_phams.AsNoTracking()
            .Include(p => p.ton_khos)
            .Where(p => p.trang_thai == TrangThaiSanPham.DangBan)
            .ToListAsync();

        int Diem(SanPham p)
        {
            var ten = KhongDau(p.ten_san_pham);
            return loc.Count(w => ten.Contains(w));
        }

        return ds.Select(p => new { p, d = Diem(p) })
            .Where(x => x.d > 0)
            .OrderByDescending(x => x.d)
            .ThenBy(x => x.p.gia_ban)
            .Take(Math.Clamp(toiDa, 1, 6))
            .Select(x => new SanPhamGoiY(
                x.p.ma_san_pham,
                x.p.ten_san_pham,
                x.p.don_vi_tinh,
                x.p.gia_ban,
                x.p.hinh_chinh,
                x.p.ton_khos.FirstOrDefault(t => t.ma_cua_hang == maCuaHang)?.so_luong_ton ?? 0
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
                sb.AppendLine($"- {sp.ten} ({sp.don_vi_tinh}): {sp.gia_ban.ToString("N0")}đ — còn {sp.ton_kho}");
        }

        sb.AppendLine(loiKhuyen);
        sb.Append("Lưu ý: đây là thông tin tham khảo chung, không thay thế tư vấn của bác sĩ/dinh dưỡng viên.");

        return new KetQuaTroLy
        {
            tra_loi = sb.ToString(),
            goi_y = new() { "Gợi ý rau củ hữu cơ", "Gợi ý hải sản", "Gợi ý sản phẩm" },
            san_phams = sanPhams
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
        tra_loi = noiDung,
        goi_y = GoiYTheoVaiTro(vaiTro)
    };

    private static string HelpText(string? vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.Admin =>
            "Mình có thể giúp bạn: tổng quan hệ thống hôm nay, top sản phẩm bán chạy, thống kê tài khoản (tổng, hoạt động, chờ duyệt, bị khóa), doanh thu, đơn hàng, thanh toán, tồn kho, nhà cung cấp và quyền hạn từng vai trò.",
        VaiTroNguoiDung.NhaCungCap =>
            "Mình có thể giúp bạn: tổng quan nhà cung cấp, phiếu nhập chờ xác nhận xuất hàng, tồn kho của bạn, sản phẩm sắp hết, thông tin tài khoản/quyền hạn và gợi ý sản phẩm theo loại hình.",
        VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho =>
            "Mình có thể giúp bạn: tổng quan cửa hàng hôm nay, đơn hàng chờ xử lý, tồn kho thấp, phiếu nhập chờ nhận, danh sách nhân viên (cửa hàng trưởng), doanh thu (cửa hàng trưởng), top sản phẩm bán chạy, quyền hạn và gợi ý sản phẩm.",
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
