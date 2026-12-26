using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Services;

/// <summary>
/// Phần dữ liệu thật xuất từ CSDL để đưa vào ngữ cảnh cho AI.
/// Mỗi vai trò chỉ nhận đúng phạm vi dữ liệu được phép xem (khách: của chính mình + công khai;
/// nhân viên: cửa hàng mình; quản trị: toàn chuỗi; nhà cung cấp: hồ sơ, kho và phiếu của mình).
/// Dữ liệu ổn định (bảng sản phẩm, cửa hàng, danh mục, dữ liệu nghiệp vụ) luôn đặt trước để Ollama
/// tái sử dụng bộ nhớ đệm prompt; phần tra thêm theo câu hỏi/lịch sử đặt sau cùng.
/// </summary>
public partial class TroLyService
{
    private const int DonKhachHienThi = 20;
    private const int DonNhanVienHienThi = 12;
    private const int DonAdminHienThi = 3;
    private const int PhieuHienThi = 10;
    private const int PhieuNhanVienHienThi = 8;
    private const int PhieuAdminHienThi = 2;

    // Nhận diện mã đơn / mã phiếu được nhắc trong câu hỏi hoặc lịch sử (đã bỏ dấu, viết thường).
    private const string MauMaDon =
        @"(?:\b(?:don(?:\s*hang)?|ma\s*don(?:\s*hang)?|order)\s*(?:so|ma)?\s*#?\s*|\b(?:dh|hd)\s*#?\s*)(\d{1,6})\b(?!\s*/|\s*\.\d|\s*,\d)";
    private const string MauMaPhieu =
        @"(?:\b(?:phieu(?:\s*nhap(?:\s*kho)?)?|ma\s*phieu(?:\s*nhap)?)\s*(?:so|ma)?\s*#?\s*|\b(?:mpn|pn)\s*[-#]?\s*)(\d{1,6})\b(?!\s*/|\s*\.\d|\s*,\d)";

    private sealed record SanPhamAi(
        int ma_san_pham,
        string ten_san_pham,
        int ma_danh_muc,
        decimal gia_ban,
        string don_vi_tinh,
        bool? la_huu_co,
        string trang_thai,
        string? mo_ta,
        string? cach_bao_quan,
        DateTime? han_su_dung);

    private sealed record CuaHangAi(
        int ma_cua_hang,
        string ten_cua_hang,
        string dia_chi,
        string? so_dien_thoai,
        string trang_thai);

    /// <summary>
    /// Dựng bản tóm tắt dữ liệu thật từ CSDL cho AI, lọc theo vai trò và người dùng hiện tại.
    /// </summary>
    public async Task<string> DuLieuChoAiAsync(
        string? cauHoi,
        int? maNguoiDung,
        string? vaiTro,
        int maCuaHang,
        IReadOnlyList<LuotTroLy>? lichSu = null)
    {
        var vaiTroHien = vaiTro ?? VaiTroNguoiDung.KhachHang;
        var laAdmin = vaiTroHien == VaiTroNguoiDung.Admin;
        var laNhanVien = VaiTroNguoiDung.LaNhanVien(vaiTroHien);
        var laNcc = vaiTroHien == VaiTroNguoiDung.NhaCungCap;

        var cuaHangs = await _db.cua_hangs.AsNoTracking()
            .OrderBy(c => c.ma_cua_hang)
            .Select(c => new CuaHangAi(c.ma_cua_hang, c.ten_cua_hang, c.dia_chi, c.so_dien_thoai, c.trang_thai))
            .ToListAsync();

        var danhMucs = await _db.danh_muc_san_phams.AsNoTracking()
            .OrderBy(d => d.ma_danh_muc)
            .Select(d => new { d.ma_danh_muc, d.ten_danh_muc })
            .ToListAsync();

        var sanPhams = await _db.san_phams.AsNoTracking()
            .OrderBy(p => p.ma_san_pham)
            .Select(p => new SanPhamAi(
                p.ma_san_pham, p.ten_san_pham, p.ma_danh_muc, p.gia_ban, p.don_vi_tinh,
                p.la_huu_co, p.trang_thai, p.mo_ta, p.cach_bao_quan, p.han_su_dung))
            .ToListAsync();

        var tenDanhMuc = danhMucs.ToDictionary(d => d.ma_danh_muc, d => d.ten_danh_muc);

        // Nhân viên luôn bị giới hạn theo cửa hàng ghi trong hồ sơ nhân viên (không tin cửa hàng đang chọn trên trình duyệt).
        if (laNhanVien && maNguoiDung is int maNv)
        {
            var chNv = await _db.nhan_viens.AsNoTracking()
                .Where(n => n.nguoi_dung.ma_nguoi_dung == maNv)
                .Select(n => (int?)n.ma_cua_hang)
                .FirstOrDefaultAsync();
            if (chNv.HasValue) maCuaHang = chNv.Value;
        }

        NhaCungCap? ncc = null;
        if (laNcc && maNguoiDung is int maNccNd)
        {
            ncc = await _db.nha_cung_caps.AsNoTracking().Include(n => n.nguoi_dung)
                .FirstOrDefaultAsync(n => n.nguoi_dung.ma_nguoi_dung == maNccNd);
        }

        var danhMucNcc = ncc == null ? Array.Empty<int>() : LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap);
        var spNcc = laNcc
            ? sanPhams.Where(p => danhMucNcc.Contains(p.ma_danh_muc)).ToList()
            : new List<SanPhamAi>();

        var tonNccTheo = new Dictionary<int, int>();
        if (laNcc && ncc != null)
        {
            tonNccTheo = await _db.ton_kho_nha_cung_caps.AsNoTracking()
                .Where(t => t.ma_nha_cung_cap == ncc.ma_nha_cung_cap)
                .ToDictionaryAsync(t => t.ma_san_pham, t => t.so_luong);
        }

        Dictionary<int, Dictionary<int, int>> tonTheo;
        var dsCh = new List<int>();
        if (laNcc)
        {
            tonTheo = new();
        }
        else
        {
            var qTon = _db.ton_khos.AsNoTracking();
            if (laNhanVien) qTon = qTon.Where(t => t.ma_cua_hang == maCuaHang);
            var tonKhos = await qTon
                .Select(t => new { t.ma_cua_hang, t.ma_san_pham, t.so_luong_ton })
                .ToListAsync();

            tonTheo = tonKhos
                .GroupBy(t => t.ma_san_pham)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(x => x.ma_cua_hang).ToDictionary(x => x.Key, x => x.Sum(y => y.so_luong_ton)));

