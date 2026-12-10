-- =====================================================================
--  02_seed.sql : DỮ LIỆU MẪU (chạy sau 01_schema.sql)
--  Gồm: 4 cửa hàng, 8 danh mục, 42 sản phẩm, tài khoản cho từng vai trò,
--        tồn kho, đơn hàng, thanh toán, đánh giá, phiếu nhập kho.
--  Mật khẩu mặc định của MỌI tài khoản mẫu:  123456
--  Dùng INSERT IGNORE nên chạy lại sẽ không tạo trùng dữ liệu.
-- =====================================================================

USE organic_chain;

-- Mã băm (PBKDF2) của mật khẩu "123456" theo chuẩn ASP.NET Core Identity
SET @mk = 'AQAAAAIAAYagAAAAEJf5FnvL+zgDV9Dgws1Spu3PRP9ttqRH6qgZ/hg/mgUY8hkupacFTO9AXGvGI9A6Ig==';

-- ---------------------------------------------------------------------
-- CỬA HÀNG (4 chi nhánh)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO cua_hang (ma_cua_hang, ten_cua_hang, dia_chi, so_dien_thoai, trang_thai) VALUES
(1, 'Organic Cầu Giấy',   '72 Nguyễn Khang, Cầu Giấy, Hà Nội',            '02437560001', 'hoat_dong'),
(2, 'Organic Tây Hồ',     '45 Tô Ngọc Vân, Tây Hồ, Hà Nội',               '02437560002', 'hoat_dong'),
(3, 'Organic Quận 1',     '15 Nguyễn Du, Quận 1, TP. Hồ Chí Minh',       '02838220003', 'hoat_dong'),
(4, 'Organic Đà Nẵng',    '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng',      '02363822004', 'hoat_dong');

-- ---------------------------------------------------------------------
-- NGƯỜI DÙNG (mọi tác nhân)  -- mật khẩu: 123456
--   admin@organic.vn            : admin
--   truong.caugiay@organic.vn   : cửa hàng trưởng (cửa hàng 1)
--   banhang.caugiay@organic.vn  : nhân viên bán hàng (cửa hàng 1)
--   kho.caugiay@organic.vn      : nhân viên kho (cửa hàng 1)
--   ... tương tự cho tayho (2), quan1 (3), danang (4)
--   dalatxanh@organic.vn ...    : nhà cung cấp
--   hang.nguyen@gmail.com ...   : khách hàng
-- ---------------------------------------------------------------------
INSERT IGNORE INTO nguoi_dung
  (ma_nguoi_dung, ho_ten, email, mat_khau, so_dien_thoai, dia_chi, ngay_sinh, anh_dai_dien, vai_tro, trang_thai, ngay_tao, ngay_cap_nhat) VALUES
(1,  'Ban Quản trị Organic',    'admin@organic.vn',          @mk, '02437560000', '72 Nguyễn Khang, Cầu Giấy, Hà Nội',        NULL,        NULL, 'admin',             'hoat_dong', '2026-01-05 08:00:00', NULL),
(2,  'Trần Quốc Bảo',           'truong.caugiay@organic.vn', @mk, '0902000002',  '25 Tô Hiến Thành, Hai Bà Trưng, Hà Nội',    '1988-03-12', NULL, 'cua_hang_truong',   'hoat_dong', '2026-01-10 08:00:00', NULL),
(3,  'Lê Thu Hà',               'banhang.caugiay@organic.vn',@mk, '0902000003',  '36 Xuân Thủy, Cầu Giấy, Hà Nội',            '1996-07-21', NULL, 'nhan_vien_ban_hang','hoat_dong', '2026-02-01 08:00:00', NULL),
(4,  'Phạm Văn Hòa',            'kho.caugiay@organic.vn',    @mk, '0902000004',  '10 Hoàng Quốc Việt, Cầu Giấy, Hà Nội',      '1992-11-02', NULL, 'nhan_vien_kho',     'hoat_dong', '2026-02-01 08:00:00', NULL),
(5,  'Đặng Minh Tuấn',          'truong.tayho@organic.vn',   @mk, '0902000005',  '50 Âu Cơ, Tây Hồ, Hà Nội',                  '1987-05-19', NULL, 'cua_hang_truong',   'hoat_dong', '2026-01-12 08:00:00', NULL),
(6,  'Võ Ngọc Mai',             'banhang.tayho@organic.vn',  @mk, '0902000006',  '12 Thụy Khuê, Tây Hồ, Hà Nội',              '1999-02-14', NULL, 'nhan_vien_ban_hang','hoat_dong', '2026-02-05 08:00:00', NULL),
(7,  'Bùi Đức Thắng',           'kho.tayho@organic.vn',      @mk, '0902000007',  '214 Âu Cơ, Tây Hồ, Hà Nội',                 '1993-09-30', NULL, 'nhan_vien_kho',     'hoat_dong', '2026-02-05 08:00:00', NULL),
(8,  'Hoàng Gia Huy',           'truong.quan1@organic.vn',   @mk, '0902000008',  '30 Lê Lợi, Quận 1, TP. Hồ Chí Minh',        '1989-12-08', NULL, 'cua_hang_truong',   'hoat_dong', '2026-01-15 08:00:00', NULL),
(9,  'Nguyễn Thị Lan',          'banhang.quan1@organic.vn',  @mk, '0902000009',  '88 Đinh Tiên Hoàng, Quận 1, TP. Hồ Chí Minh','1998-04-03', NULL, 'nhan_vien_ban_hang','hoat_dong', '2026-02-10 08:00:00', NULL),
(10, 'Lý Thanh Tùng',           'kho.quan1@organic.vn',      @mk, '0902000010',  '5 Nguyễn Bỉnh Khiêm, Quận 1, TP. Hồ Chí Minh','1994-06-26',NULL, 'nhan_vien_kho',     'hoat_dong', '2026-02-10 08:00:00', NULL),
(11, 'Nông trại Đà Lạt Xanh',   'dalatxanh@organic.vn',      @mk, '02633555011', 'Đường Ankroet, Lạc Dương, Lâm Đồng',        NULL,        NULL, 'nha_cung_cap',      'hoat_dong', '2026-01-20 08:00:00', NULL),
(12, 'Thủy sản Biển Xanh',      'bienxanh@organic.vn',       @mk, '02583666012', '60 Trần Phú, Nha Trang, Khánh Hòa',         NULL,        NULL, 'nha_cung_cap',      'hoat_dong', '2026-01-20 08:00:00', NULL),
(13, 'Sữa sạch Mộc Châu',       'mocchau@organic.vn',        @mk, '02126888013', '128 Quốc lộ 43, Mộc Châu, Sơn La',           NULL,        NULL, 'nha_cung_cap',      'hoat_dong', '2026-01-20 08:00:00', NULL),
(14, 'Ngũ cốc Nguyên Xanh',     'nguyenxanh@organic.vn',     @mk, '02773888014', '25 Quốc lộ 30, Hồng Ngự, Đồng Tháp',         NULL,        NULL, 'nha_cung_cap',      'hoat_dong', '2026-01-20 08:00:00', NULL),
(15, 'Nguyễn Thu Hằng',         'hang.nguyen@gmail.com',     @mk, '0912345678',  '12 Xuân Thủy, Cầu Giấy, Hà Nội',            '1996-04-21', NULL, 'khach_hang',        'hoat_dong', '2026-06-01 09:00:00', NULL),
(16, 'Phan Đức Long',           'long.phan@gmail.com',       @mk, '0934567890',  '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh','1990-09-15',NULL, 'khach_hang',        'hoat_dong', '2026-06-03 10:00:00', NULL),
(17, 'Đỗ Mỹ Linh',              'linh.do@gmail.com',         @mk, '0967890123',  '45 Tô Ngọc Vân, Tây Hồ, Hà Nội',             '1999-01-30', NULL, 'khach_hang',        'hoat_dong', '2026-06-05 14:00:00', NULL),
(18, 'Vũ Hoàng Nam',            'nam.vu@gmail.com',          @mk, '0901234567',  '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng',     '1985-07-08', NULL, 'khach_hang',        'hoat_dong', '2026-06-07 16:30:00', NULL),
(19, 'Mai Chí Cường',           'truong.danang@organic.vn',  @mk, '0902000019',  '20 Ông Ích Khiêm, Hải Châu, Đà Nẵng',        '1986-10-11', NULL, 'cua_hang_truong',   'hoat_dong', '2026-01-18 08:00:00', NULL),
(20, 'Hà Bích Ngọc',            'banhang.danang@organic.vn', @mk, '0902000020',  '156 Nguyễn Thị Minh Khai, Đà Nẵng',         '1997-03-25', NULL, 'nhan_vien_ban_hang','hoat_dong', '2026-02-12 08:00:00', NULL),
(21, 'Tô Văn Kiệt',             'kho.danang@organic.vn',     @mk, '0902000021',  '723 Ngũ Hành Sơn, Ngũ Hành Sơn, Đà Nẵng',    '1991-08-17', NULL, 'nhan_vien_kho',     'hoat_dong', '2026-02-12 08:00:00', NULL),
(22, 'Cơ sở chế biến Bếp Xanh', 'bepxanh@organic.vn',        @mk, '02803888022', '15 Lý Tự Trọng, Ninh Kiều, Cần Thơ',          NULL,        NULL, 'nha_cung_cap',      'hoat_dong', '2026-02-15 08:00:00', NULL),
(23, 'Cơ sở thủy sản Phú Quốc','haisanphuquoc@organic.vn',   @mk, '02973888023', 'Bãi Trường, Dương Đông, Phú Quốc, Kiên Giang',NULL,       NULL, 'nha_cung_cap',      'hoat_dong', '2026-02-15 08:00:00', NULL);

