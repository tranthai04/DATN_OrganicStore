-- =====================================================================
--  02_seed.sql : DỮ LIỆU MẪU (chạy sau 01_schema.sql)
--  Gồm: 4 cửa hàng, 7 danh mục, 20 sản phẩm, tài khoản cho từng vai trò,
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
(15, 'Nguyễn Thu Hằng',         'hang.nguyen@gmail.com',     @mk, '0912345678',  '12 Xuân Thủy, Cầu Giấy, Hà Nội',            '1996-04-21', NULL, 'khach_hang',        'hoat_dong', '2026-06-01 09:00:00', NULL),
(16, 'Phan Đức Long',           'long.phan@gmail.com',       @mk, '0934567890',  '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh','1990-09-15',NULL, 'khach_hang',        'hoat_dong', '2026-06-03 10:00:00', NULL),
(17, 'Đỗ Mỹ Linh',              'linh.do@gmail.com',         @mk, '0967890123',  '45 Tô Ngọc Vân, Tây Hồ, Hà Nội',             '1999-01-30', NULL, 'khach_hang',        'hoat_dong', '2026-06-05 14:00:00', NULL),
(18, 'Vũ Hoàng Nam',            'nam.vu@gmail.com',          @mk, '0901234567',  '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng',     '1985-07-08', NULL, 'khach_hang',        'hoat_dong', '2026-06-07 16:30:00', NULL),
(19, 'Mai Chí Cường',           'truong.danang@organic.vn',  @mk, '0902000019',  '20 Ông Ích Khiêm, Hải Châu, Đà Nẵng',        '1986-10-11', NULL, 'cua_hang_truong',   'hoat_dong', '2026-01-18 08:00:00', NULL),
(20, 'Hà Bích Ngọc',            'banhang.danang@organic.vn', @mk, '0902000020',  '156 Nguyễn Thị Minh Khai, Đà Nẵng',         '1997-03-25', NULL, 'nhan_vien_ban_hang','hoat_dong', '2026-02-12 08:00:00', NULL),
(21, 'Tô Văn Kiệt',             'kho.danang@organic.vn',     @mk, '0902000021',  '723 Ngũ Hành Sơn, Ngũ Hành Sơn, Đà Nẵng',    '1991-08-17', NULL, 'nhan_vien_kho',     'hoat_dong', '2026-02-12 08:00:00', NULL),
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
(23, 'Cơ sở thủy sản Phú Quốc','Phú Quốc, Kiên Giang','co_so_thuy_san',  'dang_hop_tac');

-- ---------------------------------------------------------------------
-- DANH MỤC SẢN PHẨM
-- ---------------------------------------------------------------------
INSERT IGNORE INTO danh_muc_san_pham (ma_danh_muc, ten_danh_muc, mo_ta) VALUES
(1, 'Rau',     'Rau tươi, rau ăn lá và rau gia vị trồng theo tiêu chuẩn VietGAP và hữu cơ.'),
(2, 'Củ',      'Các loại củ tươi như cà rốt, khoai tây, củ cải, hành, tỏi.'),
(3, 'Quả',     'Trái cây và quả tươi giàu vitamin, thu hoạch tự nhiên.'),
(4, 'Sữa',     'Sữa tươi, sữa chua, phô mai và các sản phẩm từ sữa sạch, tươi mỗi ngày.'),
(5, 'Trứng',   'Trứng gà, trứng vịt và trứng gia cầm sạch, có nguồn gốc rõ ràng.'),
(6, 'Thịt',    'Thịt heo, gà, bò có nguồn gốc rõ ràng, kiểm định thú y.'),
(7, 'Hải sản', 'Cá, tôm, cua, mực và hải sản tươi sống, đánh bắt và nuôi trồng bền vững.');

