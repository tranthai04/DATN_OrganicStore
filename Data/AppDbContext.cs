using Microsoft.EntityFrameworkCore;
using Organic.Models;

namespace Organic.Data;

/// <summary>
/// Ngữ cảnh CSDL: ánh xạ 18 bảng (17 bảng theo ERD gốc + bai_viet) sang các entity.
/// Tên bảng/cột trong MySQL và thuộc tính C# đều viết snake_case (nối bằng dấu "_"), nên ánh xạ tên cột trùng tên property.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NguoiDung> nguoi_dungs => Set<NguoiDung>();
    public DbSet<NhanVien> nhan_viens => Set<NhanVien>();
    public DbSet<NhaCungCap> nha_cung_caps => Set<NhaCungCap>();
    public DbSet<CuaHang> cua_hangs => Set<CuaHang>();
    public DbSet<DanhMucSanPham> danh_muc_san_phams => Set<DanhMucSanPham>();
    public DbSet<SanPham> san_phams => Set<SanPham>();
    public DbSet<HinhAnhSanPham> hinh_anh_san_phams => Set<HinhAnhSanPham>();
    public DbSet<DonHang> don_hangs => Set<DonHang>();
    public DbSet<ChiTietDonHang> chi_tiet_don_hangs => Set<ChiTietDonHang>();
    public DbSet<DiaChiNguoiNhan> dia_chi_nguoi_nhans => Set<DiaChiNguoiNhan>();
    public DbSet<ThanhToan> thanh_toans => Set<ThanhToan>();
    public DbSet<DanhGiaSanPham> danh_gia_san_phams => Set<DanhGiaSanPham>();
    public DbSet<SanPhamNguoiDung> san_pham_nguoi_dungs => Set<SanPhamNguoiDung>();
    public DbSet<PhieuNhapKho> phieu_nhap_khos => Set<PhieuNhapKho>();
    public DbSet<ChiTietPhieuNhap> chi_tiet_phieu_nhaps => Set<ChiTietPhieuNhap>();
    public DbSet<TonKho> ton_khos => Set<TonKho>();
    public DbSet<TonKhoNhaCungCap> ton_kho_nha_cung_caps => Set<TonKhoNhaCungCap>();
    public DbSet<BaiViet> bai_viets => Set<BaiViet>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        ConfigureNguoiDung(b);
        ConfigureCuaHangVaKho(b);
        ConfigureSanPham(b);
        ConfigureSanPhamNguoiDung(b);
        ConfigureTonKhoNhaCungCap(b);
        ConfigureDonHang(b);
        ConfigureBaiViet(b);

        // Tên property đã là snake_case trùng tên cột trong CSDL (ma_nguoi_dung, so_luong_ton, ...).
        // Dùng kiểu "datetime" cho các cột thời gian (CSDL không lưu phần giây lẻ).
        foreach (var entityType in b.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetColumnType("datetime");
                }
            }
        }
    }

    private static void ConfigureNguoiDung(ModelBuilder b)
    {
        var e = b.Entity<NguoiDung>();
        e.ToTable("nguoi_dung");
        e.HasKey(x => x.ma_nguoi_dung);
        e.Property(x => x.ma_nguoi_dung).ValueGeneratedOnAdd();          // AUTO_INCREMENT
        e.Property(x => x.ho_ten).HasMaxLength(100).IsRequired();
        e.Property(x => x.email).HasMaxLength(150).IsRequired();
        e.Property(x => x.mat_khau).HasMaxLength(255).IsRequired();
        e.Property(x => x.so_dien_thoai).HasMaxLength(20);
        e.Property(x => x.dia_chi).HasMaxLength(255);
        e.Property(x => x.ngay_sinh).HasColumnType("date");
        e.Property(x => x.anh_dai_dien).HasMaxLength(500);
        e.Property(x => x.vai_tro).HasMaxLength(50).IsRequired();
        e.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();

        // nhan_vien: khóa chính trùng với khóa ngoại tới nguoi_dung (quan hệ 1 - 1)
        var nv = b.Entity<NhanVien>();
        nv.ToTable("nhan_vien");
        nv.HasKey(x => x.ma_nhan_vien);
        nv.Property(x => x.ma_nhan_vien).ValueGeneratedNever();
        nv.Property(x => x.chuc_vu).HasMaxLength(80);
        nv.Property(x => x.cccd).HasMaxLength(20);
        nv.Property(x => x.ngay_vao_lam).HasColumnType("date");
        nv.Property(x => x.trang_thai).HasMaxLength(20);
        nv.HasIndex(x => x.cccd).IsUnique();
        nv.HasOne(x => x.nguoi_dung)
          .WithOne(u => u.nhan_vien)
          .HasForeignKey<NhanVien>(x => x.ma_nhan_vien)
          .OnDelete(DeleteBehavior.Cascade);
        nv.HasOne(x => x.cua_hang)
          .WithMany(c => c.nhan_viens)
          .HasForeignKey(x => x.ma_cua_hang)
          .OnDelete(DeleteBehavior.Restrict);

        // nha_cung_cap: khóa chính trùng với khóa ngoại tới nguoi_dung (quan hệ 1 - 1)
        var ncc = b.Entity<NhaCungCap>();
        ncc.ToTable("nha_cung_cap");
        ncc.HasKey(x => x.ma_nha_cung_cap);
        ncc.Property(x => x.ma_nha_cung_cap).ValueGeneratedNever();
        ncc.Property(x => x.ten_nha_cung_cap).HasMaxLength(150).IsRequired();
        ncc.Property(x => x.xuat_xu).HasMaxLength(100);
        ncc.Property(x => x.loai_nha_cung_cap).HasMaxLength(30).IsRequired();
        ncc.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        ncc.HasOne(x => x.nguoi_dung)
           .WithOne(u => u.nha_cung_cap)
           .HasForeignKey<NhaCungCap>(x => x.ma_nha_cung_cap)
           .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCuaHangVaKho(ModelBuilder b)
    {
        var ch = b.Entity<CuaHang>();
        ch.ToTable("cua_hang");
        ch.HasKey(x => x.ma_cua_hang);
        ch.Property(x => x.ma_cua_hang).ValueGeneratedOnAdd();
        ch.Property(x => x.ten_cua_hang).HasMaxLength(150).IsRequired();
        ch.Property(x => x.dia_chi).HasMaxLength(255).IsRequired();
        ch.Property(x => x.so_dien_thoai).HasMaxLength(20);
        ch.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();

        var tk = b.Entity<TonKho>();
        tk.ToTable("ton_kho");
        tk.HasKey(x => new { x.ma_cua_hang, x.ma_san_pham });
        tk.HasOne(x => x.cua_hang)
          .WithMany(c => c.ton_khos)
          .HasForeignKey(x => x.ma_cua_hang)
          .OnDelete(DeleteBehavior.Cascade);
        tk.HasOne(x => x.san_pham)
          .WithMany(p => p.ton_khos)
          .HasForeignKey(x => x.ma_san_pham)
          .OnDelete(DeleteBehavior.Cascade);

        var pn = b.Entity<PhieuNhapKho>();
        pn.ToTable("phieu_nhap_kho");
        pn.HasKey(x => x.ma_phieu_nhap);
        pn.Property(x => x.ma_phieu_nhap).ValueGeneratedOnAdd();
        pn.Property(x => x.ngay_nhan_du_kien).HasColumnType("date");
        pn.Property(x => x.tong_tien).HasColumnType("decimal(12,2)");
        pn.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        pn.Property(x => x.ghi_chu).HasMaxLength(500);
        pn.HasOne(x => x.cua_hang)
          .WithMany(c => c.phieu_nhaps)
          .HasForeignKey(x => x.ma_cua_hang)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.nha_cung_cap)
          .WithMany()
          .HasForeignKey(x => x.ma_nha_cung_cap)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.nhan_vien_tao)
          .WithMany()
          .HasForeignKey(x => x.ma_nhan_vien_tao)
          .OnDelete(DeleteBehavior.Restrict);
        pn.HasOne(x => x.nhan_vien_kho)
          .WithMany()
          .HasForeignKey(x => x.ma_nhan_vien_kho)
          .OnDelete(DeleteBehavior.SetNull);
        pn.HasMany(x => x.chi_tiets)
          .WithOne(ct => ct.phieu_nhap)
          .HasForeignKey(ct => ct.ma_phieu_nhap)
          .OnDelete(DeleteBehavior.Cascade);

        var ct = b.Entity<ChiTietPhieuNhap>();
        ct.ToTable("chi_tiet_phieu_nhap");
        ct.HasKey(x => new { x.ma_phieu_nhap, x.ma_san_pham });
        ct.Property(x => x.don_gia_nhap).HasColumnType("decimal(12,2)");
        ct.HasOne(x => x.san_pham)
          .WithMany()
          .HasForeignKey(x => x.ma_san_pham)
          .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureSanPham(ModelBuilder b)
    {
        var dm = b.Entity<DanhMucSanPham>();
        dm.ToTable("danh_muc_san_pham");
        dm.HasKey(x => x.ma_danh_muc);
        dm.Property(x => x.ma_danh_muc).ValueGeneratedOnAdd();
        dm.Property(x => x.ten_danh_muc).HasMaxLength(100).IsRequired();

        var sp = b.Entity<SanPham>();
        sp.ToTable("san_pham");
        sp.HasKey(x => x.ma_san_pham);
        sp.Property(x => x.ma_san_pham).ValueGeneratedOnAdd();
        sp.Property(x => x.ten_san_pham).HasMaxLength(180).IsRequired();
        sp.Property(x => x.don_vi_tinh).HasMaxLength(40).IsRequired();
        sp.Property(x => x.gia_ban).HasColumnType("decimal(12,2)");
        sp.Property(x => x.ngay_nhap).HasColumnType("date");
        sp.Property(x => x.han_su_dung).HasColumnType("date");
        sp.Property(x => x.la_huu_co).HasColumnType("tinyint(1)");
        sp.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        sp.HasOne(x => x.danh_muc)
          .WithMany(d => d.san_phams)
          .HasForeignKey(x => x.ma_danh_muc)
          .OnDelete(DeleteBehavior.Restrict);
        sp.HasMany(x => x.hinh_anhs)
          .WithOne(h => h.san_pham)
          .HasForeignKey(h => h.ma_san_pham)
          .OnDelete(DeleteBehavior.Cascade);
        sp.HasMany(x => x.danh_gias)
          .WithOne(g => g.san_pham)
          .HasForeignKey(g => g.ma_san_pham)
          .OnDelete(DeleteBehavior.Cascade);

        var ha = b.Entity<HinhAnhSanPham>();
        ha.ToTable("hinh_anh_san_pham");
        ha.HasKey(x => x.ma_hinh_anh);
        ha.Property(x => x.ma_hinh_anh).ValueGeneratedOnAdd();
        ha.Property(x => x.duong_dan_hinh_anh).HasMaxLength(500).IsRequired();

        var dg = b.Entity<DanhGiaSanPham>();
        dg.ToTable("danh_gia_san_pham");
        dg.HasKey(x => x.ma_danh_gia);
        dg.Property(x => x.ma_danh_gia).ValueGeneratedOnAdd();
        dg.Property(x => x.so_sao).HasColumnType("tinyint");
        dg.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        dg.Property(x => x.phan_hoi_khach).HasColumnType("text");
        dg.HasOne(x => x.nguoi_dung)
          .WithMany()
          .HasForeignKey(x => x.ma_nguoi_dung)
          .OnDelete(DeleteBehavior.Cascade);
        dg.HasOne(x => x.nguoi_phan_hoi)
          .WithMany()
          .HasForeignKey(x => x.ma_nguoi_phan_hoi)
          .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureSanPhamNguoiDung(ModelBuilder b)
    {
        var spnd = b.Entity<SanPhamNguoiDung>();
        spnd.ToTable("san_pham_nguoi_dung");
        spnd.HasKey(x => new { x.ma_nguoi_dung, x.ma_san_pham, x.loai_tuong_tac });
        spnd.Property(x => x.loai_tuong_tac).HasMaxLength(20).IsRequired();
        spnd.HasOne(x => x.nguoi_dung)
            .WithMany()
            .HasForeignKey(x => x.ma_nguoi_dung)
            .OnDelete(DeleteBehavior.Cascade);
        spnd.HasOne(x => x.san_pham)
            .WithMany()
            .HasForeignKey(x => x.ma_san_pham)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTonKhoNhaCungCap(ModelBuilder b)
    {
        var tkncc = b.Entity<TonKhoNhaCungCap>();
        tkncc.ToTable("ton_kho_nha_cung_cap");
        tkncc.HasKey(x => new { x.ma_nha_cung_cap, x.ma_san_pham });
        tkncc.HasOne(x => x.nha_cung_cap)
            .WithMany(n => n.ton_khos)
            .HasForeignKey(x => x.ma_nha_cung_cap)
            .OnDelete(DeleteBehavior.Cascade);
        tkncc.HasOne(x => x.san_pham)
            .WithMany()
            .HasForeignKey(x => x.ma_san_pham)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureDonHang(ModelBuilder b)
    {
        var dh = b.Entity<DonHang>();
        dh.ToTable("don_hang");
        dh.HasKey(x => x.ma_don_hang);
        dh.Property(x => x.ma_don_hang).ValueGeneratedOnAdd();
        dh.Property(x => x.tong_tien).HasColumnType("decimal(12,2)");
        dh.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        dh.Property(x => x.ghi_chu).HasMaxLength(500);
        dh.HasOne(x => x.nguoi_dung)
          .WithMany()
          .HasForeignKey(x => x.ma_nguoi_dung)
          .OnDelete(DeleteBehavior.Restrict);
        dh.HasOne(x => x.cua_hang)
          .WithMany(c => c.don_hangs)
          .HasForeignKey(x => x.ma_cua_hang)
          .OnDelete(DeleteBehavior.Restrict);
        dh.HasMany(x => x.chi_tiets)
          .WithOne(ct => ct.don_hang)
          .HasForeignKey(ct => ct.ma_don_hang)
          .OnDelete(DeleteBehavior.Cascade);
        dh.HasOne(x => x.dia_chi)
          .WithOne(dc => dc.don_hang)
          .HasForeignKey<DiaChiNguoiNhan>(dc => dc.ma_don_hang)
          .OnDelete(DeleteBehavior.Cascade);
        dh.HasOne(x => x.thanh_toan)
          .WithOne(t => t.don_hang)
          .HasForeignKey<ThanhToan>(t => t.ma_don_hang)
          .OnDelete(DeleteBehavior.Cascade);

        var ct = b.Entity<ChiTietDonHang>();
        ct.ToTable("chi_tiet_don_hang");
        ct.HasKey(x => new { x.ma_don_hang, x.ma_san_pham });
        ct.Property(x => x.don_gia).HasColumnType("decimal(12,2)");
        ct.HasOne(x => x.san_pham)
          .WithMany()
          .HasForeignKey(x => x.ma_san_pham)
          .OnDelete(DeleteBehavior.Restrict);

        var dc = b.Entity<DiaChiNguoiNhan>();
        dc.ToTable("dia_chi_nguoi_nhan");
        dc.HasKey(x => x.ma_don_hang);
        dc.Property(x => x.ma_don_hang).ValueGeneratedNever();
        dc.Property(x => x.ten_nguoi_nhan).HasMaxLength(100).IsRequired();
        dc.Property(x => x.so_dien_thoai).HasMaxLength(20).IsRequired();
        dc.Property(x => x.dia_chi).HasMaxLength(255).IsRequired();

        var tt = b.Entity<ThanhToan>();
        tt.ToTable("thanh_toan");
        tt.HasKey(x => x.ma_don_hang);
        tt.Property(x => x.ma_don_hang).ValueGeneratedNever();
        tt.Property(x => x.phuong_thuc).HasMaxLength(50).IsRequired();
        tt.Property(x => x.ma_giao_dich).HasMaxLength(100).IsRequired();
        tt.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        tt.Property(x => x.ghi_chu).HasMaxLength(255);
        tt.HasOne(x => x.nguoi_xac_nhan)
          .WithMany()
          .HasForeignKey(x => x.ma_nguoi_xac_nhan)
          .OnDelete(DeleteBehavior.SetNull);
    }

    /// <summary>bai_viet — tin do nhân viên bán hàng đăng (không có trong ERD gốc).</summary>
    private static void ConfigureBaiViet(ModelBuilder b)
    {
        var e = b.Entity<BaiViet>();
        e.ToTable("bai_viet");
        e.HasKey(x => x.ma_bai_viet);
        e.Property(x => x.tieu_de).HasMaxLength(255).IsRequired();
        e.Property(x => x.chuyen_muc).HasMaxLength(80);
        // Mỗi dòng là một đường dẫn ảnh — dùng TEXT để lưu được nhiều ảnh.
        e.Property(x => x.hinh_anh).HasColumnType("text");
        e.Property(x => x.mo_ta).HasMaxLength(500);
        e.Property(x => x.noi_dung).HasColumnType("text").IsRequired();
        e.Property(x => x.trang_thai).HasMaxLength(20).IsRequired();
        e.HasOne(x => x.nguoi_dung)
          .WithMany()
          .HasForeignKey(x => x.ma_nguoi_dung)
          .OnDelete(DeleteBehavior.Cascade);
    }
}