            dsCh = laNhanVien
                ? new List<int> { maCuaHang }
                : cuaHangs.Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
                    .Select(c => c.ma_cua_hang).ToList();
        }

        var sb = new StringBuilder();
        sb.AppendLine($"DỮ LIỆU THẬT TỪ CSDL Organic (vai trò: {VaiTroNguoiDung.Ten(vaiTroHien)}):");
        if (laNhanVien)
            sb.AppendLine($"PHẠM VI: CHỈ cửa hàng {HienThi.MaCuaHang(maCuaHang)} bên dưới; KHÔNG có dữ liệu cửa hàng khác.");
        else if (laNcc && ncc != null)
            sb.AppendLine($"PHẠM VI: CHỈ nhà cung cấp {HienThi.MaNhaCungCap(ncc.ma_nha_cung_cap)} ({ncc.ten_nha_cung_cap}); không có đơn hàng khách/doanh thu/cửa hàng.");
        else if (!laAdmin)
            sb.AppendLine("PHẠM VI: chỉ dữ liệu của chính bạn và dữ liệu công khai sản phẩm/cửa hàng.");
        else
            sb.AppendLine("PHẠM VI: toàn chuỗi; không có mật khẩu/API key.");

        var dsChHien = laNhanVien
            ? cuaHangs.Where(c => c.ma_cua_hang == maCuaHang).ToList()
            : laAdmin ? cuaHangs : cuaHangs.Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong).ToList();
        if (dsChHien.Count == 0) dsChHien = cuaHangs;

        sb.Append(laNhanVien ? "Cửa hàng nhân viên đang làm (chỉ dùng cửa hàng này): " : "Cửa hàng: ");
        sb.AppendLine(string.Join("; ", dsChHien.Select(c =>
            $"{HienThi.MaCuaHang(c.ma_cua_hang)}={c.ten_cua_hang} ({c.dia_chi.Trim()}" +
            $"{(string.IsNullOrWhiteSpace(c.so_dien_thoai) ? "" : ", ĐT " + c.so_dien_thoai)}" +
            $"{(c.trang_thai == TrangThaiCuaHang.HoatDong ? "" : ", tạm ngưng")})")));

        if (!laNcc && !laNhanVien)
        {
            var chon = cuaHangs.FirstOrDefault(c => c.ma_cua_hang == maCuaHang);
            if (chon != null)
                sb.AppendLine($"Cửa hàng người dùng đang chọn: {HienThi.MaCuaHang(chon.ma_cua_hang)} - {chon.ten_cua_hang}.");
        }

        sb.AppendLine("Danh mục: " + string.Join("; ", danhMucs.Select(d => $"{HienThi.MaDanhMuc(d.ma_danh_muc)}={d.ten_danh_muc}")));

        if (laNcc)
        {
            sb.AppendLine("Sản phẩm thuộc nhóm hàng được phép cung cấp (mã|tên|DM|giá VND|đơn vị|hữu cơ (*=có, -=không)|trạng thái|tồn NCC khai báo):");
            foreach (var p in spNcc)
            {
                var ton = tonNccTheo.TryGetValue(p.ma_san_pham, out var sl) ? sl : 0;
                sb.Append(HienThi.MaSanPham(p.ma_san_pham)).Append('|')
                  .Append(p.ten_san_pham).Append('|')
                  .Append(HienThi.MaDanhMuc(p.ma_danh_muc)).Append('|')
                  .Append(p.gia_ban.ToString("0", CultureInfo.InvariantCulture)).Append('|')
                  .Append(p.don_vi_tinh).Append('|')
                  .Append(p.la_huu_co == true ? "*" : "-").Append('|')
                  .Append(p.trang_thai != TrangThaiSanPham.DangBan
                      ? "ngừng bán"
                      : (HanSuDung.DaHetHan(p.han_su_dung) ? "hết hạn" : "đang bán")).Append('|')
                  .AppendLine(ton.ToString());
            }
        }
        else
        {
            sb.AppendLine("Sản phẩm đang bán (mã SP|tên|DM|giá VND|đơn vị|hữu cơ (*=có, -=không)|tồn theo "
                          + string.Join("/", dsCh.Select(m => HienThi.MaCuaHang(m))) + "):");

            foreach (var p in sanPhams.Where(p => p.trang_thai == TrangThaiSanPham.DangBan && HanSuDung.ConHan(p.han_su_dung)))
            {
                var theoCh = tonTheo.TryGetValue(p.ma_san_pham, out var d) ? d : new Dictionary<int, int>();
                var ton = string.Join("/", dsCh.Select(m => theoCh.TryGetValue(m, out var sl) ? sl : 0));
                sb.Append(HienThi.MaSanPham(p.ma_san_pham)).Append('|')
                  .Append(p.ten_san_pham).Append('|')
                  .Append(HienThi.MaDanhMuc(p.ma_danh_muc)).Append('|')
                  .Append(p.gia_ban.ToString("0", CultureInfo.InvariantCulture)).Append('|')
                  .Append(p.don_vi_tinh).Append('|')
                  .Append(p.la_huu_co == true ? "*" : "-").Append('|')
                  .AppendLine(ton);
            }

            var ngungBan = sanPhams.Where(p => p.trang_thai != TrangThaiSanPham.DangBan || HanSuDung.DaHetHan(p.han_su_dung)).ToList();
            if (ngungBan.Count > 0)
                sb.AppendLine("Sản phẩm NGỪNG BÁN / HẾT HẠN (không còn bán): "
                              + string.Join("; ", ngungBan.Select(p => $"{HienThi.MaSanPham(p.ma_san_pham)} {p.ten_san_pham} ({HienThi.MaDanhMuc(p.ma_danh_muc)})")));
        }

        // Phần nghiệp vụ theo vai trò (dữ liệu ổn định, đặt trước phần tra thêm theo câu hỏi để tái sử dụng cache prompt).
        switch (vaiTroHien)
        {
            case VaiTroNguoiDung.Admin:
                await PhanQuanTriChoAiAsync(sb, maNguoiDung);
                break;
            case VaiTroNguoiDung.NhaCungCap:
                await PhanNhaCungCapChoAiAsync(sb, ncc);
                break;
            case VaiTroNguoiDung.CuaHangTruong:
            case VaiTroNguoiDung.NhanVienBanHang:
            case VaiTroNguoiDung.NhanVienKho:
                await PhanNhanVienChoAiAsync(sb, maNguoiDung, vaiTroHien, maCuaHang);
                break;
            default:
                await PhanKhachHangChoAiAsync(sb, maNguoiDung);
                break;
        }

        // Ghép câu hỏi hiện tại + lịch sử gần đây để nhận diện sản phẩm/mã đơn/mã phiếu đang được nhắc tới.
        var vanBan = new StringBuilder(cauHoi ?? string.Empty);
        foreach (var luot in (lichSu ?? Array.Empty<LuotTroLy>()).TakeLast(4))
            vanBan.Append(' ').Append(luot.content ?? string.Empty);
        var kd = KhongDau(vanBan.ToString());

        var nguonChiTiet = laNcc ? spNcc : sanPhams;
        var coMaPhieu = TimMaTheoMau(kd, MauMaPhieu).Count > 0;
        var tu = TuKhoaTimKiem(TrichTuKhoa(kd))
            .Where(w => w is not ("don" or "phieu" or "chi" or "tiet"))
            .Where(w => !(coMaPhieu && w is "nhap" or "kho" or "xuat"))
            .ToList();
        if (tu.Count > 0 && nguonChiTiet.Count > 0)
        {
            var lienQuan = nguonChiTiet
                .Select(p => new
                {
                    sp = p,
                    diem = tu.Sum(w =>
                    {
                        var ten = KhongDau(p.ten_san_pham);
                        var dm = KhongDau(tenDanhMuc.TryGetValue(p.ma_danh_muc, out var td) ? td : "");
                        var d = 0;
                        if (ten.Contains(w)) d += 3;
                        if (dm.Contains(w)) d += 1;
                        return d;
                    })
                })
                .Where(x => x.diem > 0)
                .OrderByDescending(x => x.diem)
                .ThenBy(x => x.sp.ma_san_pham)
                .Take(3)
                .Select(x => x.sp)
                .ToList();

            if (lienQuan.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Chi tiết sản phẩm liên quan tới câu hỏi:");
                foreach (var p in lienQuan.Take(1))
                {
                    var chiTiet = new List<string>();
                    var moTa = Gon(p.mo_ta, 100);
                    var baoQuan = Gon(p.cach_bao_quan, 60);
                    if (moTa.Length > 0) chiTiet.Add("mô tả: " + moTa);
                    if (baoQuan.Length > 0) chiTiet.Add("bảo quản: " + baoQuan);
                    if (p.han_su_dung.HasValue) chiTiet.Add("HSD: " + p.han_su_dung.Value.ToString("dd/MM/yyyy"));
                    sb.AppendLine($"{HienThi.MaSanPham(p.ma_san_pham)} {p.ten_san_pham}: " +
                                  (chiTiet.Count > 0 ? string.Join("; ", chiTiet) : "chưa có mô tả/bảo quản/hạn sử dụng"));
                }
            }
        }

        // Tra thêm đúng thực thể được nhắc tới, luôn giới hạn trong phạm vi quyền của vai trò.
        await BoSungDonTheoCauHoiAsync(sb, kd, vaiTroHien, maNguoiDung, maCuaHang);
        await BoSungPhieuTheoCauHoiAsync(sb, kd, vaiTroHien, maCuaHang, ncc);

        return sb.ToString().TrimEnd();
    }

    // ================= Khách hàng =================

    private async Task PhanKhachHangChoAiAsync(StringBuilder sb, int? maNguoiDung)
    {
        sb.AppendLine();
        if (maNguoiDung is not int ma)
        {
            sb.AppendLine("THÔNG TIN KHÁCH HÀNG: chưa đăng nhập, không có dữ liệu cá nhân.");
            return;
        }

        var nd = await _db.nguoi_dungs.AsNoTracking().FirstOrDefaultAsync(n => n.ma_nguoi_dung == ma);
        if (nd == null)
        {
            sb.AppendLine("THÔNG TIN KHÁCH HÀNG: không tìm thấy tài khoản của bạn.");
            return;
        }

        var diaChi = Gon(nd.dia_chi, 100);
        sb.AppendLine("HỒ SƠ KHÁCH HÀNG (chỉ dữ liệu của chính bạn):");
        sb.AppendLine($"• {nd.ho_ten} | {nd.email} | SĐT: {nd.so_dien_thoai ?? "-"} | Địa chỉ: {(diaChi.Length > 0 ? diaChi : "-")} " +
                      $"| {TrangThaiTaiKhoan.Ten(nd.trang_thai)} | tham gia {nd.ngay_tao:dd/MM/yyyy}");

        var donTk = await _db.don_hangs.AsNoTracking()
            .Where(d => d.ma_nguoi_dung == ma)
            .Select(d => new { d.trang_thai, d.tong_tien })
            .ToListAsync();

        var dons = await _db.don_hangs.AsNoTracking()
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham)
            .Include(d => d.thanh_toan)
            .Where(d => d.ma_nguoi_dung == ma)
            .OrderByDescending(d => d.ngay_dat)
            .Take(DonKhachHienThi)
            .ToListAsync();

        var chiTieu = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong && t.don_hang.ma_nguoi_dung == ma)
            .SumAsync(t => (decimal?)t.don_hang.tong_tien) ?? 0;

        sb.AppendLine($"ĐƠN HÀNG CỦA BẠN (chỉ đơn của chính bạn; tổng {donTk.Count} đơn, đã giao {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaGiao)}, " +
                      $"tổng chi tiêu đã thanh toán: {TienAi(chiTieu)}; dạng: mã | ngày giờ | cửa hàng | trạng thái | tổng | thanh toán | SP):");
        if (dons.Count == 0) sb.AppendLine("• Bạn chưa có đơn hàng nào.");
        else
        {
            foreach (var d in dons) sb.AppendLine(DongDonHangAi(d, hienKhach: false, hienCuaHang: true));
            if (donTk.Count > dons.Count) sb.AppendLine($"• (Chỉ hiển thị {DonKhachHienThi} đơn gần nhất.)");
        }

        var tts = await _db.thanh_toans.AsNoTracking()
            .Include(t => t.don_hang)
            .Where(t => t.don_hang.ma_nguoi_dung == ma)
            .OrderByDescending(t => t.ngay_thanh_toan)
            .Take(15)
            .ToListAsync();

        sb.AppendLine($"THANH TOÁN CỦA BẠN ({tts.Count} giao dịch gần nhất):");
        if (tts.Count == 0) sb.AppendLine("• Chưa có giao dịch thanh toán nào.");
        else foreach (var t in tts) sb.AppendLine(DongThanhToanAi(t));

        var tuongTacs = await _db.san_pham_nguoi_dungs.AsNoTracking()
            .Include(x => x.san_pham)
            .Where(x => x.ma_nguoi_dung == ma)
            .OrderByDescending(x => x.ngay_tao)
            .ToListAsync();

        var gio = tuongTacs.Where(x => x.loai_tuong_tac == TuongTac.GioHang).ToList();
        var thich = tuongTacs.Where(x => x.loai_tuong_tac == TuongTac.YeuThich).ToList();

        sb.AppendLine("GIỎ HÀNG HIỆN TẠI: " + (gio.Count == 0
            ? "(trống)"
            : string.Join("; ", gio.Select(x => $"{x.san_pham?.ten_san_pham} x{x.so_luong ?? 0}"))));

        sb.AppendLine("SẢN PHẨM YÊU THÍCH: " + (thich.Count == 0
            ? "(chưa có)"
            : string.Join("; ", thich.Select(x => x.san_pham?.ten_san_pham))));

        var dgs = await _db.danh_gia_san_phams.AsNoTracking()
            .Include(d => d.san_pham)
            .Where(d => d.ma_nguoi_dung == ma)
            .OrderByDescending(d => d.ngay_danh_gia)
            .Take(8)
            .ToListAsync();

        sb.AppendLine("ĐÁNH GIÁ CỦA BẠN:");
        if (dgs.Count == 0) sb.AppendLine("• Bạn chưa viết đánh giá nào.");
        else
        {
            foreach (var d in dgs)
            {
                var dong = $"• {d.ngay_danh_gia:dd/MM/yyyy} | {d.san_pham?.ten_san_pham} | {d.so_sao}★ | " +
                           $"{(d.trang_thai == TrangThaiDanhGia.HienThi ? "đang hiển thị" : "đang bị ẩn")} | " +
                           $"\"{Gon(d.noi_dung, 90)}\"";
                if (!string.IsNullOrWhiteSpace(d.phan_hoi)) dong += $" | phản hồi cửa hàng: \"{Gon(d.phan_hoi, 80)}\"";
                if (!string.IsNullOrWhiteSpace(d.phan_hoi_khach)) dong += $" | phản hồi của bạn: \"{Gon(d.phan_hoi_khach, 80)}\"";
                sb.AppendLine(dong);
            }
        }
    }

    // ================= Nhân viên cửa hàng =================

    private async Task PhanNhanVienChoAiAsync(StringBuilder sb, int? maNguoiDung, string? vaiTro, int maCuaHang)
    {
        sb.AppendLine();
        sb.AppendLine("KHU VỰC LÀM VIỆC CỦA NHÂN VIÊN (chỉ dữ liệu cửa hàng của bạn):");

        NhanVien? nv = null;
        if (maNguoiDung is int ma)
        {
            nv = await _db.nhan_viens.AsNoTracking()
                .Include(n => n.nguoi_dung)
                .Include(n => n.cua_hang)
                .FirstOrDefaultAsync(n => n.nguoi_dung.ma_nguoi_dung == ma);
        }

        if (nv != null)
        {
            var nd = nv.nguoi_dung;
            sb.AppendLine($"• Nhân viên {HienThi.MaNhanVien(nv.ma_nhan_vien)}: {nd.ho_ten} | {VaiTroNguoiDung.Ten(nd.vai_tro)} | chức vụ: {nv.chuc_vu ?? "-"} | " +
                          $"{(nv.trang_thai == TrangThaiNhanVien.NghieViec ? "đã nghỉ" : "đang làm")} | {nd.email} | SĐT: {nd.so_dien_thoai ?? "-"}");
        }
        else
        {
            sb.AppendLine("• Chưa xác định được hồ sơ nhân viên.");
        }

        var ch = nv?.cua_hang ?? await _db.cua_hangs.AsNoTracking().FirstOrDefaultAsync(c => c.ma_cua_hang == maCuaHang);
        if (ch != null)
            sb.AppendLine($"• Cửa hàng {HienThi.MaCuaHang(ch.ma_cua_hang)} {ch.ten_cua_hang} | {ch.dia_chi.Trim()} | ĐT: {ch.so_dien_thoai ?? "-"} | " +
                          $"{(ch.trang_thai == TrangThaiCuaHang.HoatDong ? "đang hoạt động" : "tạm ngưng")}");

        if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
        {
            var nvs = await _db.nhan_viens.AsNoTracking()
                .Where(n => n.ma_cua_hang == maCuaHang)
                .OrderBy(n => n.nguoi_dung.ho_ten)
                .Select(n => new
                {
                    ten = n.nguoi_dung.ho_ten,
                    vai_tro = n.nguoi_dung.vai_tro,
                    n.trang_thai,
                    tk = n.nguoi_dung.trang_thai
                })
                .ToListAsync();

            sb.AppendLine($"NHÂN VIÊN CỬA HÀNG ({nvs.Count}):");
            foreach (var n in nvs.Take(30))
                sb.AppendLine($"• {n.ten} | {HienThi.NhanVaiTro(n.vai_tro)} | " +
                              $"{(n.trang_thai == TrangThaiNhanVien.NghieViec ? "đã nghỉ" : "đang làm")} | " +
                              $"TK: {TrangThaiTaiKhoan.Ten(n.tk)}");
            if (nvs.Count > 30) sb.AppendLine($"• (Chỉ hiển thị 30/{nvs.Count} nhân viên.)");
        }

        // Đơn hàng của cửa hàng
        var donTk = await _db.don_hangs.AsNoTracking()
            .Where(d => d.ma_cua_hang == maCuaHang)
            .Select(d => new { d.trang_thai, d.tong_tien, d.ngay_dat })
            .ToListAsync();
        var dons = await _db.don_hangs.AsNoTracking()
            .Include(d => d.nguoi_dung)
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham)
            .Include(d => d.thanh_toan)
            .Where(d => d.ma_cua_hang == maCuaHang)
            .OrderByDescending(d => d.ngay_dat)
            .Take(DonNhanVienHienThi)
            .ToListAsync();

        var homNay = DateTime.Today;
        var donHomNay = donTk.Where(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy).ToList();

        sb.AppendLine($"ĐƠN HÀNG CỦA CỬA HÀNG (tối đa {DonNhanVienHienThi} gần nhất / tổng {donTk.Count}; dạng: mã | ngày giờ | khách | trạng thái | tổng | thanh toán | SP):");
        sb.AppendLine($"• Tóm tắt: chờ xử lý {donTk.Count(d => d.trang_thai == TrangThaiDonHang.ChoXuLy)} | " +
                      $"đã xác nhận {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaXacNhan)} | " +
                      $"đang giao {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DangGiao)} | " +
                      $"đã giao {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaGiao)} | " +
                      $"đã hủy {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaHuy)} | " +
                      $"hôm nay: {donHomNay.Count} đơn, tổng {TienAi(donHomNay.Sum(d => d.tong_tien))}.");
        if (dons.Count == 0) sb.AppendLine("• Cửa hàng chưa có đơn hàng nào.");
        else foreach (var d in dons) sb.AppendLine(DongDonHangAi(d, hienKhach: true, hienCuaHang: false));
        if (donTk.Count > dons.Count) sb.AppendLine($"• (Chỉ hiển thị {DonNhanVienHienThi} đơn gần nhất.)");

        // Thanh toán của cửa hàng
        var ttTk = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.don_hang.ma_cua_hang == maCuaHang)
            .Select(t => new { t.trang_thai, t.don_hang.tong_tien })
            .ToListAsync();
        var tts = await _db.thanh_toans.AsNoTracking()
            .Include(t => t.don_hang)
            .Where(t => t.don_hang.ma_cua_hang == maCuaHang)
            .OrderByDescending(t => t.ngay_thanh_toan)
            .Take(8)
            .ToListAsync();

        var choTt = ttTk.Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan).ToList();
        sb.AppendLine($"THANH TOÁN CỦA CỬA HÀNG: chờ xác nhận {choTt.Count} giao dịch ({TienAi(choTt.Sum(t => t.tong_tien))}) / tổng {ttTk.Count}; 8 giao dịch gần nhất:");
        if (tts.Count == 0) sb.AppendLine("• Chưa có giao dịch thanh toán.");
        else foreach (var t in tts) sb.AppendLine(DongThanhToanAi(t));

        // Phiếu nhập của cửa hàng
        var phieus = await _db.phieu_nhap_khos.AsNoTracking()
            .Include(p => p.nha_cung_cap)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .Where(p => p.ma_cua_hang == maCuaHang)
            .OrderByDescending(p => p.ngay_tao)
            .Take(PhieuNhanVienHienThi)
            .ToListAsync();

        sb.AppendLine($"PHIẾU NHẬP CỦA CỬA HÀNG ({phieus.Count} phiếu gần nhất; dạng: mã | ngày tạo | NCC | trạng thái | tổng | SP(YC/xuất/nhận)):");
        if (phieus.Count == 0) sb.AppendLine("• Cửa hàng chưa có phiếu nhập nào.");
        else foreach (var p in phieus) sb.AppendLine(DongPhieuNhapAi(p, hienCuaHang: false, hienNcc: true));

        // Tồn kho thấp tại cửa hàng
        var thap = await _db.ton_khos.AsNoTracking()
            .Where(t => t.ma_cua_hang == maCuaHang && t.so_luong_ton <= 5)
            .OrderBy(t => t.so_luong_ton).ThenBy(t => t.ma_san_pham)
            .Select(t => new { t.ma_san_pham, t.so_luong_ton, ten = t.san_pham.ten_san_pham })
            .Take(30)
            .ToListAsync();

        sb.AppendLine("TỒN KHO THẤP TẠI CỬA HÀNG (chỉ các mặt hàng tồn ≤5, không lấy sản phẩm khác):");
        if (thap.Count == 0) sb.AppendLine("- Không có mặt hàng nào ≤5.");
        else foreach (var t in thap) sb.AppendLine($"- {HienThi.MaSanPham(t.ma_san_pham)} {t.ten}: còn {t.so_luong_ton}");

        // Top bán chạy tại cửa hàng
        var top = await _db.chi_tiet_don_hangs.AsNoTracking()
            .Where(c => c.don_hang.ma_cua_hang == maCuaHang && c.don_hang.trang_thai != TrangThaiDonHang.DaHuy)
            .GroupBy(c => c.ma_san_pham)
            .Select(g => new { ma_sp = g.Key, so_luong = g.Sum(x => x.so_luong) })
            .OrderByDescending(x => x.so_luong)
            .Take(5)
            .ToListAsync();

        if (top.Count > 0)
        {
            var ids = top.Select(x => x.ma_sp).ToList();
            var tenSp = await _db.san_phams.AsNoTracking()
                .Where(p => ids.Contains(p.ma_san_pham))
                .Select(p => new { p.ma_san_pham, p.ten_san_pham, p.don_vi_tinh })
                .ToDictionaryAsync(p => p.ma_san_pham);

            var dsTop = top.Select(x =>
            {
                tenSp.TryGetValue(x.ma_sp, out var sp);
                return $"{sp?.ten_san_pham ?? HienThi.MaSanPham(x.ma_sp)} x{x.so_luong} {sp?.don_vi_tinh}";
            });
            sb.AppendLine("TOP SẢN PHẨM BÁN CHẠY TẠI CỬA HÀNG: " + string.Join("; ", dsTop));
        }

        // Doanh thu chỉ cửa hàng trưởng xem
        if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
        {
            var donQ = _db.don_hangs.AsNoTracking()
                .Where(d => d.ma_cua_hang == maCuaHang && d.trang_thai != TrangThaiDonHang.DaHuy);
            var tong = await _db.thanh_toans.AsNoTracking()
                .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
                .Join(donQ, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
                .SumAsync(x => (decimal?)x) ?? 0;
            var tuNgay = DateTime.Today.AddDays(-30);
            var tong30 = await _db.thanh_toans.AsNoTracking()
                .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
                .Join(donQ.Where(d => d.ngay_dat >= tuNgay), t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
                .SumAsync(x => (decimal?)x) ?? 0;
            sb.AppendLine($"DOANH THU CỬA HÀNG (đã thanh toán, đơn không hủy): tổng {TienAi(tong)} | 30 ngày gần nhất {TienAi(tong30)}.");
        }

        // Đánh giá sản phẩm đang hiển thị
        var dgs = await _db.danh_gia_san_phams.AsNoTracking()
            .Include(d => d.san_pham)
            .Include(d => d.nguoi_dung)
            .Where(d => d.trang_thai == TrangThaiDanhGia.HienThi)
            .OrderByDescending(d => d.ngay_danh_gia)
            .Take(4)
            .ToListAsync();

        sb.AppendLine("ĐÁNH GIÁ SẢN PHẨM ĐANG HIỂN THỊ (4 mới nhất):");
        if (dgs.Count == 0) sb.AppendLine("• Chưa có đánh giá nào.");
        else
        {
            foreach (var d in dgs)
            {
                var dong = $"• {d.ngay_danh_gia:dd/MM/yyyy} | {d.san_pham?.ten_san_pham} | {d.so_sao}★ | " +
                           $"KH {d.nguoi_dung?.ho_ten} | \"{Gon(d.noi_dung, 60)}\"";
                if (!string.IsNullOrWhiteSpace(d.phan_hoi)) dong += $" | PH: \"{Gon(d.phan_hoi, 60)}\"";
                sb.AppendLine(dong);
            }
        }
    }

    // ================= Quản trị viên =================

    private async Task PhanQuanTriChoAiAsync(StringBuilder sb, int? maNguoiDung)
    {
        sb.AppendLine();
        sb.AppendLine("KHU VỰC QUẢN TRỊ VIÊN (toàn chuỗi, không có mật khẩu):");

        if (maNguoiDung is int ma)
        {
            var admin = await _db.nguoi_dungs.AsNoTracking()
                .Where(n => n.ma_nguoi_dung == ma)
                .Select(n => new { n.ho_ten })
                .FirstOrDefaultAsync();
            if (admin != null) sb.AppendLine($"• QTV đang trò chuyện: {admin.ho_ten}");
        }

        var nccs = await _db.nha_cung_caps.AsNoTracking().Include(n => n.nguoi_dung)
            .OrderBy(n => n.ma_nha_cung_cap).ToListAsync();

        var users = await _db.nguoi_dungs.AsNoTracking()
            .OrderBy(n => n.ma_nguoi_dung)
            .Select(n => new
            {
                n.ma_nguoi_dung,
                n.ho_ten,
                n.email,
                n.so_dien_thoai,
                n.vai_tro,
                n.trang_thai
            })
            .ToListAsync();

        var nvTheoNguoi = (await _db.nhan_viens.AsNoTracking()
                .Select(n => new { ma_nd = n.nguoi_dung.ma_nguoi_dung, n.ma_cua_hang })
                .ToListAsync())
            .GroupBy(x => x.ma_nd)
            .ToDictionary(g => g.Key, g => g.First().ma_cua_hang);

        var nccTheoNguoi = nccs
            .Where(n => n.nguoi_dung != null)
            .GroupBy(n => n.nguoi_dung.ma_nguoi_dung)
            .ToDictionary(g => g.Key, g => g.First());

        var donTk = await _db.don_hangs.AsNoTracking()
            .Select(d => new { d.trang_thai, d.tong_tien, d.ngay_dat })
            .ToListAsync();

        var homNay = DateTime.Today;
        var donHomNay = donTk.Where(d => d.ngay_dat >= homNay && d.trang_thai != TrangThaiDonHang.DaHuy).ToList();

        var soCuaHang = await _db.cua_hangs.CountAsync(c => c.trang_thai == TrangThaiCuaHang.HoatDong);
        var soSpDangBan = await _db.san_phams.CountAsync(p => p.trang_thai == TrangThaiSanPham.DangBan
            && (p.han_su_dung == null || p.han_su_dung >= homNay));
        var soSpHetHan = await _db.san_phams.CountAsync(p => p.trang_thai == TrangThaiSanPham.DangBan
            && p.han_su_dung != null && p.han_su_dung < homNay);
        var soThanhToanCho = await _db.thanh_toans.CountAsync(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan);
        var soThanhToan = await _db.thanh_toans.CountAsync();
        var soPhieuChoNhan = await _db.phieu_nhap_khos.CountAsync(p => p.trang_thai == TrangThaiPhieuNhap.DaXacNhan);
        var soPhieu = await _db.phieu_nhap_khos.CountAsync();
        var soDanhGia = await _db.danh_gia_san_phams.CountAsync();
        var soDanhGiaAn = await _db.danh_gia_san_phams.CountAsync(d => d.trang_thai == TrangThaiDanhGia.An);
        var soBaiViet = await _db.bai_viets.CountAsync();

        var donQ = _db.don_hangs.AsNoTracking().Where(d => d.trang_thai != TrangThaiDonHang.DaHuy);
        var doanhThu = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(donQ, t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;
        var tuNgay = DateTime.Today.AddDays(-30);
        var doanhThu30 = await _db.thanh_toans.AsNoTracking()
            .Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(donQ.Where(d => d.ngay_dat >= tuNgay), t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;

        sb.AppendLine($"TỔNG QUAN: {soCuaHang} CH hoạt động | NCC hợp tác {nccs.Count(n => n.trang_thai == TrangThaiNhaCungCap.DangHopTac)}/{nccs.Count} | SP đang bán {soSpDangBan} (hết hạn {soSpHetHan}) | " +
                      $"TK {users.Count} (HĐ {users.Count(n => n.trang_thai == TrangThaiTaiKhoan.HoatDong)}, chờ duyệt {users.Count(n => n.trang_thai == TrangThaiTaiKhoan.ChoDuyet)}, khóa {users.Count(n => n.trang_thai == TrangThaiTaiKhoan.BiKhoa)}).");
        sb.AppendLine($"• Đơn {donTk.Count} (CX {donTk.Count(d => d.trang_thai == TrangThaiDonHang.ChoXuLy)}, XN {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaXacNhan)}, " +
                      $"DG {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DangGiao)}, ĐG {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaGiao)}, H {donTk.Count(d => d.trang_thai == TrangThaiDonHang.DaHuy)}; " +
                      $"hôm nay {donHomNay.Count}/{TienAi(donHomNay.Sum(d => d.tong_tien))}) | DT đã TT (đơn không hủy): {TienAi(doanhThu)}, 30 ngày {TienAi(doanhThu30)}.");
        sb.AppendLine($"• TT chờ xác nhận {soThanhToanCho}/{soThanhToan} | phiếu chờ nhận {soPhieuChoNhan}/{soPhieu} | ĐG ẩn {soDanhGiaAn}/{soDanhGia} | blog {soBaiViet}.");

        sb.AppendLine($"NGƯỜI DÙNG ({users.Count}; không mật khẩu; QTV/CHT/BH/KHO/KH/NCC; HĐ=hoạt động, KL=khách vãng lai):");
        foreach (var n in users.Take(80))
        {
            var phu = "";
            if (nvTheoNguoi.TryGetValue(n.ma_nguoi_dung, out var ch)) phu = $" {HienThi.MaCuaHang(ch)}";
            else if (nccTheoNguoi.TryGetValue(n.ma_nguoi_dung, out var nccNd))
                phu = $" {HienThi.MaNhaCungCap(nccNd.ma_nha_cung_cap)}";
            sb.AppendLine($"{HienThi.MaNguoiDung(n.ma_nguoi_dung)} {n.ho_ten}|{MaVaiTroNgan(n.vai_tro)}{phu}|{MaTrangThaiTkNgan(n.trang_thai)}|" +
                          $"{n.email}|{n.so_dien_thoai ?? "-"}");
        }
        if (users.Count > 80) sb.AppendLine($"(Chỉ hiển thị 80/{users.Count} tài khoản.)");

        sb.AppendLine($"NHÀ CUNG CẤP ({nccs.Count}; HT=đang hợp tác, TN=tạm ngưng; liên hệ ở NGƯỜI DÙNG):");
        foreach (var n in nccs)
            sb.AppendLine($"{HienThi.MaNhaCungCap(n.ma_nha_cung_cap)} {n.ten_nha_cung_cap}|{LoaiNhaCungCap.Ten(n.loai_nha_cung_cap)}|{n.xuat_xu ?? "-"}|{(n.trang_thai == TrangThaiNhaCungCap.DangHopTac ? "HT" : "TN")}");

        var dons = await _db.don_hangs.AsNoTracking()
            .Include(d => d.nguoi_dung)
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham)
            .Include(d => d.thanh_toan)
            .OrderByDescending(d => d.ngay_dat)
            .Take(DonAdminHienThi)
            .ToListAsync();

        sb.AppendLine($"ĐƠN HÀNG TOÀN CHUỖI ({DonAdminHienThi} mới nhất có chi tiết / tổng {donTk.Count}; dạng: mã|ngày giờ|CH|khách|trạng thái|tổng|TT|SP):");
        if (dons.Count == 0) sb.AppendLine("• Chưa có đơn hàng.");
        else
        {
            foreach (var d in dons) sb.AppendLine(DongDonHangAi(d, hienKhach: true, hienCuaHang: true));

            var daHienDon = dons.Select(d => d.ma_don_hang).ToHashSet();
            var donCu = await _db.don_hangs.AsNoTracking()
                .OrderByDescending(d => d.ngay_dat)
                .Select(d => new
                {
                    d.ma_don_hang,
                    d.ngay_dat,
                    d.ma_cua_hang,
                    ma_kh = d.ma_nguoi_dung,
                    tenKh = d.nguoi_dung != null ? d.nguoi_dung.ho_ten : "Khách vãng lai",
                    d.trang_thai,
                    d.tong_tien
                })
                .ToListAsync();

            var donCuLoc = donCu.Where(x => !daHienDon.Contains(x.ma_don_hang)).ToList();
            if (donCuLoc.Count > 0)
            {
                sb.AppendLine("5 đơn cũ gần nhất (không chi tiết SP; NDxxxx=khách ứng với tài khoản NDxxxx ở NGƯỜI DÙNG; CX=chờ xử lý, XN=đã xác nhận, DG=đang giao, ĐG=đã giao, H=đã hủy; đơn cũ hơn tra theo mã): " +
                    string.Join(";", donCuLoc.Take(5).Select(x =>
                    $"{HienThi.MaDonHang(x.ma_don_hang)} {x.ngay_dat:dd/MM} {HienThi.MaCuaHang(x.ma_cua_hang)} {TenKhachNganAdmin(x.tenKh, x.ma_kh)} " +
                    $"{MaTrangThaiDonNgan(x.trang_thai)} {TienAi(x.tong_tien)}")));
            }
        }

        var ttTk = await _db.thanh_toans.AsNoTracking()
            .Select(t => new { t.trang_thai, t.don_hang.tong_tien })
            .ToListAsync();
        var ttCho = await _db.thanh_toans.AsNoTracking()
            .Include(t => t.don_hang)
            .Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan)
            .OrderByDescending(t => t.ngay_thanh_toan)
            .Take(15)
            .ToListAsync();

        var tienCho = ttTk.Where(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan).Sum(t => t.tong_tien);
        sb.AppendLine($"THANH TOÁN TOÀN CHUỖI: tổng {ttTk.Count} GD (chờ xác nhận {ttTk.Count(t => t.trang_thai == TrangThaiThanhToan.ChoXacNhan)}/{TienAi(tienCho)}, " +
                      $"thành công {ttTk.Count(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)}, thất bại {ttTk.Count(t => t.trang_thai == TrangThaiThanhToan.ThatBai)}, " +
                      $"hoàn tiền {ttTk.Count(t => t.trang_thai == TrangThaiThanhToan.DaHoanTien)}).");
        if (ttCho.Count > 0)
            sb.AppendLine("GD chờ xác nhận (mã đơn+PT+số tiền; mã GD tra khi hỏi rõ đơn): " +
                          string.Join(";", ttCho.Select(t => $"{HienThi.MaDonHang(t.ma_don_hang)} {NhanPhuongThucThanhToan(t.phuong_thuc)} {TienAi(t.don_hang?.tong_tien)}")));

        var phieus = await _db.phieu_nhap_khos.AsNoTracking()
            .Include(p => p.nha_cung_cap)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .OrderByDescending(p => p.ngay_tao)
            .Take(PhieuAdminHienThi)
            .ToListAsync();

        sb.AppendLine($"PHIẾU NHẬP TOÀN CHUỖI ({PhieuAdminHienThi} mới nhất có chi tiết / tổng {soPhieu}; dạng: mã|ngày tạo|CH|NCC|trạng thái|tổng|SP(YC/xuất/nhận)):");
        if (phieus.Count == 0) sb.AppendLine("• Chưa có phiếu nhập.");
        else
        {
            foreach (var p in phieus) sb.AppendLine(DongPhieuNhapAi(p, hienCuaHang: true, hienNcc: true));

            var daHienPhieu = phieus.Select(p => p.ma_phieu_nhap).ToHashSet();
            var phieuCu = await _db.phieu_nhap_khos.AsNoTracking()
                .OrderByDescending(p => p.ngay_tao)
                .Select(p => new
                {
                    p.ma_phieu_nhap,
                    p.ngay_tao,
                    p.ma_cua_hang,
                    p.ma_nha_cung_cap,
                    p.trang_thai,
                    p.tong_tien
                })
                .ToListAsync();

            var phieuCuLoc = phieuCu.Where(x => !daHienPhieu.Contains(x.ma_phieu_nhap)).ToList();
            if (phieuCuLoc.Count > 0)
            {
                sb.AppendLine("Phiếu cũ hơn (chưa chi tiết SP): " + string.Join(";", phieuCuLoc.Take(40).Select(x =>
                    $"{HienThi.MaPhieuNhap(x.ma_phieu_nhap)} {x.ngay_tao:dd/MM} {HienThi.MaCuaHang(x.ma_cua_hang)} {HienThi.MaNhaCungCap(x.ma_nha_cung_cap)} " +
                    $"{MaTrangThaiPhieuNgan(x.trang_thai)} {TienAi(x.tong_tien)}")));
            }
        }

        var thap = await _db.ton_khos.AsNoTracking()
            .Where(t => t.so_luong_ton <= 5)
            .OrderBy(t => t.ma_cua_hang).ThenBy(t => t.so_luong_ton).ThenBy(t => t.ma_san_pham)
            .Select(t => new { t.ma_cua_hang, t.ma_san_pham, t.so_luong_ton, ten = t.san_pham.ten_san_pham })
            .Take(50)
            .ToListAsync();

        sb.AppendLine("TỒN KHO THẤP THEO CỬA HÀNG (chỉ các mặt hàng tồn ≤5):");
        if (thap.Count == 0) sb.AppendLine("- Không có.");
        else
        {
            foreach (var g in thap.GroupBy(t => t.ma_cua_hang))
                sb.AppendLine($"- {HienThi.MaCuaHang(g.Key)}: " + string.Join(", ", g.Select(x => $"{HienThi.MaSanPham(x.ma_san_pham)} {x.ten}={x.so_luong_ton}")));
        }

        var tonNcc = await _db.ton_kho_nha_cung_caps.AsNoTracking()
            .OrderBy(t => t.ma_nha_cung_cap).ThenBy(t => t.ma_san_pham)
            .Select(t => new { t.ma_nha_cung_cap, t.ma_san_pham, t.so_luong })
            .ToListAsync();

        sb.AppendLine("TỒN KHO NCC TỰ KHAI BÁO (NCCxxxx: SPxxxx=số lượng):");
        if (tonNcc.Count == 0) sb.AppendLine("Chưa có dữ liệu.");
        else
        {
            foreach (var g in tonNcc.GroupBy(x => x.ma_nha_cung_cap))
                sb.AppendLine($"{HienThi.MaNhaCungCap(g.Key)}: " + string.Join(",", g.Take(40).Select(x => $"{HienThi.MaSanPham(x.ma_san_pham)}={x.so_luong}")));
        }

        var dgs = await _db.danh_gia_san_phams.AsNoTracking()
            .Include(d => d.san_pham)
            .Include(d => d.nguoi_dung)
            .OrderByDescending(d => d.ngay_danh_gia)
            .Take(2)
            .ToListAsync();

        sb.AppendLine($"ĐÁNH GIÁ SẢN PHẨM (2 mới nhất / tổng {soDanhGia}; ghi (ẩn) nếu bị ẩn):");
        if (dgs.Count == 0) sb.AppendLine("Chưa có đánh giá.");
        else
        {
            foreach (var d in dgs)
            {
                var dong = $"{HienThi.MaDanhGia(d.ma_danh_gia)} {d.ngay_danh_gia:dd/MM/yyyy}|{d.san_pham?.ten_san_pham}|{d.so_sao}★|" +
                           $"{(d.trang_thai == TrangThaiDanhGia.HienThi ? "" : "(ẩn)|")}KH {d.nguoi_dung?.ho_ten}|\"{Gon(d.noi_dung, 35)}\"";
                if (!string.IsNullOrWhiteSpace(d.phan_hoi)) dong += $"|PH \"{Gon(d.phan_hoi, 35)}\"";
                sb.AppendLine(dong);
            }
        }

        var baiViets = await _db.bai_viets.AsNoTracking()
            .Include(b => b.nguoi_dung)
            .OrderByDescending(b => b.ngay_tao)
            .Take(10)
            .ToListAsync();

        sb.AppendLine($"BÀI VIẾT BLOG ({soBaiViet}):");
        if (baiViets.Count == 0) sb.AppendLine("• Chưa có bài viết.");
        else
        {
            foreach (var b in baiViets)
                sb.AppendLine($"{HienThi.MaBaiViet(b.ma_bai_viet)} {b.tieu_de}|{b.chuyen_muc ?? "-"}|" +
                              $"{(b.trang_thai == TrangThaiBaiViet.HienThi ? "hiện" : "ẩn")}|{b.nguoi_dung?.ho_ten}|{b.ngay_tao:dd/MM/yyyy}");
        }
    }

    // ================= Nhà cung cấp =================

    private async Task PhanNhaCungCapChoAiAsync(StringBuilder sb, NhaCungCap? ncc)
    {
        sb.AppendLine();
        if (ncc == null)
        {
            sb.AppendLine("HỒ SƠ NHÀ CUNG CẤP: chưa xác định được hồ sơ nhà cung cấp của tài khoản này.");
            return;
        }

        var nd = ncc.nguoi_dung;
        var diaChi = Gon(nd?.dia_chi, 100);

        sb.AppendLine("HỒ SƠ NHÀ CUNG CẤP (chỉ dữ liệu của chính bạn):");
        sb.AppendLine($"• {HienThi.MaNhaCungCap(ncc.ma_nha_cung_cap)} {ncc.ten_nha_cung_cap} | {LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)} " +
                      $"(nhóm hàng: {LoaiNhaCungCap.NhomHang(ncc.loai_nha_cung_cap)}) | xuất xứ: {ncc.xuat_xu ?? "-"} | " +
                      $"{(ncc.trang_thai == TrangThaiNhaCungCap.DangHopTac ? "đang hợp tác" : "tạm ngưng")}.");
        sb.AppendLine($"• Liên hệ: {nd?.ho_ten} | {nd?.email} | SĐT: {nd?.so_dien_thoai ?? "-"} | " +
                      $"Địa chỉ: {(diaChi.Length > 0 ? diaChi : "-")} | tham gia: {nd?.ngay_tao:dd/MM/yyyy}.");
        sb.AppendLine("• Danh mục được phép cung cấp: " +
                      string.Join(", ", LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).Select(id => HienThi.MaDanhMuc(id))) + ".");
        if (ncc.trang_thai == TrangThaiNhaCungCap.TamNgung)
            sb.AppendLine("• Lưu ý: nhà cung cấp đang tạm ngưng hợp tác nên không thể tạo phiếu nhập mới; các phiếu cũ vẫn xử lý bình thường.");

        var phieuTk = await _db.phieu_nhap_khos.AsNoTracking()
            .Where(p => p.ma_nha_cung_cap == ncc.ma_nha_cung_cap)
            .Select(p => new { p.trang_thai, p.tong_tien })
            .ToListAsync();

        var phieus = await _db.phieu_nhap_khos.AsNoTracking()
            .Include(p => p.nha_cung_cap)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .Where(p => p.ma_nha_cung_cap == ncc.ma_nha_cung_cap)
            .OrderByDescending(p => p.ngay_tao)
            .Take(PhieuHienThi)
            .ToListAsync();

        var giaTriHoanThanh = phieuTk
            .Where(p => p.trang_thai == TrangThaiPhieuNhap.HoanThanh)
            .Sum(p => p.tong_tien ?? 0);

        sb.AppendLine($"PHIẾU NHẬP GỬI CHO BẠN (tổng {phieuTk.Count} phiếu: chờ bạn xác nhận {phieuTk.Count(p => p.trang_thai == TrangThaiPhieuNhap.ChoDuyet)}, " +
                      $"đã xác nhận chờ nhận {phieuTk.Count(p => p.trang_thai == TrangThaiPhieuNhap.DaXacNhan)}, " +
                      $"hoàn thành {phieuTk.Count(p => p.trang_thai == TrangThaiPhieuNhap.HoanThanh)}, " +
                      $"bị từ chối {phieuTk.Count(p => p.trang_thai == TrangThaiPhieuNhap.BiTuChoi)}, " +
                      $"đã hủy {phieuTk.Count(p => p.trang_thai == TrangThaiPhieuNhap.DaHuy)}, " +
                      $"giá trị hoàn thành: {TienAi(giaTriHoanThanh)}; dạng: mã | ngày tạo | cửa hàng | trạng thái | tổng | SP(YC/xuất/nhận)):");
        if (phieus.Count == 0) sb.AppendLine("• Chưa có phiếu nhập nào gửi cho bạn.");
        else
        {
            foreach (var p in phieus) sb.AppendLine(DongPhieuNhapAi(p, hienCuaHang: true, hienNcc: false));
            if (phieuTk.Count > phieus.Count) sb.AppendLine($"• (Chỉ hiển thị {PhieuHienThi} phiếu gần nhất.)");
        }

        var ton = await _db.ton_kho_nha_cung_caps.AsNoTracking()
            .Include(t => t.san_pham)
            .Where(t => t.ma_nha_cung_cap == ncc.ma_nha_cung_cap)
            .OrderBy(t => t.ma_san_pham)
            .Take(60)
            .ToListAsync();

        sb.AppendLine($"TỒN KHO BẠN ĐÃ KHAI BÁO ({ton.Count} sản phẩm; khi hỏi tồn kho phải liệt kê đủ tất cả):");
        if (ton.Count == 0) sb.AppendLine("- Bạn chưa khai báo tồn kho.");
        else
        {
            foreach (var t in ton)
                sb.AppendLine($"- {HienThi.MaSanPham(t.ma_san_pham)} {t.san_pham?.ten_san_pham}: {t.so_luong} {t.san_pham?.don_vi_tinh} " +
                              $"| cập nhật: {(t.ngay_cap_nhat.HasValue ? t.ngay_cap_nhat.Value.ToString("dd/MM/yyyy HH:mm") : "-")}");
        }

        sb.AppendLine("GHI NHỚ PHẠM VI NHÀ CUNG CẤP: chỉ trả lời hồ sơ, tồn kho, phiếu nhập và sản phẩm của chính bạn. " +
                      "Nếu bị hỏi đơn hàng của khách, doanh thu, cửa hàng hay phiếu nhập/nhà cung cấp khác thì trả lời rõ: " +
                      "\"Bạn không có quyền xem dữ liệu đó\" — không lấy phiếu nhập của bạn để trả lời thay.");
    }

    // ================= Tra thêm theo câu hỏi (luôn giữ phạm vi quyền) =================

    private async Task BoSungDonTheoCauHoiAsync(StringBuilder sb, string kd, string vaiTro, int? maNguoiDung, int maCuaHang)
    {
        if (vaiTro == VaiTroNguoiDung.NhaCungCap) return;
        var ids = TimMaTheoMau(kd, MauMaDon);
        if (ids.Count == 0) return;

        var q = _db.don_hangs.AsNoTracking()
            .Include(d => d.cua_hang)
            .Include(d => d.nguoi_dung)
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham)
            .Include(d => d.thanh_toan)
            .AsQueryable();

        if (vaiTro == VaiTroNguoiDung.KhachHang)
        {
            if (maNguoiDung is not int maKh) return;
            q = q.Where(d => d.ma_nguoi_dung == maKh);
        }
        else if (vaiTro != VaiTroNguoiDung.Admin)
        {
            q = q.Where(d => d.ma_cua_hang == maCuaHang);
        }

        // Luôn dựng khối chi tiết đầy đủ cho mã đơn được hỏi (kể cả đơn đã có trong danh sách rút gọn ở trên)
        // để model nhỏ trả lời đủ trạng thái/thanh toán/sản phẩm/số lượng thay vì chỉ đọc dòng tóm tắt.
        var ds = await q.Where(d => ids.Contains(d.ma_don_hang))
            .OrderByDescending(d => d.ngay_dat)
            .ToListAsync();
        var thieu = ids.Except(ds.Select(d => d.ma_don_hang)).ToList();
        if (ds.Count == 0 && thieu.Count == 0) return;

        var hienKhach = vaiTro != VaiTroNguoiDung.KhachHang;
        var hienCh = !VaiTroNguoiDung.LaNhanVien(vaiTro);
        sb.AppendLine();
        if (ds.Count > 0)
        {
            sb.AppendLine("ĐƠN HÀNG TRA CỨU THEO YÊU CẦU (CHỈ dùng khối này cho câu hỏi hiện tại; bỏ qua mọi đơn khác):");
            foreach (var d in ds) sb.AppendLine(DongDonHangChiTietAi(d, hienKhach, hienCh));
        }
        foreach (var id in thieu)
            sb.AppendLine($"YÊU CẦU TRA CỨU ĐƠN {HienThi.MaDonHang(id)}: Không có đơn hàng {HienThi.MaDonHang(id)} trong phạm vi dữ liệu của vai trò này " +
                          "(không tồn tại hoặc bạn không có quyền xem). Hãy trả lời rõ không có quyền/không có dữ liệu đơn đó.");
    }

    private async Task BoSungPhieuTheoCauHoiAsync(StringBuilder sb, string kd, string vaiTro, int maCuaHang, NhaCungCap? ncc)
    {
        if (vaiTro == VaiTroNguoiDung.KhachHang) return;
        var ids = TimMaTheoMau(kd, MauMaPhieu);
        if (ids.Count == 0) return;

        var q = _db.phieu_nhap_khos.AsNoTracking()
            .Include(p => p.cua_hang)
            .Include(p => p.nha_cung_cap)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .AsQueryable();

        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
        {
            if (ncc == null) return;
            q = q.Where(p => p.ma_nha_cung_cap == ncc.ma_nha_cung_cap);
        }
        else if (vaiTro != VaiTroNguoiDung.Admin)
        {
            q = q.Where(p => p.ma_cua_hang == maCuaHang);
        }

        // Luôn dựng khối chi tiết đầy đủ cho mã phiếu được hỏi (kể cả phiếu đã có trong danh sách rút gọn).
        var ds = await q.Where(p => ids.Contains(p.ma_phieu_nhap))
            .OrderByDescending(p => p.ngay_tao)
            .ToListAsync();
        var thieu = ids.Except(ds.Select(p => p.ma_phieu_nhap)).ToList();
        if (ds.Count == 0 && thieu.Count == 0) return;

        var hienCh = vaiTro != VaiTroNguoiDung.NhaCungCap;
        var hienNcc = vaiTro != VaiTroNguoiDung.NhaCungCap;
        sb.AppendLine();
        if (ds.Count > 0)
        {
            sb.AppendLine("PHIẾU NHẬP TRA CỨU THEO YÊU CẦU (CHỈ dùng khối này cho câu hỏi hiện tại; bỏ qua mọi phiếu khác):");
            foreach (var p in ds) sb.AppendLine(DongPhieuNhapChiTietAi(p, hienCh, hienNcc));
        }
        foreach (var id in thieu)
            sb.AppendLine($"YÊU CẦU TRA CỨU PHIẾU NHẬP {HienThi.MaPhieuNhap(id)}: Không có phiếu nhập {HienThi.MaPhieuNhap(id)} trong phạm vi dữ liệu của vai trò này " +
                          "(không tồn tại hoặc phiếu thuộc nhà cung cấp/cửa hàng khác). Hãy trả lời rõ không có quyền/không có dữ liệu phiếu đó.");
    }

    private static List<int> TimMaTheoMau(string kd, string mau) =>
        Regex.Matches(kd, mau)
            .Select(m => int.TryParse(m.Groups[1].Value, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .Take(4)
            .ToList();

    // ================= Định dạng dùng chung =================

    private static string MaVaiTroNgan(string? vaiTro) => vaiTro switch
    {
        VaiTroNguoiDung.Admin => "QTV",
        VaiTroNguoiDung.CuaHangTruong => "CHT",
        VaiTroNguoiDung.NhanVienBanHang => "BH",
        VaiTroNguoiDung.NhanVienKho => "KHO",
        VaiTroNguoiDung.NhaCungCap => "NCC",
        _ => "KH"
    };

    private static string MaTrangThaiTkNgan(string? trangThai) => trangThai switch
    {
        TrangThaiTaiKhoan.HoatDong => "HĐ",
        TrangThaiTaiKhoan.BiKhoa => "Khóa",
        TrangThaiTaiKhoan.ChoDuyet => "Chờ duyệt",
        _ => trangThai ?? "-"
    };

    private static string MaTrangThaiDonNgan(string? trangThai) => trangThai switch
    {
        TrangThaiDonHang.ChoXuLy => "CX",
        TrangThaiDonHang.DaXacNhan => "XN",
        TrangThaiDonHang.DangGiao => "DG",
        TrangThaiDonHang.DaGiao => "ĐG",
        TrangThaiDonHang.DaHuy => "H",
        _ => trangThai ?? "-"
    };

    private static string MaTrangThaiPhieuNgan(string? trangThai) => trangThai switch
    {
        TrangThaiPhieuNhap.ChoDuyet => "chờ NCC duyệt",
        TrangThaiPhieuNhap.DaXacNhan => "NCC đã duyệt/chờ nhận",
        TrangThaiPhieuNhap.HoanThanh => "hoàn thành",
        TrangThaiPhieuNhap.BiTuChoi => "bị từ chối",
        TrangThaiPhieuNhap.DaHuy => "đã hủy",
        _ => trangThai ?? "-"
    };

    private static string TenKhachNganAdmin(string tenKh, int? maKh)
        => maKh.HasValue && tenKh != "Khách vãng lai" ? HienThi.MaNguoiDung(maKh.Value) : "KL";

    private static string NhanPhuongThucThanhToan(string? ma) => ma switch
    {
        PhuongThucThanhToan.Cod => "COD",
        PhuongThucThanhToan.ChuyenKhoan => "CK",
        PhuongThucThanhToan.ViDienTu => "Ví cũ",
        _ => ma ?? "-"
    };

    private static string DongDonHangChiTietAi(DonHang d, bool hienKhach, bool hienCuaHang)
    {
        var sb = new StringBuilder();
        var mon = d.chi_tiets.OrderBy(c => c.ma_san_pham).ToList();
        var tomTatMon = mon.Count == 0
            ? "(không có chi tiết sản phẩm)"
            : string.Join("; ", mon.Select(c =>
                $"{c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)} x{c.so_luong} {c.san_pham?.don_vi_tinh}"));
        sb.AppendLine($"ĐƠN HÀNG {HienThi.MaDonHang(d.ma_don_hang)} (chi tiết tra theo yêu cầu):");
        sb.AppendLine($"TRẢ LỜI NHANH — Đơn {HienThi.MaDonHang(d.ma_don_hang)} | Trạng thái đơn: {HienThi.TenTrangThaiDonHang(d.trang_thai)} | " +
                      $"Tổng tiền: {TienDayDu(d.tong_tien)} ({TienDoc(d.tong_tien)}) | " +
                      $"Thanh toán: {(d.thanh_toan == null ? "không có giao dịch" : NhanPhuongThucThanhToan(d.thanh_toan.phuong_thuc) + " — " + HienThi.TenTrangThaiThanhToan(d.thanh_toan.trang_thai))} | " +
                      $"Sản phẩm: {tomTatMon}");
        sb.Append($"- Ngày đặt: {d.ngay_dat:dd/MM/yyyy HH:mm}");
        if (hienCuaHang)
            sb.Append($" | Cửa hàng: {HienThi.MaCuaHang(d.ma_cua_hang)}" +
                      (d.cua_hang != null ? $" {d.cua_hang.ten_cua_hang}" : ""));
        if (hienKhach) sb.Append($" | Khách hàng: {d.nguoi_dung?.ho_ten ?? "Khách vãng lai"}");
        sb.AppendLine();
        sb.AppendLine($"- Trạng thái đơn hàng: {HienThi.TenTrangThaiDonHang(d.trang_thai)}");
        sb.AppendLine($"- Tổng tiền: {TienDayDu(d.tong_tien)} ({TienDoc(d.tong_tien)})");
        if (d.thanh_toan != null)
        {
            sb.AppendLine($"- Phương thức thanh toán: {NhanPhuongThucThanhToan(d.thanh_toan.phuong_thuc)}");
            sb.AppendLine($"- Trạng thái thanh toán: {HienThi.TenTrangThaiThanhToan(d.thanh_toan.trang_thai)}" +
                          $"{(string.IsNullOrWhiteSpace(d.thanh_toan.ma_giao_dich) ? "" : $" (mã GD {d.thanh_toan.ma_giao_dich}, lúc {d.thanh_toan.ngay_thanh_toan:dd/MM/yyyy HH:mm})")}");
        }
        else sb.AppendLine("- Thanh toán: không có giao dịch thanh toán.");
        if (!string.IsNullOrWhiteSpace(d.ghi_chu)) sb.AppendLine($"- Ghi chú: {Gon(d.ghi_chu, 120)}");

        if (mon.Count == 0) sb.AppendLine("- Sản phẩm: (không có chi tiết sản phẩm)");
        else
        {
            sb.AppendLine($"- Sản phẩm ({mon.Count}):");
            var i = 1;
            foreach (var c in mon)
                sb.AppendLine($"  {i++}. {c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)}: số lượng {c.so_luong} " +
                              $"{c.san_pham?.don_vi_tinh}, đơn giá {TienDayDu(c.don_gia)}, thành tiền {TienDayDu(c.thanh_tien)}");
        }
        return sb.ToString().TrimEnd();
    }

    private static string DongPhieuNhapChiTietAi(PhieuNhapKho p, bool hienCuaHang, bool hienNcc)
    {
        var sb = new StringBuilder();
        var mon = p.chi_tiets.OrderBy(c => c.ma_san_pham).ToList();
        var tomTatMon = mon.Count == 0
            ? "(không có chi tiết sản phẩm)"
            : string.Join("; ", mon.Select(c =>
                $"{c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)} YC {c.so_luong_yeu_cau}/xuất {(c.so_luong_xuat?.ToString() ?? "-")}/nhận {(c.so_luong_thuc_nhan?.ToString() ?? "-")}"));
        sb.AppendLine($"PHIẾU NHẬP {HienThi.MaPhieuNhap(p.ma_phieu_nhap)} (chi tiết tra theo yêu cầu):");
        sb.AppendLine($"TRẢ LỜI NHANH — Phiếu nhập {HienThi.MaPhieuNhap(p.ma_phieu_nhap)} | Trạng thái phiếu: {HienThi.TenTrangThaiPhieuNhap(p.trang_thai)} | " +
                      $"Tổng tiền: {TienDayDu(p.tong_tien)} ({TienDoc(p.tong_tien)}) | Sản phẩm: {tomTatMon}");
        sb.Append($"- Ngày tạo: {p.ngay_tao:dd/MM/yyyy HH:mm}");
        if (hienCuaHang)
            sb.Append($" | Cửa hàng: {HienThi.MaCuaHang(p.ma_cua_hang)}" + (p.cua_hang != null ? $" {p.cua_hang.ten_cua_hang}" : ""));
        if (hienNcc)
            sb.Append($" | Nhà cung cấp: {HienThi.MaNhaCungCap(p.ma_nha_cung_cap)} {p.nha_cung_cap?.ten_nha_cung_cap}");
        sb.AppendLine();
        sb.AppendLine($"- Trạng thái phiếu nhập: {HienThi.TenTrangThaiPhieuNhap(p.trang_thai)}");
        sb.AppendLine($"- Tổng tiền: {TienDayDu(p.tong_tien)} ({TienDoc(p.tong_tien)})" +
                      (p.ngay_nhan_du_kien.HasValue ? $" | Ngày nhận dự kiến: {p.ngay_nhan_du_kien.Value:dd/MM/yyyy}" : ""));
        if (!string.IsNullOrWhiteSpace(p.ghi_chu)) sb.AppendLine($"- Ghi chú: {Gon(p.ghi_chu, 120)}");

        if (mon.Count == 0) sb.AppendLine("- Sản phẩm: (không có chi tiết sản phẩm)");
        else
        {
            sb.AppendLine($"- Sản phẩm ({mon.Count}; yêu cầu / xuất / thực nhận):");
            var i = 1;
            foreach (var c in mon)
                sb.AppendLine($"  {i++}. {c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)}: " +
                              $"yêu cầu {c.so_luong_yeu_cau}, xuất {(c.so_luong_xuat?.ToString() ?? "chưa có")}, " +
                              $"thực nhận {(c.so_luong_thuc_nhan?.ToString() ?? "chưa có")} {c.san_pham?.don_vi_tinh}");
        }
        return sb.ToString().TrimEnd();
    }

    private static string DongDonHangAi(DonHang d, bool hienKhach, bool hienCuaHang)
    {
        var sb = new StringBuilder();
        sb.Append($"• {HienThi.MaDonHang(d.ma_don_hang)} | {d.ngay_dat:dd/MM/yyyy HH:mm} | ");
        if (hienCuaHang) sb.Append($"{HienThi.MaCuaHang(d.ma_cua_hang)} | ");
        if (hienKhach) sb.Append($"KH {d.nguoi_dung?.ho_ten ?? "Khách vãng lai"} | ");
        sb.Append($"{HienThi.TenTrangThaiDonHang(d.trang_thai)} | {TienAi(d.tong_tien)}");
        if (d.thanh_toan != null)
            sb.Append($" | TT {NhanPhuongThucThanhToan(d.thanh_toan.phuong_thuc)}: {HienThi.TenTrangThaiThanhToan(d.thanh_toan.trang_thai)}");
        if (!string.IsNullOrWhiteSpace(d.ghi_chu)) sb.Append($" | ghi chú: {Gon(d.ghi_chu, 45)}");

        var mon = d.chi_tiets.OrderBy(c => c.ma_san_pham).ToList();
        if (mon.Count > 0)
        {
            sb.Append(" | SP: ");
            sb.Append(string.Join("; ", mon.Take(6).Select(c =>
                $"{c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)} x{c.so_luong} ({TienAi(c.don_gia)})")));
            if (mon.Count > 6) sb.Append($"; +{mon.Count - 6} SP");
        }
        return sb.ToString();
    }

    private static string DongPhieuNhapAi(PhieuNhapKho p, bool hienCuaHang, bool hienNcc)
    {
        var sb = new StringBuilder();
        sb.Append($"• {HienThi.MaPhieuNhap(p.ma_phieu_nhap)} | {p.ngay_tao:dd/MM/yyyy HH:mm} | ");
        if (hienCuaHang) sb.Append($"{HienThi.MaCuaHang(p.ma_cua_hang)} | ");
        if (hienNcc) sb.Append($"{HienThi.MaNhaCungCap(p.ma_nha_cung_cap)} {p.nha_cung_cap?.ten_nha_cung_cap} | ");
        sb.Append($"{HienThi.TenTrangThaiPhieuNhap(p.trang_thai)} | {TienAi(p.tong_tien)}");
        if (p.ngay_nhan_du_kien.HasValue) sb.Append($" | nhận DK {p.ngay_nhan_du_kien.Value:dd/MM/yyyy}");
        if (!string.IsNullOrWhiteSpace(p.ghi_chu)) sb.Append($" | ghi chú: {Gon(p.ghi_chu, 45)}");

        var mon = p.chi_tiets.OrderBy(c => c.ma_san_pham).ToList();
        if (mon.Count > 0)
        {
            sb.Append(" | SP(YC/xuất/nhận): ");
            sb.Append(string.Join("; ", mon.Take(8).Select(c =>
            {
                string soLuong;
                if (c.so_luong_thuc_nhan.HasValue)
                    soLuong = $"{c.so_luong_yeu_cau}/{c.so_luong_xuat?.ToString() ?? "-"}/{c.so_luong_thuc_nhan.Value}";
                else if (c.so_luong_xuat.HasValue)
                    soLuong = $"{c.so_luong_yeu_cau}/{c.so_luong_xuat.Value}/-";
                else
                    soLuong = c.so_luong_yeu_cau.ToString();

                return $"{c.san_pham?.ten_san_pham ?? HienThi.MaSanPham(c.ma_san_pham)} {soLuong}";
            })));
            if (mon.Count > 8) sb.Append($"; +{mon.Count - 8} SP");
        }
        return sb.ToString();
    }

    private static string DongThanhToanAi(ThanhToan t) =>
        $"• Đơn {HienThi.MaDonHang(t.ma_don_hang)} | {t.ngay_thanh_toan:dd/MM/yyyy HH:mm} | {NhanPhuongThucThanhToan(t.phuong_thuc)} | " +
        $"{HienThi.TenTrangThaiThanhToan(t.trang_thai)} | {TienAi(t.don_hang?.tong_tien)} | GD {t.ma_giao_dich}";

    private static string TienAi(decimal? soTien)
    {
        if (!soTien.HasValue) return "-";
        var v = soTien.Value;
        if (v != 0 && v % 1000 == 0)
            return (v / 1000).ToString("0", CultureInfo.InvariantCulture) + "k";
        return v.ToString("0", CultureInfo.InvariantCulture) + "đ";
    }

    private static string TienDayDu(decimal? soTien)
    {
        if (!soTien.HasValue) return "-";
        return soTien.Value.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".") + "đ";
    }

    /// <summary>Đọc số tiền VND bằng lời ngắn gọn (vd 2.356.000đ → "2 triệu 356 nghìn đồng") để model nhỏ không quy đổi sai.</summary>
    private static string TienDoc(decimal? soTien)
    {
        if (!soTien.HasValue) return "-";
        var v = (long)Math.Round(soTien.Value);
        if (v == 0) return "không đồng";
        var phan = new List<string>();
        var trieu = v / 1_000_000;
        var nghin = (v % 1_000_000) / 1_000;
        var le = v % 1_000;
        if (trieu > 0) phan.Add($"{trieu.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".")} triệu");
        if (nghin > 0) phan.Add($"{nghin.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".")} nghìn");
        if (le > 0) phan.Add($"{le.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", ".")} đồng");
        return string.Join(" ", phan) + " đồng";
    }

    private static string Gon(string? s, int toiDa = 120)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        var x = Regex.Replace(s.Trim(), @"\s+", " ");
        return x.Length <= toiDa ? x : x[..toiDa].TrimEnd() + "…";
    }
}
