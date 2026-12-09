using Microsoft.EntityFrameworkCore;
using Organic.Models;

namespace Organic.Data;

/// <summary>
/// Ngữ cảnh CSDL: ánh xạ 17 bảng trong ERD (15 bảng gốc + san_pham_nguoi_dung + ton_kho_nha_cung_cap) sang các entity.
/// Tên bảng/cột trong MySQL viết thường nối bằng dấu "_", nên mọi ánh xạ được cấu hình tường minh ở đây.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<NhanVien> NhanViens => Set<NhanVien>();
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();
    public DbSet<CuaHang> CuaHangs => Set<CuaHang>();
    public DbSet<DanhMucSanPham> DanhMucSanPhams => Set<DanhMucSanPham>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<HinhAnhSanPham> HinhAnhSanPhams => Set<HinhAnhSanPham>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>();
    public DbSet<DiaChiNguoiNhan> DiaChiNguoiNhans => Set<DiaChiNguoiNhan>();
    public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();
    public DbSet<DanhGiaSanPham> DanhGiaSanPhams => Set<DanhGiaSanPham>();
    public DbSet<SanPhamNguoiDung> SanPhamNguoiDungs => Set<SanPhamNguoiDung>();
    public DbSet<PhieuNhapKho> PhieuNhapKhos => Set<PhieuNhapKho>();
    public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps => Set<ChiTietPhieuNhap>();
    public DbSet<TonKho> TonKhos => Set<TonKho>();
    public DbSet<TonKhoNhaCungCap> TonKhoNhaCungCaps => Set<TonKhoNhaCungCap>();
    public DbSet<BaiViet> BaiViets => Set<BaiViet>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        ConfigureNguoiDung(b);
        ConfigureCuaHangVaKho(b);
        ConfigureSanPham(b);
        ConfigureSanPhamNguoiDung(b);
        ConfigureTonKhoNhaCungCap(b);
        ConfigureDonHang(b);
        ConfigureBaiViet(b);

        // Ánh xạ tên cột PascalCase → snake_case cho MỌI property (ma_nguoi_dung, so_luong_ton, ...)
        // và dùng kiểu "datetime" cho các cột thời gian (CSDL không lưu phần giây lẻ).
        foreach (var entityType in b.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("datetime");
                }
            }
        }
    }

    /// <summary>Chuyển "MaNguoiDung" thành "ma_nguoi_dung", "CarbohydrateG" thành "carbohydrate_g", ...</summary>
    private static string ToSnakeCase(string name)
    {
        var sb = new System.Text.StringBuilder(name.Length + 8);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c))
            {
                if (i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static void ConfigureNguoiDung(ModelBuilder b)
    {
        var e = b.Entity<NguoiDung>();
        e.ToTable("nguoi_dung");
        e.HasKey(x => x.MaNguoiDung);
        e.Property(x => x.MaNguoiDung).ValueGeneratedOnAdd();          // AUTO_INCREMENT
        e.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
        e.Property(x => x.Email).HasMaxLength(150).IsRequired();
        e.Property(x => x.MatKhau).HasMaxLength(255).IsRequired();
        e.Property(x => x.SoDienThoai).HasMaxLength(20);
        e.Property(x => x.DiaChi).HasMaxLength(255);
        e.Property(x => x.NgaySinh).HasColumnType("date");
        e.Property(x => x.AnhDaiDien).HasMaxLength(500);
        e.Property(x => x.VaiTro).HasMaxLength(50).IsRequired();
        e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();

        // nhan_vien: khóa chính trùng với khóa ngoại tới nguoi_dung (quan hệ 1 - 1)
        var nv = b.Entity<NhanVien>();
        nv.ToTable("nhan_vien");
        nv.HasKey(x => x.MaNhanVien);
        nv.Property(x => x.MaNhanVien).ValueGeneratedNever();
        nv.Property(x => x.ChucVu).HasMaxLength(80);
        nv.Property(x => x.Cccd).HasMaxLength(20);
        nv.Property(x => x.NgayVaoLam).HasColumnType("date");
        nv.Property(x => x.TrangThai).HasMaxLength(20);
        nv.HasIndex(x => x.Cccd).IsUnique();
        nv.HasOne(x => x.NguoiDung)
          .WithOne(u => u.NhanVien)
          .HasForeignKey<NhanVien>(x => x.MaNhanVien)
          .OnDelete(DeleteBehavior.Cascade);
        nv.HasOne(x => x.CuaHang)
          .WithMany(c => c.NhanViens)
          .HasForeignKey(x => x.MaCuaHang)
          .OnDelete(DeleteBehavior.Restrict);

        // nha_cung_cap: khóa chính trùng với khóa ngoại tới nguoi_dung (quan hệ 1 - 1)
        var ncc = b.Entity<NhaCungCap>();
        ncc.ToTable("nha_cung_cap");
        ncc.HasKey(x => x.MaNhaCungCap);
        ncc.Property(x => x.MaNhaCungCap).ValueGeneratedNever();
        ncc.Property(x => x.TenNhaCungCap).HasMaxLength(150).IsRequired();
        ncc.Property(x => x.XuatXu).HasMaxLength(100);
        ncc.Property(x => x.LoaiNhaCungCap).HasMaxLength(30).IsRequired();
        ncc.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        ncc.HasOne(x => x.NguoiDung)
           .WithOne(u => u.NhaCungCap)
           .HasForeignKey<NhaCungCap>(x => x.MaNhaCungCap)
           .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCuaHangVaKho(ModelBuilder b)
    {
        var ch = b.Entity<CuaHang>();
        ch.ToTable("cua_hang");
        ch.HasKey(x => x.MaCuaHang);
        ch.Property(x => x.MaCuaHang).ValueGeneratedOnAdd();
        ch.Property(x => x.TenCuaHang).HasMaxLength(150).IsRequired();
        ch.Property(x => x.DiaChi).HasMaxLength(255).IsRequired();
        ch.Property(x => x.SoDienThoai).HasMaxLength(20);
        ch.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();

        var tk = b.Entity<TonKho>();
        tk.ToTable("ton_kho");
        tk.HasKey(x => new { x.MaCuaHang, x.MaSanPham });
        tk.HasOne(x => x.CuaHang)
          .WithMany(c => c.TonKhos)
          .HasForeignKey(x => x.MaCuaHang)
          .OnDelete(DeleteBehavior.Cascade);
        tk.HasOne(x => x.SanPham)
          .WithMany(p => p.TonKhos)
          .HasForeignKey(x => x.MaSanPham)
          .OnDelete(DeleteBehavior.Cascade);

        var pn = b.Entity<PhieuNhapKho>();
        pn.ToTable("phieu_nhap_kho");
        pn.HasKey(x => x.MaPhieuNhap);
        pn.Property(x => x.MaPhieuNhap).ValueGeneratedOnAdd();
        pn.Property(x => x.NgayNhanDuKien).HasColumnType("date");
        pn.Property(x => x.TongTien).HasColumnType("decimal(12,2)");
        pn.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        pn.Property(x => x.GhiChu).HasMaxLength(500);
        pn.HasOne(x => x.CuaHang)
          .WithMany(c => c.PhieuNhaps)
          .HasForeignKey(x => x.MaCuaHang)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.NhaCungCap)
          .WithMany()
          .HasForeignKey(x => x.MaNhaCungCap)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.NhanVienTao)
          .WithMany()
          .HasForeignKey(x => x.MaNhanVienTao)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.NhanVienKho)
          .WithMany()
          .HasForeignKey(x => x.MaNhanVienKho)
          .OnDelete(DeleteBehavior.SetNull);
        pn.HasMany(x => x.ChiTiets)
          .WithOne(ct => ct.PhieuNhap)
          .HasForeignKey(ct => ct.MaPhieuNhap)
          .OnDelete(DeleteBehavior.Cascade);

        var ct = b.Entity<ChiTietPhieuNhap>();
        ct.ToTable("chi_tiet_phieu_nhap");
        ct.HasKey(x => new { x.MaPhieuNhap, x.MaSanPham });
        ct.Property(x => x.DonGiaNhap).HasColumnType("decimal(12,2)");
        ct.HasOne(x => x.SanPham)
          .WithMany()
          .HasForeignKey(x => x.MaSanPham)
          .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureSanPham(ModelBuilder b)
    {
        var dm = b.Entity<DanhMucSanPham>();
        dm.ToTable("danh_muc_san_pham");
        dm.HasKey(x => x.MaDanhMuc);
        dm.Property(x => x.MaDanhMuc).ValueGeneratedOnAdd();
        dm.Property(x => x.TenDanhMuc).HasMaxLength(100).IsRequired();

        var sp = b.Entity<SanPham>();
        sp.ToTable("san_pham");
        sp.HasKey(x => x.MaSanPham);
        sp.Property(x => x.MaSanPham).ValueGeneratedOnAdd();
        sp.Property(x => x.TenSanPham).HasMaxLength(180).IsRequired();
        sp.Property(x => x.DonViTinh).HasMaxLength(40).IsRequired();
        sp.Property(x => x.GiaBan).HasColumnType("decimal(12,2)");
        sp.Property(x => x.NgayNhap).HasColumnType("date");
        sp.Property(x => x.HanSuDung).HasColumnType("date");
        sp.Property(x => x.NangLuongKcal).HasColumnType("decimal(8,2)");
        sp.Property(x => x.ProteinG).HasColumnType("decimal(8,2)");
        sp.Property(x => x.ChatBeoG).HasColumnType("decimal(8,2)");
        sp.Property(x => x.CarbohydrateG).HasColumnType("decimal(8,2)");
        sp.Property(x => x.ChatXoG).HasColumnType("decimal(8,2)");
        sp.Property(x => x.LaHuuCo).HasColumnType("tinyint(1)");
        sp.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        sp.HasOne(x => x.DanhMuc)
          .WithMany(d => d.SanPhams)
          .HasForeignKey(x => x.MaDanhMuc)
          .OnDelete(DeleteBehavior.Restrict);
        sp.HasMany(x => x.HinhAnhs)
          .WithOne(h => h.SanPham)
          .HasForeignKey(h => h.MaSanPham)
          .OnDelete(DeleteBehavior.Cascade);
        sp.HasMany(x => x.DanhGias)
          .WithOne(g => g.SanPham)
          .HasForeignKey(g => g.MaSanPham)
          .OnDelete(DeleteBehavior.Cascade);

        var ha = b.Entity<HinhAnhSanPham>();
        ha.ToTable("hinh_anh_san_pham");
        ha.HasKey(x => x.MaHinhAnh);
        ha.Property(x => x.MaHinhAnh).ValueGeneratedOnAdd();
        ha.Property(x => x.DuongDanHinhAnh).HasMaxLength(500).IsRequired();

        var dg = b.Entity<DanhGiaSanPham>();
        dg.ToTable("danh_gia_san_pham");
        dg.HasKey(x => x.MaDanhGia);
        dg.Property(x => x.MaDanhGia).ValueGeneratedOnAdd();
        dg.Property(x => x.SoSao).HasColumnType("tinyint");
        dg.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        dg.Property(x => x.PhanHoiKhach).HasColumnType("text");
        dg.HasOne(x => x.NguoiDung)
          .WithMany()
          .HasForeignKey(x => x.MaNguoiDung)
          .OnDelete(DeleteBehavior.Cascade);
        dg.HasOne(x => x.NguoiPhanHoi)
          .WithMany()
          .HasForeignKey(x => x.MaNguoiPhanHoi)
          .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureSanPhamNguoiDung(ModelBuilder b)
    {
        var spnd = b.Entity<SanPhamNguoiDung>();
        spnd.ToTable("san_pham_nguoi_dung");
        spnd.HasKey(x => new { x.MaNguoiDung, x.MaSanPham, x.LoaiTuongTac });
        spnd.Property(x => x.LoaiTuongTac).HasMaxLength(20).IsRequired();
        spnd.HasOne(x => x.NguoiDung)
            .WithMany()
            .HasForeignKey(x => x.MaNguoiDung)
            .OnDelete(DeleteBehavior.Cascade);
        spnd.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSanPham)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTonKhoNhaCungCap(ModelBuilder b)
    {
        var tkncc = b.Entity<TonKhoNhaCungCap>();
        tkncc.ToTable("ton_kho_nha_cung_cap");
        tkncc.HasKey(x => new { x.MaNhaCungCap, x.MaSanPham });
        tkncc.HasOne(x => x.NhaCungCap)
            .WithMany(n => n.TonKhos)
            .HasForeignKey(x => x.MaNhaCungCap)
            .OnDelete(DeleteBehavior.Cascade);
        tkncc.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSanPham)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureDonHang(ModelBuilder b)
    {
        var dh = b.Entity<DonHang>();
        dh.ToTable("don_hang");
        dh.HasKey(x => x.MaDonHang);
        dh.Property(x => x.MaDonHang).ValueGeneratedOnAdd();
        dh.Property(x => x.TongTien).HasColumnType("decimal(12,2)");
        dh.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        dh.Property(x => x.GhiChu).HasMaxLength(500);
        dh.HasOne(x => x.NguoiDung)
          .WithMany()
          .HasForeignKey(x => x.MaNguoiDung)
          .OnDelete(DeleteBehavior.Restrict);
        dh.HasOne(x => x.CuaHang)
          .WithMany(c => c.DonHangs)
          .HasForeignKey(x => x.MaCuaHang)
          .OnDelete(DeleteBehavior.Restrict);
        dh.HasMany(x => x.ChiTiets)
          .WithOne(ct => ct.DonHang)
          .HasForeignKey(ct => ct.MaDonHang)
          .OnDelete(DeleteBehavior.Cascade);
        dh.HasOne(x => x.DiaChi)
          .WithOne(dc => dc.DonHang)
          .HasForeignKey<DiaChiNguoiNhan>(dc => dc.MaDonHang)
          .OnDelete(DeleteBehavior.Cascade);
        dh.HasOne(x => x.ThanhToan)
          .WithOne(t => t.DonHang)
          .HasForeignKey<ThanhToan>(t => t.MaDonHang)
          .OnDelete(DeleteBehavior.Cascade);

        var ct = b.Entity<ChiTietDonHang>();
        ct.ToTable("chi_tiet_don_hang");
        ct.HasKey(x => new { x.MaDonHang, x.MaSanPham });
        ct.Property(x => x.DonGia).HasColumnType("decimal(12,2)");
        ct.HasOne(x => x.SanPham)
          .WithMany()
          .HasForeignKey(x => x.MaSanPham)
          .OnDelete(DeleteBehavior.Restrict);

        var dc = b.Entity<DiaChiNguoiNhan>();
        dc.ToTable("dia_chi_nguoi_nhan");
        dc.HasKey(x => x.MaDonHang);
        dc.Property(x => x.MaDonHang).ValueGeneratedNever();
        dc.Property(x => x.TenNguoiNhan).HasMaxLength(100).IsRequired();
        dc.Property(x => x.SoDienThoai).HasMaxLength(20).IsRequired();
        dc.Property(x => x.DiaChi).HasMaxLength(255).IsRequired();

        var tt = b.Entity<ThanhToan>();
        tt.ToTable("thanh_toan");
        tt.HasKey(x => x.MaDonHang);
        tt.Property(x => x.MaDonHang).ValueGeneratedNever();
        tt.Property(x => x.PhuongThuc).HasMaxLength(50).IsRequired();
        tt.Property(x => x.MaGiaoDich).HasMaxLength(100).IsRequired();
        tt.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        tt.Property(x => x.GhiChu).HasMaxLength(255);
        tt.HasOne(x => x.NguoiXacNhan)
          .WithMany()
          .HasForeignKey(x => x.MaNguoiXacNhan)
          .OnDelete(DeleteBehavior.SetNull);
    }

    /// <summary>bai_viet — tin do nhân viên bán hàng đăng (không có trong ERD gốc).</summary>
    private static void ConfigureBaiViet(ModelBuilder b)
    {
        var e = b.Entity<BaiViet>();
        e.ToTable("bai_viet");
        e.HasKey(x => x.MaBaiViet);
        e.Property(x => x.TieuDe).HasMaxLength(255).IsRequired();
        e.Property(x => x.ChuyenMuc).HasMaxLength(80);
        e.Property(x => x.HinhAnh).HasMaxLength(255);
        e.Property(x => x.MoTa).HasMaxLength(500);
        e.Property(x => x.NoiDung).HasColumnType("text").IsRequired();
        e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
        e.HasOne(x => x.NguoiDung)
          .WithMany()
          .HasForeignKey(x => x.MaNguoiDung)
          .OnDelete(DeleteBehavior.Cascade);
    }
}