-- ---------------------------------------------------------------------
-- SẢN PHẨM (ma_san_pham trùng với số thứ tự ảnh images/product-thumb-N.png)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO san_pham
  (ma_san_pham, ma_danh_muc, ten_san_pham, mo_ta, cach_bao_quan, don_vi_tinh, gia_ban, so_luong,
   ngay_nhap, han_su_dung, nang_luong_kcal, protein_g, chat_beo_g, carbohydrate_g, chat_xo_g, la_huu_co, trang_thai, ngay_tao) VALUES
(3,  4, 'Phô mai Cheddar nguyên khối',   'Phô mai Cheddar vị đậm, làm từ sữa tươi nguyên chất.',                             'Bảo quản lạnh 2-4°C, dùng trong 10 ngày sau khi mở.',   'khối 250g',   135000, 0, '2026-11-28', '2027-02-28', 403.00, 25.00, 33.00,  1.30,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(4,  1, 'Rau bina baby hữu cơ',          'Rau bina baby trồng hữu cơ, thu hoạch trong ngày.',                                'Trữ lạnh 2-4°C, dùng tốt nhất trong 2 ngày.',            'gói 200g',    39000, 0, '2026-12-02', '2026-12-06',  23.00,  2.90,  0.40,  3.60,  2.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(5,  1, 'Rau chân vịt tươi',             'Rau chân vịt tươi xanh từ nông trại Đà Lạt, không thuốc trừ sâu.',                  'Trữ lạnh 2-4°C, dùng tốt nhất trong 2 ngày.',            'bó 300g',     35000, 0, '2026-12-02', '2026-12-06',  23.00,  2.90,  0.40,  3.60,  2.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(6,  7, 'Cá hồi tươi',                   'Cá hồi phi lê tươi, giàu Omega-3, bảo quản lạnh nghiêm ngặt.',                       'Bảo quản lạnh 0-2°C, dùng trong 24 giờ hoặc trữ đông.', 'khay 300g',   289000, 0, '2026-12-03', '2026-12-05', 208.00, 20.00, 13.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(8,  3, 'Táo xanh Granny Smith',         'Táo xanh giòn, vị chua nhẹ, nhập khẩu tươi mỗi tuần.',                             'Trữ lạnh 0-4°C.',                                       'kg',          95000, 0, '2026-11-30', '2026-12-20',  52.00,  0.30,  0.20, 13.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(9,  4, 'Sữa tươi hữu cơ ít béo 2%',     'Sữa tươi hữu cơ thanh trùng, không đường, không chất bảo quản.',                    'Bảo quản lạnh 2-6°C, lắc đều trước khi dùng.',           'hộp 1 lít',   48000, 0, '2026-12-01', '2026-12-10',  50.00,  3.40,  2.00,  4.80,  0.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(10, 4, 'Sữa chua Hy Lạp không đường',   'Sữa chua Hy Lạp đặc mịn, nhiều protein, tốt cho tiêu hóa.',                         'Bảo quản lạnh 2-6°C.',                                  'hũ 500g',     59000, 0, '2026-11-30', '2026-12-14',  59.00, 10.00,  0.40,  3.60,  0.00, 1, 'dang_ban', '2026-06-01 08:00:00'),
(12, 3, 'Cam tươi',                      'Cam sành mọng nước, giàu vitamin C, trồng theo tiêu chuẩn VietGAP.',                'Nơi thoáng mát, dùng trong 7 ngày.',                     'kg',          55000, 0, '2026-12-01', '2026-12-15',  47.00,  0.90,  0.10, 11.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(14, 1, 'Cần tây xanh',                  'Cần tây giòn ngọt, thích hợp làm salad, nước ép detox.',                            'Bọc kín, trữ lạnh 2-4°C trong 5 ngày.',                  'bó 500g',     32000, 0, '2026-12-03', '2026-12-08',  16.00,  0.70,  0.20,  3.00,  1.60, 1, 'dang_ban', '2026-06-01 08:00:00'),
(16, 3, 'Táo Honeycrisp',                'Táo Honeycrisp giòn ngọt, nhập khẩu từ Mỹ.',                                        'Trữ lạnh 0-4°C.',                                       'kg',         129000, 0, '2026-11-28', '2026-12-25',  52.00,  0.30,  0.20, 13.80,  2.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(18, 3, 'Túi trái cây tươi trộn',        'Táo, đào và nho tươi trộn sẵn, tiện mang theo và dùng ngay.',                       'Trữ lạnh, dùng trong 2 ngày.',                           'gói 500g',   119000, 0, '2026-12-03', '2026-12-07',  50.00,  0.60,  0.30, 12.50,  1.80, 1, 'dang_ban', '2026-06-01 08:00:00'),
(23, 3, 'Dưa hấu ruột đỏ',               'Dưa hấu ruột đỏ giòn ngọt, thu hoạch chín tự nhiên.',                               'Nơi thoáng mát, bọc kín khi đã cắt.',                    'quả 1,5kg',   65000, 0, '2026-12-01', '2026-12-10',  30.00,  0.60,  0.20,  7.60,  0.40, 1, 'dang_ban', '2026-06-01 08:00:00'),
(29, 3, 'Cà chua bi hữu cơ',             'Cà chua bi hữu cơ ngọt tự nhiên, phù hợp cho salad và món ăn cho trẻ.',              'Nơi thoáng mát, không trữ lạnh quá lâu.',                'hộp 250g',    28000, 0, '2026-12-03', '2026-12-09',  18.00,  0.90,  0.20,  3.90,  1.20, 1, 'dang_ban', '2026-06-01 08:00:00'),
(31, 7, 'Tôm sú tươi',                   'Tôm sú tươi sống, chắc thịt, đánh bắt trong ngày.',                                  'Bảo quản lạnh 0-2°C, dùng trong 24 giờ.',                'kg',         320000, 0, '2026-12-05', '2026-12-07',  99.00, 24.00,  0.30,  0.20,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(32, 7, 'Cua biển gạch',                 'Cua biển còn sống, nhiều gạch, thịt chắc ngọt.',                                    'Giữ nơi thoáng mát, chế biến trong ngày.',               'kg',         450000, 0, '2026-12-05', '2026-12-06',  97.00, 19.00,  1.50,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(33, 7, 'Mực ống tươi',                  'Mực ống tươi làm sạch sơ, thích hợp nướng và xào.',                                  'Bảo quản lạnh 0-2°C, dùng trong 24 giờ.',                'kg',         260000, 0, '2026-12-05', '2026-12-07',  92.00, 16.00,  1.40,  3.10,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(34, 7, 'Nghêu trắng',                   'Nghêu trắng ngâm cát sạch, tươi sống.',                                             'Giữ trong nước lạnh có muối nhẹ, dùng trong ngày.',      'kg',         120000, 0, '2026-12-05', '2026-12-06',  86.00, 14.70,  1.00,  3.60,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(35, 7, 'Cá chẽm phi lê',                'Cá chẽm phi lê tươi, ít xương, giàu đạm.',                                          'Bảo quản lạnh 0-2°C hoặc trữ đông.',                     'khay 500g',  210000, 0, '2026-12-05', '2026-12-07',  96.00, 20.00,  1.70,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(36, 7, 'Cá thu Na Uy',                  'Cá thu Na Uy nhập khẩu, thịt chắc, giàu Omega-3.',                                  'Bảo quản lạnh 0-2°C, dùng trong 2 ngày.',                'khay 400g',  185000, 0, '2026-12-05', '2026-12-07', 205.00, 19.00, 13.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00'),
(37, 7, 'Tôm hùm sống',                  'Tôm hùm sống loại 1, thịt ngọt chắc.',                                              'Giữ trong bể nước biển, chế biến trong ngày.',           'con 500g',   620000, 0, '2026-12-05', '2026-12-06',  90.00, 19.00,  1.00,  0.00,  0.00, 0, 'dang_ban', '2026-06-01 08:00:00');

-- ---------------------------------------------------------------------
-- TỒN KHO NHÀ CUNG CẤP (số lượng mặt hàng hiện có, NCC tự cập nhật)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho_nha_cung_cap (ma_nha_cung_cap, ma_san_pham, so_luong, ngay_cap_nhat) VALUES
(11,  4, 180, NOW()), (11,  5, 150, NOW()), (11,  3,  80, NOW()), (11,  9, 120, NOW()),
(12,  6, 100, NOW()), (12, 31,  60, NOW()), (12, 33,  55, NOW()), (12, 35,  40, NOW()), (12, 37,  15, NOW()),
(13,  9, 160, NOW()), (13, 10,  90, NOW()), (13,  3,  60, NOW()),
(23, 31,  90, NOW()), (23, 32,  45, NOW()), (23, 33,  60, NOW()), (23, 34, 100, NOW()), (23, 35,  55, NOW()), (23, 36,  75, NOW()), (23, 37,  20, NOW());

-- ---------------------------------------------------------------------
-- HÌNH ẢNH SẢN PHẨM (1 hình chính + hình phụ cho 5 sản phẩm đầu)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO hinh_anh_san_pham (ma_hinh_anh, ma_san_pham, duong_dan_hinh_anh) VALUES
(3,  3,  '/images/product-thumb-3.png'),   (4,  4,  '/images/product-thumb-4.png'),
(5,  5,  '/images/product-thumb-5.png'),   (6,  6,  '/images/product-thumb-6.png'),
(8,  8,  '/images/product-thumb-8.png'),   (9,  9,  '/images/product-thumb-9.png'),
(10, 10, '/images/product-thumb-10.png'),  (12, 12, '/images/product-thumb-12.png'),
(14, 14, '/images/product-thumb-14.png'),  (16, 16, '/images/product-thumb-16.png'),
(18, 18, '/images/product-thumb-18.png'),  (23, 23, '/images/product-thumb-23.png'),
(29, 29, '/images/product-thumb-29.png'),
(106, 31, '/images/product-thumb-6.png'),  (107, 32, '/images/product-thumb-8.png'),
(108, 33, '/images/product-thumb-10.png'), (109, 34, '/images/product-thumb-12.png'),
(110, 35, '/images/product-thumb-14.png'), (111, 36, '/images/product-thumb-16.png'),
(112, 37, '/images/product-thumb-18.png'),
(103, 3, '/images/product-large-3.jpg'),   (104, 4, '/images/product-large-4.jpg'),
(105, 5, '/images/product-large-5.jpg');

-- ---------------------------------------------------------------------
-- TỒN KHO theo từng cửa hàng (công thức chỉ để tạo số liệu mẫu đa dạng:
-- có cửa hàng hết hàng, có cửa hàng sắp hết hàng)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho (ma_cua_hang, ma_san_pham, so_luong_ton, ngay_cap_nhat)
SELECT c.ma_cua_hang, p.ma_san_pham,
       GREATEST(0, (p.ma_san_pham * 7 + c.ma_cua_hang * 11) MOD 90
                  - CASE WHEN p.ma_san_pham = 6 THEN 20 ELSE 0 END),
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
(2,  17,   1, '2026-11-24 16:20:00',  154000, 'da_giao',    'Gọi trước khi giao'),
(3,  15,   1, '2026-11-28 10:05:00',  367000, 'da_giao',    NULL),
(4,  18,   1, '2026-12-01 20:30:00',  345000, 'dang_giao',  'Giao giờ hành chính'),
(5,  17,   1, '2026-12-03 08:45:00',  131000, 'cho_xu_ly',  'Thanh toán ví điện tử thất bại'),
(7,  17,   2, '2026-11-18 11:00:00',  326000, 'da_giao',    NULL),
(11, 16,   3, '2026-11-22 10:10:00',  805000, 'da_giao',    NULL),
(12, 16,   3, '2026-12-03 17:45:00',  371000, 'cho_xu_ly',  NULL),
(14, 18,   4, '2026-12-02 16:00:00',  218000, 'da_giao',    NULL);

INSERT IGNORE INTO chi_tiet_don_hang (ma_don_hang, ma_san_pham, so_luong, don_gia) VALUES
(1,  4, 2,  39000), (1,  9, 1,  48000),
(2, 16, 1, 129000),
(3, 10, 3,  59000), (3,  8, 2,  95000),
(4,  6, 1, 289000), (4, 29, 2,  28000),
(5,  4, 1,  39000), (5,  5, 1,  35000), (5, 14, 1,  32000),
(7,  9, 2,  48000), (7, 12, 3,  55000), (7, 23, 1,  65000),
(11, 6, 2, 289000), (11, 4, 3,  39000), (11, 12, 2, 55000),
(12, 10, 4, 59000), (12, 3, 1, 135000),
(14, 5, 2,  35000), (14, 29, 1, 28000), (14, 8, 1,  95000);

INSERT IGNORE INTO dia_chi_nguoi_nhan (ma_don_hang, ten_nguoi_nhan, so_dien_thoai, dia_chi) VALUES
(1,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(2,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(3,  'Nguyễn Thu Hằng', '0912345678', '12 Xuân Thủy, Cầu Giấy, Hà Nội'),
(4,  'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng'),
(5,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(7,  'Đỗ Mỹ Linh',      '0967890123', '45 Tô Ngọc Vân, Tây Hồ, Hà Nội'),
(11, 'Phan Đức Long',   '0934567890', '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh'),
(12, 'Phan Đức Long',   '0934567890', '8/10 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh'),
(14, 'Vũ Hoàng Nam',    '0901234567', '101 Nguyễn Văn Trỗi, Hải Châu, Đà Nẵng');

-- ---------------------------------------------------------------------
-- THANH TOÁN (trang_thai: cho_xac_nhan | thanh_cong | that_bai | da_hoan_tien)
--   ma_nguoi_xac_nhan = nhân viên đã xác nhận nhận tiền (COD), NULL với thanh toán online
-- ---------------------------------------------------------------------
INSERT IGNORE INTO thanh_toan
  (ma_don_hang, ma_nguoi_xac_nhan, phuong_thuc, ma_giao_dich, trang_thai, ngay_thanh_toan, ngay_xac_nhan, ghi_chu) VALUES
(1,  3,   'COD',           'TT20261120091500001', 'thanh_cong',  '2026-11-20 15:40:00', '2026-11-20 15:40:00', 'Đã thu tiền mặt khi giao'),
(2,  NULL, 'chuyen_khoan',  'CK20261124162200988', 'thanh_cong', '2026-11-24 16:22:00', NULL, 'Đã nhận chuyển khoản'),
(3,  3,   'chuyen_khoan',   'CK20261128101000123', 'thanh_cong',  '2026-11-28 10:05:00', '2026-11-28 11:30:00', 'Đã nhận chuyển khoản'),
(4,  NULL, 'COD',           'TT20261201203000004', 'cho_xac_nhan','2026-12-01 20:30:00', NULL, 'Thu tiền khi giao hàng'),
(5,  NULL, 'chuyen_khoan',  'CK20261203084500111', 'that_bai',   '2026-12-03 08:45:00', NULL, 'Chuyển khoản thất bại'),
(7,  6,   'COD',           'TT20261118110000007', 'thanh_cong',  '2026-11-18 15:05:00', '2026-11-18 15:05:00', 'Đã thu tiền mặt khi giao'),
(11, NULL, 'chuyen_khoan',  'CK20261122101100773', 'thanh_cong', '2026-11-22 10:11:00', NULL, 'Đã nhận chuyển khoản'),
(12, NULL, 'COD',           'TT20261203174500012', 'cho_xac_nhan','2026-12-03 17:45:00', NULL, 'Thu tiền khi giao hàng'),
(14, 20,   'COD',           'TT20261202160000014', 'thanh_cong',  '2026-12-02 17:20:00', '2026-12-02 17:20:00', 'Đã thu tiền mặt khi giao');

-- ---------------------------------------------------------------------
-- ĐÁNH GIÁ SẢN PHẨM
-- ---------------------------------------------------------------------
INSERT IGNORE INTO danh_gia_san_pham
  (ma_danh_gia, ma_nguoi_dung, ma_san_pham, so_sao, noi_dung, ngay_danh_gia, phan_hoi, ma_nguoi_phan_hoi, ngay_phan_hoi, trang_thai) VALUES
(1, 15,  4, 5, 'Rau tươi, xanh, đóng gói sạch sẽ. Giao hàng nhanh.',                 '2026-11-21 09:00:00', 'Cảm ơn chị Hằng đã tin tưởng Organic!',                 2,    '2026-11-21 14:00:00', 'hien_thi'),
(2, 17, 16, 4, 'Táo giòn ngọt, thơm, chỉ hơi nhỏ trái một chút.',                     '2026-11-25 20:00:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(5, 15, 10, 4, 'Sữa chua đặc mịn, hợp làm bữa sáng nhẹ.',                            '2026-11-29 08:35:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
(6, 18, 29, 5, 'Cà chua bi hồng ngọt, chắc quả, đóng khay giữ mát rất kỹ.',             '2026-12-02 21:00:00', 'Cảm ơn anh Nam. Rau củ luôn được giữ mát 0-2°C.',               4, '2026-12-03 08:00:00', 'hien_thi'),
(7, 17,  9, 3, 'Sữa tươi ổn nhưng lần này giao trễ hơn giờ hẹn gần 1 tiếng.',         '2026-11-19 13:00:00', 'Chúng tôi xin lỗi vì sự chậm trễ, đã nhắc nhở đội giao hàng.', 5, '2026-11-19 16:00:00', 'hien_thi'),
(8, 16, 12, 4, 'Cam mọng nước, ngọt, chỉ bị dập 1 trái.',                            '2026-11-24 09:15:00', NULL,                                                   NULL, NULL,                 'hien_thi'),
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
(5, 3, 12, 10, 10, '2026-11-25 09:10:00', '2026-11-27', '2026-11-26 08:00:00', '2026-11-28 10:00:00', 3780000,  'hoan_thanh', 'NCC xuất thiếu 2 khay'),
(6, 3, 13, 8,  10, '2026-11-28 14:00:00', '2026-12-01', '2026-11-28 16:30:00', '2026-12-02 09:00:00', 5076000,  'hoan_thanh', NULL),
(8, 4, 11, 19, 21, '2026-11-30 10:00:00', '2026-12-02', '2026-11-30 15:00:00', '2026-12-02 14:30:00', 2608000,  'hoan_thanh', NULL);

INSERT IGNORE INTO chi_tiet_phieu_nhap
  (ma_phieu_nhap, ma_san_pham, so_luong_yeu_cau, so_luong_xuat, so_luong_thuc_nhan, don_gia_nhap) VALUES
(1, 4,  40, 40, 40, 25000), (1, 5,  40, 40, 40, 22000), (1, 29, 30, 30, 28, 17000),
(2, 9,  60, 60, NULL, 36000), (2, 10, 40, 40, NULL, 44000),
(3, 6,  15, NULL, NULL, 210000),
(5, 6,  20, 18, 18, 210000),
(6, 9,  50, 50, 50, 36000), (6, 3, 20, 20, 20, 100000), (6, 10, 30, 30, 29, 44000),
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
 'Eat clean không có nghĩa là kiêng khem quá mức. Điều quan trọng là chọn thực phẩm nguyên bản, ít chế biến.\nBữa sáng: sữa chua Hy Lạp với trái cây tươi. Bữa trưa: cá hồi áp chảo, salad rau bina. Bữa tối: ức gà luộc và rau củ hấp.\nChuẩn bị nguyên liệu vào cuối tuần giúp bạn tiết kiệm thời gian nấu nướng trong những ngày bận rộn.',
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