-- ---------------------------------------------------------------------
-- NHÂN VIÊN (ma_nhan_vien trùng với ma_nguoi_dung)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO nhan_vien (ma_nhan_vien, ma_cua_hang, chuc_vu, cccd, ngay_vao_lam, trang_thai) VALUES
(2,  1, 'cua_hang_truong',    '001088001234567', '2026-01-10', 'dang_lam'),
(3,  1, 'nhan_vien_ban_hang', '001088001234568', '2026-02-01', 'dang_lam'),
(4,  1, 'nhan_vien_kho',      '001088001234569', '2026-02-01', 'dang_lam'),
(5,  2, 'cua_hang_truong',    '001088001234575', '2026-01-12', 'dang_lam'),
(6,  2, 'nhan_vien_ban_hang', '001088001234576', '2026-02-05', 'dang_lam'),
(7,  2, 'nhan_vien_kho',      '001088001234577', '2026-02-05', 'dang_lam'),
(8,  3, 'cua_hang_truong',    '001088001234588', '2026-01-15', 'dang_lam'),
(9,  3, 'nhan_vien_ban_hang', '001088001234589', '2026-02-10', 'dang_lam'),
(10, 3, 'nhan_vien_kho',      '001088001234590', '2026-02-10', 'dang_lam'),
(19, 4, 'cua_hang_truong',    '001088001234619', '2026-01-18', 'dang_lam'),
(20, 4, 'nhan_vien_ban_hang', '001088001234620', '2026-02-12', 'dang_lam'),
(21, 4, 'nhan_vien_kho',      '001088001234621', '2026-02-12', 'dang_lam');

-- ---------------------------------------------------------------------
-- NHÀ CUNG CẤP
-- ---------------------------------------------------------------------
INSERT IGNORE INTO nha_cung_cap (ma_nha_cung_cap, ten_nha_cung_cap, xuat_xu, loai_nha_cung_cap, trang_thai) VALUES
(11, 'Nông trại Đà Lạt Xanh', 'Đà Lạt, Lâm Đồng',    'nong_trai',        'dang_hop_tac'),
(12, 'Thủy sản Biển Xanh',    'Nha Trang, Khánh Hòa','co_so_thuy_san',   'dang_hop_tac'),
(13, 'Sữa sạch Mộc Châu',     'Mộc Châu, Sơn La',    'nong_trai',        'dang_hop_tac'),
(14, 'Ngũ cốc Nguyên Xanh',   'Đồng Tháp',           'co_so_che_bien',   'dang_hop_tac'),
(22, 'Cơ sở chế biến Bếp Xanh','Cần Thơ',            'co_so_che_bien',   'dang_hop_tac'),
(23, 'Cơ sở thủy sản Phú Quốc','Phú Quốc, Kiên Giang','co_so_thuy_san',  'dang_hop_tac');

-- ---------------------------------------------------------------------
-- DANH MỤC SẢN PHẨM
-- ---------------------------------------------------------------------
INSERT IGNORE INTO danh_muc_san_pham (ma_danh_muc, ten_danh_muc, mo_ta) VALUES
(1, 'Rau củ quả',            'Rau, củ, quả tươi trồng theo tiêu chuẩn VietGAP và hữu cơ.'),
(2, 'Sữa & trứng',           'Sữa, trứng và các sản phẩm từ sữa sạch, tươi mỗi ngày.'),
(3, 'Thịt sạch',             'Thịt heo, gà, bò có nguồn gốc rõ ràng, kiểm định thú y.'),
(4, 'Hải sản',               'Cá, tôm, cua tươi sống, đánh bắt và nuôi trồng bền vững.'),
(5, 'Bánh mì & bánh ngọt',   'Bánh mì, bánh ngọt nướng tươi mỗi ngày, không chất bảo quản.'),
(6, 'Ngũ cốc & mì',          'Ngũ cốc nguyên hạt, yến mạch, mì Ý và các sản phẩm ăn kiêng.'),
(7, 'Đồ uống',               'Nước ép trái cây nguyên chất, trà và đồ uống tốt cho sức khỏe.'),
(8, 'Đồ ăn vặt',             'Hạt dinh dưỡng, socola đen và đồ ăn vặt lành mạnh.');

-- ---------------------------------------------------------------------
-- SẢN PHẨM (ma_san_pham trùng với số thứ tự ảnh images/product-thumb-N.png)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO san_pham
  (ma_san_pham, ma_danh_muc, ten_san_pham, mo_ta, cach_bao_quan, don_vi_tinh, gia_ban, so_luong,
   ngay_nhap, han_su_dung, nang_luong_kcal, protein_g, chat_beo_g, carbohydrate_g, chat_xo_g, la_huu_co, trang_thai, ngay_tao) VALUES
(1,  5, 'Bánh mì nguyên cám',            'Bánh mì nguyên cám nướng mỗi sáng, giàu chất xơ, không chất bảo quản.',              'Nơi khô ráo, dùng trong 3 ngày hoặc trữ đông.',        'gói 400g',    45000, 0, '2026-12-01', '2026-12-05', 244.00,  9.00,  3.50, 41.00,  7.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(2,  6, 'Yến mạch nguyên hạt',           'Yến mạch hữu cơ nguyên hạt, thích hợp cho bữa sáng lành mạnh.',                     'Đậy kín, nơi khô mát, tránh ánh nắng trực tiếp.',        'hộp 500g',    89000, 0, '2026-11-20', '2027-11-20', 377.00, 13.00,  7.00, 67.00, 10.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(3,  2, 'Phô mai Cheddar nguyên khối',   'Phô mai Cheddar vị đậm, làm từ sữa tươi nguyên chất.',                             'Bảo quản lạnh 2-4°C, dùng trong 10 ngày sau khi mở.',   'khối 250g',   135000, 0, '2026-11-28', '2027-02-28', 403.00, 25.00, 33.00,  1.30,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(4,  1, 'Rau bina baby hữu cơ',          'Rau bina baby trồng hữu cơ, thu hoạch trong ngày.',                                'Trữ lạnh 2-4°C, dùng tốt nhất trong 2 ngày.',            'gói 200g',    39000, 0, '2026-12-02', '2026-12-06',  23.00,  2.90,  0.40,  3.60,  2.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(5,  1, 'Rau chân vịt tươi',             'Rau chân vịt tươi xanh từ nông trại Đà Lạt, không thuốc trừ sâu.',                  'Trữ lạnh 2-4°C, dùng tốt nhất trong 2 ngày.',            'bó 300g',     35000, 0, '2026-12-02', '2026-12-06',  23.00,  2.90,  0.40,  3.60,  2.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(6,  4, 'Cá hồi tươi',                   'Cá hồi phi lê tươi, giàu Omega-3, bảo quản lạnh nghiêm ngặt.',                       'Bảo quản lạnh 0-2°C, dùng trong 24 giờ hoặc trữ đông.', 'khay 300g',   289000, 0, '2026-12-03', '2026-12-05', 208.00, 20.00, 13.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(7,  6, 'Mì Spaghetti nhập khẩu Ý',      'Mì Spaghetti lúa mì durum nhập khẩu trực tiếp từ Ý.',                              'Nơi khô ráo, tránh ẩm.',                                'gói 500g',    62000, 0, '2026-11-10', '2028-05-10', 371.00, 13.00,  1.50, 74.00,  3.20, 0, 'dang_ban', '2026-06-01 08:00:00'),
(8,  1, 'Táo xanh Granny Smith',         'Táo xanh giòn, vị chua nhẹ, nhập khẩu tươi mỗi tuần.',                             'Trữ lạnh 0-4°C.',                                       'kg',          95000, 0, '2026-11-30', '2026-12-20',  52.00,  0.30,  0.20, 13.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(9,  2, 'Sữa tươi hữu cơ ít béo 2%',     'Sữa tươi hữu cơ thanh trùng, không đường, không chất bảo quản.',                    'Bảo quản lạnh 2-6°C, lắc đều trước khi dùng.',           'hộp 1 lít',   48000, 0, '2026-12-01', '2026-12-10',  50.00,  3.40,  2.00,  4.80,  0.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(10, 2, 'Sữa chua Hy Lạp không đường',   'Sữa chua Hy Lạp đặc mịn, nhiều protein, tốt cho tiêu hóa.',                         'Bảo quản lạnh 2-6°C.',                                  'hũ 500g',     59000, 0, '2026-11-30', '2026-12-14',  59.00, 10.00,  0.40,  3.60,  0.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(11, 7, 'Nước cam ép nguyên chất',       'Nước cam ép 100%, không bã, không đường thêm.',                                     'Bảo quản lạnh, dùng trong 3 ngày sau khi mở.',           'chai 1 lít',  52000, 0, '2026-12-03', '2026-12-08',  45.00,  0.70,  0.20, 10.40,  0.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(12, 1, 'Cam tươi',                      'Cam sành mọng nước, giàu vitamin C, trồng theo tiêu chuẩn VietGAP.',                'Nơi thoáng mát, dùng trong 7 ngày.',                     'kg',          55000, 0, '2026-12-01', '2026-12-15',  47.00,  0.90,  0.10, 11.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(13, 8, 'Socola đen thủ công',           'Socola đen 70% cacao, làm thủ công từ hạt cacao hữu cơ.',                           'Nơi khô mát, nhiệt độ dưới 22°C.',                       'thanh 100g',  79000, 0, '2026-11-15', '2027-06-15', 546.00,  4.90, 31.00, 60.00,  3.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(14, 1, 'Cần tây xanh',                  'Cần tây giòn ngọt, thích hợp làm salad, nước ép detox.',                            'Bọc kín, trữ lạnh 2-4°C trong 5 ngày.',                  'bó 500g',     32000, 0, '2026-12-03', '2026-12-08',  16.00,  0.70,  0.20,  3.00,  1.60, 1, 'dang_ban', '2026-06-01 08:00:00'),
(15, 5, 'Bánh mì sandwich',              'Bánh mì sandwich mềm thơm, làm từ bột mì hữu cơ.',                                  'Nơi khô ráo, dùng trong 3 ngày.',                        'gói 350g',    32000, 0, '2026-12-02', '2026-12-07', 265.00,  8.50,  3.20, 49.00,  2.70, 0, 'dang_ban', '2026-06-01 08:00:00'),
(16, 1, 'Táo Honeycrisp',                'Táo Honeycrisp giòn ngọt, nhập khẩu từ Mỹ.',                                        'Trữ lạnh 0-4°C.',                                       'kg',         129000, 0, '2026-11-28', '2026-12-25',  52.00,  0.30,  0.20, 13.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(17, 5, 'Bánh mì ngũ cốc',               'Bánh mì ngũ cốc nhiều hạt, thích hợp cho người ăn kiêng.',                          'Nơi khô ráo, dùng trong 4 ngày.',                        'ổ 450g',      52000, 0, '2026-12-02', '2026-12-08', 250.00,  9.00,  3.00, 44.00,  6.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(18, 1, 'Túi trái cây tươi trộn',        'Táo, đào và nho tươi trộn sẵn, tiện mang theo và dùng ngay.',                       'Trữ lạnh, dùng trong 2 ngày.',                           'gói 500g',   119000, 0, '2026-12-03', '2026-12-07',  50.00,  0.60,  0.30, 12.50,  1.80, 1, 'dang_ban', '2026-06-01 08:00:00'),
(19, 7, 'Nước ép dưa lưới Sunstar',      'Nước ép dưa lưới tươi mát, không chất bảo quản.',                                   'Bảo quản lạnh, dùng trong 3 ngày.',                      'chai 500ml',  45000, 0, '2026-12-03', '2026-12-07',  34.00,  0.50,  0.10,  8.00,  0.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(20, 7, 'Nước ép dưa lưới tươi',         'Nước ép dưa lưới ép lạnh, giữ trọn vị ngọt tự nhiên.',                              'Bảo quản lạnh, dùng trong 3 ngày.',                      'chai 500ml',  48000, 0, '2026-12-03', '2026-12-07',  39.00,  0.60,  0.20,  9.00,  0.50, 1, 'dang_ban', '2026-06-01 08:00:00'),
(21, 7, 'Trà túi lọc lựu',               'Trà túi lọc hương lựu từ nguyên liệu trồng hữu cơ, không hương liệu.',              'Nơi khô ráo, tránh ẩm và ánh nắng.',                     'hộp 20 túi',  69000, 0, '2026-11-01', '2027-11-01',   2.00,  0.00,  0.00,  0.30,  0.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(22, 8, 'Socola đen nguyên chất',        'Socola đen nguyên chất cao cấp, hậu vị thanh.',                                     'Nơi khô mát, nhiệt độ dưới 22°C.',                       'hộp 150g',    99000, 0, '2026-10-20', '2027-04-20', 580.00,  7.00, 40.00, 46.00,  8.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(23, 1, 'Dưa hấu ruột đỏ',               'Dưa hấu ruột đỏ giòn ngọt, thu hoạch chín tự nhiên.',                               'Nơi thoáng mát, bọc kín khi đã cắt.',                    'quả 1,5kg',   65000, 0, '2026-12-01', '2026-12-10',  30.00,  0.60,  0.20,  7.60,  0.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(24, 8, 'Bơ đậu phộng nguyên chất',      'Bơ đậu phộng 100% từ đậu phộng rang, không đường, không dầu cọ.',                    'Đậy kín, nơi khô mát; làm sạch mép hũ sau khi dùng.',     'hũ 500g',    159000, 0, '2026-10-05', '2027-10-05', 588.00, 25.00, 50.00, 20.00,  6.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(25, 8, 'Hạt dẻ cười rang muối',         'Hạt dẻ cười rang muối nhẹ, giàu protein và chất béo tốt.',                           'Đậy kín, nơi khô mát.',                                 'gói 250g',   189000, 0, '2026-09-15', '2027-09-15', 560.00, 20.00, 45.00, 28.00, 10.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(26, 7, 'Nước ép trái cây hỗn hợp',      'Nước ép hỗn hợp cam, xoài và dâu, không đường thêm.',                               'Bảo quản lạnh, dùng trong 3 ngày.',                      'chai 750ml',  59000, 0, '2026-12-03', '2026-12-09',  42.00,  0.50,  0.10,  9.80,  0.30, 1, 'dang_ban', '2026-06-01 08:00:00'),
(27, 6, 'Thanh ngũ cốc granola',         'Thanh ngũ cốc granola với yến mạch, hạt và mật ong, tiện cho bữa sáng.',            'Nơi khô ráo, tránh nắng.',                              'hộp 6 thanh', 75000, 0, '2026-11-25', '2027-06-25', 450.00,  8.00, 16.00, 66.00,  5.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(28, 8, 'Hạt điều rang muối',            'Hạt điều Bình Phước rang muối, giòn béo, không chất bảo quản.',                      'Đậy kín, nơi khô mát.',                                 'gói 200g',   145000, 0, '2026-10-10', '2027-04-10', 553.00, 18.00, 44.00, 30.00,  3.30, 1, 'dang_ban', '2026-06-01 08:00:00'),
(29, 1, 'Cà chua bi hữu cơ',             'Cà chua bi hữu cơ ngọt tự nhiên, phù hợp cho salad và món ăn cho trẻ.',              'Nơi thoáng mát, không trữ lạnh quá lâu.',                'hộp 250g',    28000, 0, '2026-12-03', '2026-12-09',  18.00,  0.90,  0.20,  3.90,  1.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(30, 7, 'Nước ép táo đóng lon',          'Nước ép táo nguyên chất đóng lon tiện lợi, không đường thêm.',                      'Nơi khô ráo, mát; uống lạnh ngon hơn.',                  'lon 330ml',   32000, 0, '2026-11-12', '2027-05-12',  46.00,  0.10,  0.00, 11.30,  0.20, 0, 'ngung_ban', '2026-06-01 08:00:00'),
(31, 4, 'Tôm sú tươi',                   'Tôm sú tươi sống, chắc thịt, đánh bắt trong ngày.',                                  'Bảo quản lạnh 0-2°C, dùng trong 24 giờ.',                'kg',         320000, 0, '2026-12-05', '2026-12-07',  99.00, 24.00,  0.30,  0.20,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(32, 4, 'Cua biển gạch',                 'Cua biển còn sống, nhiều gạch, thịt chắc ngọt.',                                    'Giữ nơi thoáng mát, chế biến trong ngày.',               'kg',         450000, 0, '2026-12-05', '2026-12-06',  97.00, 19.00,  1.50,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(33, 4, 'Mực ống tươi',                  'Mực ống tươi làm sạch sơ, thích hợp nướng và xào.',                                  'Bảo quản lạnh 0-2°C, dùng trong 24 giờ.',                'kg',         260000, 0, '2026-12-05', '2026-12-07',  92.00, 16.00,  1.40,  3.10,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(34, 4, 'Nghêu trắng',                   'Nghêu trắng ngâm cát sạch, tươi sống.',                                             'Giữ trong nước lạnh có muối nhẹ, dùng trong ngày.',      'kg',         120000, 0, '2026-12-05', '2026-12-06',  86.00, 14.70,  1.00,  3.60,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(35, 4, 'Cá chẽm phi lê',                'Cá chẽm phi lê tươi, ít xương, giàu đạm.',                                          'Bảo quản lạnh 0-2°C hoặc trữ đông.',                     'khay 500g',  210000, 0, '2026-12-05', '2026-12-07',  96.00, 20.00,  1.70,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(36, 4, 'Cá thu Na Uy',                  'Cá thu Na Uy nhập khẩu, thịt chắc, giàu Omega-3.',                                  'Bảo quản lạnh 0-2°C, dùng trong 2 ngày.',                'khay 400g',  185000, 0, '2026-12-05', '2026-12-07', 205.00, 19.00, 13.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(37, 4, 'Tôm hùm sống',                  'Tôm hùm sống loại 1, thịt ngọt chắc.',                                              'Giữ trong bể nước biển, chế biến trong ngày.',           'con 500g',   620000, 0, '2026-12-05', '2026-12-06',  90.00, 19.00,  1.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(38, 5, 'Bánh quy yến mạch',             'Bánh quy yến mạch giòn, ít đường, tốt cho bữa phụ.',                                'Nơi khô ráo, đậy kín sau khi mở.',                       'hộp 200g',    65000, 0, '2026-12-02', '2027-03-02', 420.00,  8.00, 16.00, 62.00,  5.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(39, 6, 'Mì Udon tươi',                   'Mì Udon tươi dai mềm, dùng cho món nước và món xào.',                               'Trữ lạnh 2-4°C, dùng trong 5 ngày.',                     'gói 400g',    48000, 0, '2026-12-02', '2026-12-07', 140.00,  4.50,  1.00, 29.00,  1.20, 0, 'dang_ban', '2026-06-01 08:00:00'),
(40, 7, 'Nước ép cà rốt',                'Nước ép cà rốt tươi, không đường, giàu vitamin A.',                                 'Bảo quản lạnh, dùng trong 2 ngày.',                       'chai 500ml',  39000, 0, '2026-12-03', '2026-12-05',  40.00,  0.90,  0.20,  9.60,  0.80, 1, 'dang_ban', '2026-06-01 08:00:00'),
(41, 8, 'Mứt dâu tây',                   'Mứt dâu tây nấu thủ công, ít đường, không chất bảo quản.',                          'Đậy kín, bảo quản lạnh sau khi mở.',                      'hũ 250g',     72000, 0, '2026-11-25', '2027-05-25', 250.00,  0.60,  0.10, 62.00,  1.60, 1, 'dang_ban', '2026-06-01 08:00:00'),
(42, 5, 'Bánh mì gối sữa',               'Bánh mì gối mềm thơm vị sữa, làm từ bột mì hữu cơ.',                                'Nơi khô ráo, dùng trong 4 ngày.',                        'gói 350g',    35000, 0, '2026-12-02', '2026-12-08', 270.00,  8.00,  4.00, 48.00,  2.50, 1, 'dang_ban', '2026-06-01 08:00:00');

-- ---------------------------------------------------------------------
-- TỒN KHO NHÀ CUNG CẤP (số lượng mặt hàng hiện có, NCC tự cập nhật)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho_nha_cung_cap (ma_nha_cung_cap, ma_san_pham, so_luong, ngay_cap_nhat) VALUES
(11,  4, 180, NOW()), (11,  5, 150, NOW()), (11,  3,  80, NOW()), (11,  9, 120, NOW()),
(12,  6, 100, NOW()), (12, 31,  60, NOW()), (12, 33,  55, NOW()), (12, 35,  40, NOW()), (12, 37,  15, NOW()),
(13,  9, 160, NOW()), (13, 10,  90, NOW()), (13,  3,  60, NOW()),
(14,  2, 300, NOW()), (14,  7, 250, NOW()), (14, 13, 120, NOW()),
(14, 38, 150, NOW()), (14, 39, 200, NOW()), (14, 40, 180, NOW()), (14, 41,  90, NOW()), (14, 42, 140, NOW()),
(22, 38, 160, NOW()), (22, 39, 120, NOW()), (22, 40, 200, NOW()), (22, 41,  70, NOW()), (22, 42, 130, NOW()),
(23, 31,  90, NOW()), (23, 32,  45, NOW()), (23, 33,  60, NOW()), (23, 34, 100, NOW()), (23, 35,  55, NOW()), (23, 36,  75, NOW()), (23, 37,  20, NOW());

-- ---------------------------------------------------------------------
-- HÌNH ẢNH SẢN PHẨM (1 hình chính + hình phụ cho 5 sản phẩm đầu)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO hinh_anh_san_pham (ma_hinh_anh, ma_san_pham, duong_dan_hinh_anh) VALUES
(1,  1,  '/images/product-thumb-1.png'),   (2,  2,  '/images/product-thumb-2.png'),
(3,  3,  '/images/product-thumb-3.png'),   (4,  4,  '/images/product-thumb-4.png'),
(5,  5,  '/images/product-thumb-5.png'),   (6,  6,  '/images/product-thumb-6.png'),
(7,  7,  '/images/product-thumb-7.png'),   (8,  8,  '/images/product-thumb-8.png'),
(9,  9,  '/images/product-thumb-9.png'),   (10, 10, '/images/product-thumb-10.png'),
(11, 11, '/images/product-thumb-11.png'),  (12, 12, '/images/product-thumb-12.png'),
(13, 13, '/images/product-thumb-13.png'),  (14, 14, '/images/product-thumb-14.png'),
(15, 15, '/images/product-thumb-15.png'),  (16, 16, '/images/product-thumb-16.png'),
(17, 17, '/images/product-thumb-17.png'),  (18, 18, '/images/product-thumb-18.png'),
(19, 19, '/images/product-thumb-19.png'),  (20, 20, '/images/product-thumb-20.png'),
(21, 21, '/images/product-thumb-21.png'),  (22, 22, '/images/product-thumb-22.png'),
(23, 23, '/images/product-thumb-23.png'),  (24, 24, '/images/product-thumb-24.png'),
(25, 25, '/images/product-thumb-25.png'),  (26, 26, '/images/product-thumb-26.png'),
(27, 27, '/images/product-thumb-27.png'),  (28, 28, '/images/product-thumb-28.png'),
(29, 29, '/images/product-thumb-29.png'),  (30, 30, '/images/product-thumb-30.png'),
(106, 31, '/images/product-thumb-6.png'),  (107, 32, '/images/product-thumb-8.png'),
(108, 33, '/images/product-thumb-10.png'), (109, 34, '/images/product-thumb-12.png'),
(110, 35, '/images/product-thumb-14.png'), (111, 36, '/images/product-thumb-16.png'),
(112, 37, '/images/product-thumb-18.png'), (113, 38, '/images/product-thumb-1.png'),
(114, 39, '/images/product-thumb-7.png'),  (115, 40, '/images/product-thumb-11.png'),
(116, 41, '/images/product-thumb-13.png'), (117, 42, '/images/product-thumb-15.png'),
(101, 1, '/images/product-large-1.jpg'),   (102, 2, '/images/product-large-2.jpg'),
(103, 3, '/images/product-large-3.jpg'),   (104, 4, '/images/product-large-4.jpg'),
(105, 5, '/images/product-large-5.jpg');

-- ---------------------------------------------------------------------
-- TỒN KHO theo từng cửa hàng (công thức chỉ để tạo số liệu mẫu đa dạng:
-- có cửa hàng hết hàng, có cửa hàng sắp hết hàng)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho (ma_cua_hang, ma_san_pham, so_luong_ton, ngay_cap_nhat)
SELECT c.ma_cua_hang, p.ma_san_pham,
       GREATEST(0, (p.ma_san_pham * 7 + c.ma_cua_hang * 11) MOD 90
                  - CASE WHEN p.ma_san_pham IN (6, 13, 25) THEN 20 ELSE 0 END),
       NOW()
FROM cua_hang c CROSS JOIN san_pham p;

-- Cập nhật tổng số lượng sản phẩm của toàn chuỗi
UPDATE san_pham p
SET p.so_luong = (SELECT COALESCE(SUM(t.so_luong_ton), 0) FROM ton_kho t WHERE t.ma_san_pham = p.ma_san_pham);

-- ---------------------------------------------------------------------
-- ĐƠN HÀNG
-- ---------------------------------------------------------------------
INSERT IGNORE INTO don_hang (ma_don_hang, ma_nguoi_dung, ma_cua_hang, ngay_dat, tong_tien, trang_thai, ghi_chu) VALUES
(1,  15,   1, '2026-11-20 09:15:00',  151000, 'da_giao',    NULL),
(2,  17,   1, '2026-11-24 16:20:00',  258000, 'da_giao',    'Gọi trước khi giao'),
(3,  15,   1, '2026-11-28 10:05:00',  545000, 'da_giao',    NULL),
(4,  18,   1, '2026-12-01 20:30:00',  345000, 'dang_giao',  'Giao giờ hành chính'),
(5,  17,   1, '2026-12-03 08:45:00',  131000, 'cho_xu_ly',  'Thanh toán ví điện tử thất bại'),
(6,  15,   1, '2026-12-03 19:10:00',  402000, 'cho_xu_ly',  NULL),
(7,  17,   2, '2026-11-18 11:00:00',  326000, 'da_giao',    NULL),
(8,  16,   2, '2026-11-27 14:35:00',  231000, 'da_giao',    NULL),
(9,  15,   2, '2026-12-02 09:00:00',  348000, 'da_xac_nhan','Đã chuyển khoản'),
(10, 18,   2, '2026-11-25 13:20:00',  224000, 'da_huy',     'Khách hàng hủy đơn'),
(11, 16,   3, '2026-11-22 10:10:00',  805000, 'da_giao',    NULL),
(12, 16,   3, '2026-12-03 17:45:00',  489000, 'cho_xu_ly',  NULL),
(13, NULL, 3, '2026-12-03 12:30:00',   97000, 'da_giao',    'Bán tại quầy'),
(14, 18,   4, '2026-12-02 16:00:00',  218000, 'da_giao',    NULL),
(15, 18,   4, '2026-12-04 07:50:00',  170000, 'cho_xu_ly',  'Nhận hàng buổi tối');

INSERT IGNORE INTO chi_tiet_don_hang (ma_don_hang, ma_san_pham, so_luong, don_gia) VALUES
(1,  4, 2,  39000), (1,  9, 1,  48000),
(2, 16, 1, 129000), (2, 11, 2,  52000),
(3,  2, 2,  89000), (3, 10, 3,  59000), (3,  8, 2,  95000),
(4,  6, 1, 289000), (4, 29, 2,  28000),
(5,  4, 1,  39000), (5,  5, 1,  35000), (5, 14, 1,  32000),
(6, 13, 2,  79000), (6, 22, 1,  99000), (6, 28, 1, 145000),
(7,  9, 2,  48000), (7, 12, 3,  55000), (7, 23, 1,  65000),
(8,  1, 2,  45000), (8, 15, 2,  32000), (8, 17, 1,  52000),
(9, 24, 1, 159000), (9, 25, 1, 189000),
(10, 7, 2,  62000), (10, 27, 1,  75000),
(11, 6, 2, 289000), (11, 4, 3,  39000), (11, 12, 2, 55000),
(12, 10, 4, 59000), (12, 3, 1, 135000), (12, 26, 2, 59000),
(13, 1, 1,  45000), (13, 11, 1, 52000),
(14, 5, 2,  35000), (14, 29, 1, 28000), (14, 8, 1,  95000),
(15, 11, 1, 52000), (15, 20, 1, 48000), (15, 19, 1, 45000);

INSERT IGNORE INTO dia_chi_nguoi_nhan (ma_don_hang, ten_nguoi_nhan, so_dien_thoai, dia_chi) VALUES
(1,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(2,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(3,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(4,  'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng'),
(5,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(6,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(7,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(8,  'Phan Đức Long',   '0934567890', '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh'),
(9,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(10, 'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng'),
(11, 'Phan Đức Long',   '0934567890', '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh'),
(12, 'Phan Đức Long',   '0934567890', '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh'),
(13, 'Khách vãng lai',  '',           'Mua tại quầy - Organic Quận 1'),
(14, 'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng'),
(15, 'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng');

-- ---------------------------------------------------------------------
-- THANH TOÁN (trang_thai: cho_xac_nhan | thanh_cong | that_bai | da_hoan_tien)
--   ma_nguoi_xac_nhan = nhân viên đã xác nhận nhận tiền (COD), NULL với thanh toán online
-- ---------------------------------------------------------------------
INSERT IGNORE INTO thanh_toan
  (ma_don_hang, ma_nguoi_xac_nhan, phuong_thuc, ma_giao_dich, trang_thai, ngay_thanh_toan, ngay_xac_nhan, ghi_chu) VALUES
(1,  3,   'COD',           'TT20261120091500001', 'thanh_cong',  '2026-11-20 15:40:00', '2026-11-20 15:40:00', 'Đã thu tiền mặt khi giao'),
(2,  NULL, 'vi_dien_tu',    'VTP20261124162200988', 'thanh_cong', '2026-11-24 16:22:00', NULL, 'Thanh toán qua ví điện tử'),
(3,  3,   'chuyen_khoan',   'CK20261128101000123', 'thanh_cong',  '2026-11-28 10:05:00', '2026-11-28 11:30:00', 'Đã nhận chuyển khoản'),
(4,  NULL, 'COD',           'TT20261201203000004', 'cho_xac_nhan','2026-12-01 20:30:00', NULL, 'Thu tiền khi giao hàng'),
(5,  NULL, 'vi_dien_tu',    'VTP20261203084500111', 'that_bai',   '2026-12-03 08:45:00', NULL, 'Giao dịch ví điện tử thất bại'),
(6,  NULL, 'chuyen_khoan',  'CK20261203191000056', 'cho_xac_nhan','2026-12-03 19:10:00', NULL, 'Chờ khách chuyển khoản'),
(7,  6,   'COD',           'TT20261118110000007', 'thanh_cong',  '2026-11-18 15:05:00', '2026-11-18 15:05:00', 'Đã thu tiền mặt khi giao'),
(8,  NULL, 'vi_dien_tu',    'VTP20261127143600442', 'thanh_cong', '2026-11-27 14:36:00', NULL, 'Thanh toán qua ví điện tử'),
(9,  NULL, 'chuyen_khoan',  'CK20261202090100901', 'thanh_cong', '2026-12-02 09:01:00', NULL, 'Đã nhận chuyển khoản'),
(10, NULL, 'COD',           'TT20261125132000010', 'that_bai',   '2026-11-25 13:20:00', NULL, 'Hủy đơn, không thu tiền'),
(11, NULL, 'vi_dien_tu',    'VTP20261122101100773', 'thanh_cong', '2026-11-22 10:11:00', NULL, 'Thanh toán qua ví điện tử'),
(12, NULL, 'COD',           'TT20261203174500012', 'cho_xac_nhan','2026-12-03 17:45:00', NULL, 'Thu tiền khi giao hàng'),
(13, 9,    'COD',           'TT20261203123000013', 'thanh_cong',  '2026-12-03 12:30:00', '2026-12-03 12:30:00', 'Thu tiền tại quầy'),
(14, 20,   'COD',           'TT20261202160000014', 'thanh_cong',  '2026-12-02 17:20:00', '2026-12-02 17:20:00', 'Đã thu tiền mặt khi giao'),
(15, NULL, 'COD',           'TT20261204075000015', 'cho_xac_nhan','2026-12-04 07:50:00', NULL, 'Thu tiền khi giao hàng');

-- ---------------------------------------------------------------------
-- ĐÁNH GIÁ SẢN PHẨM
-- ---------------------------------------------------------------------
INSERT IGNORE INTO danh_gia_san_pham
  (ma_danh_gia, ma_nguoi_dung, ma_san_pham, so_sao, noi_dung, ngay_danh_gia, phan_hoi, ma_nguoi_phan_hoi, ngay_phan_hoi, trang_thai) VALUES
(1, 15,  4, 5, 'Rau tươi, xanh, đóng gói sạch sẽ. Giao hàng nhanh.',                 '2026-11-21 09:00:00', 'Cảm ơn chị Hằng đã tin tưởng Organic!',                 2,    '2026-11-21 14:00:00', 'hien_thi'),
(2, 17, 16, 4, 'Táo giòn ngọt, thơm, chỉ hơi nhỏ trái một chút.',                     '2026-11-25 20:00:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(3, 17, 11, 5, 'Nước cam nguyên chất, không đường, các con nhà mình rất thích.',     '2026-11-25 20:05:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(4, 15,  2, 5, 'Yến mạch nguyên hạt, đóng gói kín, hẹn ngày sử dụng rõ ràng.',        '2026-11-29 08:30:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(5, 15, 10, 4, 'Sữa chua đặc mịn, hợp làm bữa sáng nhẹ.',                            '2026-11-29 08:35:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(6, 18, 29, 5, 'Cà chua bi hồng ngọt, chắc quả, đóng khay giữ mát rất kỹ.',             '2026-12-02 21:00:00', 'Cảm ơn anh Nam. Rau củ luôn được giữ mát 0-2°C.',               4, '2026-12-03 08:00:00', 'hien_thi'),
(7, 17,  9, 3, 'Sữa tươi ổn nhưng lần này giao trễ hơn giờ hẹn gần 1 tiếng.',         '2026-11-19 13:00:00', 'Chúng tôi xin lỗi vì sự chậm trễ, đã nhắc nhở đội giao hàng.', 5, '2026-11-19 16:00:00', 'hien_thi'),
(8, 16, 12, 4, 'Cam mọng nước, ngọt, chỉ bị dập 1 trái.',                            '2026-11-24 09:15:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(9, 16,  1,  1, 'Giao hàng muộn, nhân viên trả lời thiếu lịch sự.',                  '2026-11-28 10:00:00', NULL,                                                   NULL, NULL,                 'an'),
(10, 16,  6, 5, 'Mua nhiều lần, chất lượng cá hồi luôn ổn định.',                    '2026-11-23 09:00:00', NULL,                                                   NULL, NULL,                 'hien_thi');

-- Phản hồi lại của khách sau khi cửa hàng trả lời (chạy lại nhiều lần vẫn an toàn)
UPDATE danh_gia_san_pham
   SET phan_hoi_khach = 'Cảm ơn cửa hàng đã phản hồi, mong lần sau giao đúng giờ hơn.',
       ngay_phan_hoi_khach = '2026-11-19 17:30:00'
 WHERE ma_danh_gia = 7 AND phan_hoi_khach IS NULL;

-- ---------------------------------------------------------------------
-- PHIẾU NHẬP KHO
-- ---------------------------------------------------------------------
INSERT IGNORE INTO phieu_nhap_kho
  (ma_phieu_nhap, ma_cua_hang, ma_nha_cung_cap, ma_nhan_vien_tao, ma_nhan_vien_kho,
   ngay_tao, ngay_nhan_du_kien, ngay_xac_nhan_xuat, ngay_xac_nhan_nhap, tong_tien, trang_thai, ghi_chu) VALUES
(1, 1, 11, 2,  4,  '2026-11-20 08:30:00', '2026-11-22', '2026-11-20 16:00:00', '2026-11-22 09:30:00', 2356000,  'hoan_thanh', NULL),
(2, 1, 13, 2,  NULL,'2026-12-01 09:00:00', '2026-12-03', '2026-12-01 14:00:00', NULL,                  4120000,  'da_xac_nhan','Nhận hàng buổi sáng'),
(3, 2, 12, 5,  NULL,'2026-12-03 10:15:00', '2026-12-05', NULL,                  NULL,                  3150000,  'cho_duyet',  'Cần gấp cho cuối tuần'),
(4, 2, 14, 7,  NULL,'2026-12-03 15:40:00', '2026-12-08', NULL,                  NULL,                  4920000,  'cho_duyet',  NULL),
(5, 3, 12, 10, 10, '2026-11-25 09:10:00', '2026-11-27', '2026-11-26 08:00:00', '2026-11-28 10:00:00', 3780000,  'hoan_thanh', 'NCC xuất thiếu 2 khay'),
(6, 3, 13, 8,  10, '2026-11-28 14:00:00', '2026-12-01', '2026-11-28 16:30:00', '2026-12-02 09:00:00', 5076000,  'hoan_thanh', NULL),
(7, 1, 14, 4,  NULL,'2026-11-15 11:20:00', '2026-11-20', NULL,                  NULL,                  NULL,     'bi_tu_choi', 'Nhà cung cấp tạm ngừng cung cấp'),
(8, 4, 11, 19, 21, '2026-11-30 10:00:00', '2026-12-02', '2026-11-30 15:00:00', '2026-12-02 14:30:00', 2608000,  'hoan_thanh', NULL);

INSERT IGNORE INTO chi_tiet_phieu_nhap
  (ma_phieu_nhap, ma_san_pham, so_luong_yeu_cau, so_luong_xuat, so_luong_thuc_nhan, don_gia_nhap) VALUES
(1, 4,  40, 40, 40, 25000), (1, 5,  40, 40, 40, 22000), (1, 29, 30, 30, 28, 17000),
(2, 9,  60, 60, NULL, 36000), (2, 10, 40, 40, NULL, 44000),
(3, 6,  15, NULL, NULL, 210000),
(4, 2,  30, NULL, NULL, 62000), (4, 7, 40, NULL, NULL, 44000), (4, 27, 20, NULL, NULL, 52000),
(5, 6,  20, 18, 18, 210000),
(6, 9,  50, 50, 50, 36000), (6, 3, 20, 20, 20, 100000), (6, 10, 30, 30, 29, 44000),
(7, 1,  30, NULL, NULL, 30000),
(8, 5,  30, 30, 30, 22000), (8, 8, 20, 20, 20, 68000), (8, 23, 15, 15, 14, 42000);

-- ---------------------------------------------------------------------
-- BÀI VIẾT (blog) — do nhân viên bán hàng đăng
-- ---------------------------------------------------------------------
INSERT IGNORE INTO bai_viet (ma_bai_viet, ma_nguoi_dung, tieu_de, chuyen_muc, hinh_anh, mo_ta, noi_dung, trang_thai, ngay_tao) VALUES
(1, 1, '5 mẹo chọn rau củ sạch tươi ngon cho gia đình', 'Mẹo hay', '/images/post-thumbnail-1.jpg',
 'Làm sao để phân biệt rau củ sạch và rau củ phun thuốc? Cùng tìm hiểu những mẹo đơn giản khi đi chợ.',
 'Rau củ sạch thường có màu sắc tự nhiên, không quá bóng bẩy hay xanh đậm bất thường. Khi cầm lên, rau có độ tươi giòn và mùi thơm đặc trưng.\nNên ưu tiên chọn rau theo mùa, có nguồn gốc rõ ràng, tem truy xuất và chứng nhận VietGAP hoặc hữu cơ.\nSau khi mua về, hãy ngâm rau với nước muối loãng 10 phút, rửa lại dưới vòi nước chảy rồi bảo quản ngăn mát tủ lạnh.\nTại Organic, mọi sản phẩm đều được kiểm định chất lượng và có thông tin nguồn gốc nông trại để bạn hoàn toàn yên tâm.',
 'hien_thi', '2026-08-22 08:00:00'),
(2, 1, 'Thực đơn eat clean một tuần cho người bận rộn', 'Thực đơn', '/images/post-thumbnail-2.jpg',
 'Gợi ý thực đơn eat clean đơn giản, dễ nấu với nguyên liệu sạch dành cho dân văn phòng.',
 'Eat clean không có nghĩa là kiêng khem quá mức. Điều quan trọng là chọn thực phẩm nguyên bản, ít chế biến.\nBữa sáng: yến mạch với sữa chua Hy Lạp và trái cây. Bữa trưa: cá hồi áp chảo, salad rau bina. Bữa tối: ức gà luộc và rau củ hấp.\nChuẩn bị nguyên liệu vào cuối tuần giúp bạn tiết kiệm thời gian nấu nướng trong những ngày bận rộn.',
 'hien_thi', '2026-08-25 08:00:00'),
(3, 1, 'Vì sao nên chọn thực phẩm hữu cơ?', 'Kiến thức', '/images/post-thumbnail-3.jpg',
 'Thực phẩm hữu cơ khác gì so với thực phẩm thông thường? Lợi ích với sức khỏe và môi trường.',
 'Thực phẩm hữu cơ được sản xuất không sử dụng thuốc trừ sâu hóa học, phân bón tổng hợp hay chất kích thích tăng trưởng.\nViệc tiêu thụ thực phẩm hữu cơ giúp giảm lượng tồn dư hóa chất trong cơ thể và góp phần bảo vệ đất, nguồn nước.\nDù giá thành cao hơn một chút, đây là khoản đầu tư xứng đáng cho sức khỏe lâu dài của cả gia đình.',
 'hien_thi', '2026-08-28 08:00:00');

-- ---------------------------------------------------------------------
-- KIỂM TRA KẾT QUẢ
-- ---------------------------------------------------------------------
SELECT 'cua_hang' AS `Bảng`, COUNT(*) AS `Số dòng` FROM cua_hang
UNION ALL SELECT 'nguoi_dung',   COUNT(*) FROM nguoi_dung
UNION ALL SELECT 'nhan_vien',    COUNT(*) FROM nhan_vien
UNION ALL SELECT 'nha_cung_cap', COUNT(*) FROM nha_cung_cap
UNION ALL SELECT 'danh_muc_san_pham', COUNT(*) FROM danh_muc_san_pham
UNION ALL SELECT 'san_pham',     COUNT(*) FROM san_pham
UNION ALL SELECT 'hinh_anh_san_pham', COUNT(*) FROM hinh_anh_san_pham
UNION ALL SELECT 'ton_kho',      COUNT(*) FROM ton_kho
UNION ALL SELECT 'don_hang',     COUNT(*) FROM don_hang
UNION ALL SELECT 'chi_tiet_don_hang', COUNT(*) FROM chi_tiet_don_hang
UNION ALL SELECT 'dia_chi_nguoi_nhan', COUNT(*) FROM dia_chi_nguoi_nhan
UNION ALL SELECT 'thanh_toan',   COUNT(*) FROM thanh_toan
UNION ALL SELECT 'danh_gia_san_pham', COUNT(*) FROM danh_gia_san_pham
UNION ALL SELECT 'phieu_nhap_kho', COUNT(*) FROM phieu_nhap_kho
UNION ALL SELECT 'chi_tiet_phieu_nhap', COUNT(*) FROM chi_tiet_phieu_nhap
UNION ALL SELECT 'san_pham_nguoi_dung', COUNT(*) FROM san_pham_nguoi_dung
UNION ALL SELECT 'ton_kho_nha_cung_cap', COUNT(*) FROM ton_kho_nha_cung_cap
UNION ALL SELECT 'bai_viet',      COUNT(*) FROM bai_viet;
