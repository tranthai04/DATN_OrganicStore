-- =====================================================================
--  05_bo_sung_san_pham.sql
--  Bổ sung sản phẩm cho đủ 7 danh mục, mỗi danh mục từ 8 sản phẩm trở lên.
--  Trước khi chạy: Rau 3, Củ 0, Quả 6, Sữa 3, Trứng 0, Thịt 0, Hải sản 8.
--  Sau khi chạy : mỗi danh mục đúng 8 sản phẩm (tổng 56 sản phẩm).
--  Chỉ cần chạy MỘT LẦN; dùng INSERT IGNORE nên chạy lại vẫn an toàn.
-- =====================================================================

USE organic_chain;

-- ---------------------------------------------------------------------
-- 1) 36 sản phẩm mới (mã 101-136, danh mục 1-6)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO san_pham
  (ma_san_pham, ma_danh_muc, ten_san_pham, mo_ta, cach_bao_quan, don_vi_tinh, gia_ban, so_luong,
   ngay_nhap, han_su_dung, nang_luong_kcal, protein_g, chat_beo_g, carbohydrate_g, chat_xo_g,
   la_huu_co, trang_thai, ngay_tao) VALUES
(101, 1, 'Xà lách Romaine hữu cơ', 'Xà lách Romaine giòn ngọt trồng hữu cơ, thu hoạch trong ngày.', 'Rửa sạch, bọc kín trữ lạnh 2-4°C dùng trong 3 ngày.', 'bó 300g', 32000, 0, '2026-12-25', '2027-01-02', 17.00, 1.20, 0.30, 3.30, 2.10, 1, 'dang_ban', '2026-12-25 08:00:00'),
(102, 1, 'Cải xoăn Kale hữu cơ', 'Cải xoăn kale hữu cơ giàu vitamin K, chất xơ, thích hợp salad và sinh tố.', 'Bọc kín trữ lạnh 2-4°C, dùng tốt nhất trong 4 ngày.', 'gói 200g', 45000, 0, '2026-12-25', '2027-01-05', 49.00, 4.30, 0.90, 8.80, 3.60, 1, 'dang_ban', '2026-12-25 08:00:00'),
(103, 1, 'Súp lơ xanh hữu cơ', 'Súp lơ xanh hữu cơ chắc bông, giàu vitamin C và chất xơ.', 'Trữ lạnh 2-4°C trong ngăn rau củ, dùng trong 5 ngày.', 'củ 400g', 38000, 0, '2026-12-25', '2027-01-06', 34.00, 2.80, 0.40, 6.60, 2.60, 1, 'dang_ban', '2026-12-25 08:00:00'),
(104, 1, 'Rau muống hữu cơ', 'Rau muống non trồng hữu cơ, thân giòn lá xanh mướt.', 'Bọc kín, trữ lạnh 2-4°C dùng trong 2 ngày.', 'bó 400g', 18000, 0, '2026-12-25', '2026-12-29', 19.00, 2.60, 0.20, 3.10, 2.10, 1, 'dang_ban', '2026-12-25 08:00:00'),
(105, 1, 'Rau mồng tơi tươi', 'Rau mồng tơi tươi non, nấu canh ngọt mát.', 'Trữ lạnh 2-4°C, dùng trong 2 ngày.', 'bó 400g', 16000, 0, '2026-12-25', '2026-12-29', 19.00, 1.80, 0.30, 3.40, 2.50, 1, 'dang_ban', '2026-12-25 08:00:00'),
(106, 2, 'Cà rốt hữu cơ', 'Cà rốt hữu cơ ngọt tự nhiên, giàu beta-carotene tốt cho mắt.', 'Bỏ túi kín, trữ lạnh 2-4°C dùng trong 2 tuần.', 'kg', 28000, 0, '2026-12-25', '2027-01-20', 41.00, 0.90, 0.20, 9.60, 2.80, 1, 'dang_ban', '2026-12-25 08:00:00'),
(107, 2, 'Khoai tây Đà Lạt', 'Khoai tây Đà Lạt vỏ mỏng, ruột vàng bùi, nấu canh hay chiên đều ngon.', 'Để nơi khô ráo, thoáng mát, tránh ánh nắng.', 'kg', 35000, 0, '2026-12-25', '2027-02-15', 77.00, 2.00, 0.10, 17.00, 2.20, 0, 'dang_ban', '2026-12-25 08:00:00'),
(108, 2, 'Khoai lang mật hữu cơ', 'Khoai lang mật ruột vàng, nướng dẻo ngọt, giàu chất xơ.', 'Nơi khô ráo, thoáng mát, tránh ánh nắng trực tiếp.', 'kg', 32000, 0, '2026-12-25', '2027-02-10', 86.00, 1.60, 0.10, 20.10, 3.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(109, 2, 'Củ cải trắng', 'Củ cải trắng giòn ngọt, thích hợp nấu canh hoặc muối chua.', 'Bọc kín trữ lạnh 2-4°C dùng trong 2 tuần.', 'kg', 24000, 0, '2026-12-25', '2027-01-25', 18.00, 0.60, 0.10, 4.10, 1.60, 0, 'dang_ban', '2026-12-25 08:00:00'),
(110, 2, 'Củ cải đỏ hữu cơ', 'Củ cải đỏ hữu cơ giòn, vị ngọt nhẹ, giàu chất chống oxy hóa.', 'Trữ lạnh 2-4°C, dùng trong 10 ngày.', 'kg', 30000, 0, '2026-12-25', '2027-01-20', 16.00, 0.70, 0.10, 3.40, 1.60, 1, 'dang_ban', '2026-12-25 08:00:00'),
(111, 2, 'Hành tây vàng', 'Hành tây vàng củ chắc, vị ngọt dịu, dùng cho nhiều món xào nấu.', 'Để nơi khô ráo, thoáng gió, dùng trong 3 tuần.', 'kg', 26000, 0, '2026-12-25', '2027-02-28', 40.00, 1.10, 0.10, 9.30, 1.70, 0, 'dang_ban', '2026-12-25 08:00:00'),
(112, 2, 'Tỏi Lý Sơn', 'Tỏi Lý Sơn củ chắc, thơm nồng đặc trưng, ít tép.', 'Treo nơi khô ráo, thoáng mát, tránh ẩm.', 'hộp 500g', 85000, 0, '2026-12-25', '2027-03-31', 149.00, 6.40, 0.50, 33.10, 2.10, 0, 'dang_ban', '2026-12-25 08:00:00'),
(113, 2, 'Gừng tươi', 'Gừng tươi củ già, vị cay ấm, thơm mạnh.', 'Bọc kín để ngăn mát hoặc nơi khô ráo, dùng trong 2 tuần.', 'kg', 48000, 0, '2026-12-25', '2027-02-15', 80.00, 1.80, 0.80, 17.80, 2.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(114, 3, 'Chuối sứ hữu cơ', 'Chuối sứ hữu cơ chín tự nhiên, dẻo ngọt, giàu kali.', 'Để nhiệt độ phòng, tránh để lạnh; dùng trong 3-4 ngày.', 'nải 1kg', 35000, 0, '2026-12-25', '2027-01-03', 89.00, 1.10, 0.30, 22.80, 2.60, 1, 'dang_ban', '2026-12-25 08:00:00'),
(115, 3, 'Xoài cát Hòa Lộc', 'Xoài cát Hòa Lộc chín vàng, thơm lừng, thịt dày ngọt.', 'Nơi thoáng mát, dùng trong 3-5 ngày; trữ lạnh khi đã cắt.', 'kg', 89000, 0, '2026-12-25', '2027-01-02', 60.00, 0.80, 0.40, 15.00, 1.60, 0, 'dang_ban', '2026-12-25 08:00:00'),
(116, 4, 'Sữa chua uống hữu cơ', 'Sữa chua uống hữu cơ lên men tự nhiên, bổ sung lợi khuẩn.', 'Bảo quản lạnh 2-6°C.', 'lốc 4 hộp 110ml', 42000, 0, '2026-12-25', '2027-01-08', 62.00, 3.20, 1.90, 7.80, 0.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(117, 4, 'Phô mai Mozzarella', 'Phô mai Mozzarella mềm dai, dùng làm pizza, salad hay ăn kèm cà chua.', 'Bảo quản lạnh 2-4°C, dùng trong 7 ngày sau khi mở.', 'gói 200g', 78000, 0, '2026-12-25', '2027-02-15', 280.00, 22.00, 17.00, 2.20, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(118, 4, 'Bơ lạt hữu cơ', 'Bơ lạt hữu cơ từ sữa tươi, thơm béo, dùng làm bánh và nấu ăn.', 'Bảo quản lạnh 2-4°C, dùng trong 30 ngày.', 'gói 200g', 96000, 0, '2026-12-25', '2027-03-15', 717.00, 0.90, 81.00, 0.10, 0.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(119, 4, 'Sữa tươi tiệt trùng nguyên kem', 'Sữa tươi tiệt trùng nguyên kem hữu cơ, vị béo tự nhiên, không đường.', 'Bảo quản lạnh 2-6°C, dùng trong 5 ngày sau khi mở.', 'hộp 1 lít', 52000, 0, '2026-12-25', '2027-01-20', 64.00, 3.30, 3.60, 4.80, 0.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(120, 4, 'Sữa đặc có đường', 'Sữa đặc có đường tiện lợi cho cà phê, bánh và đồ uống.', 'Bảo quản mát, đậy kín sau khi mở.', 'lon 380g', 38000, 0, '2026-12-25', '2027-06-30', 321.00, 7.90, 8.70, 54.40, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(121, 5, 'Trứng gà ta hữu cơ', 'Trứng gà ta hữu cơ thả vườn, lòng đỏ đậm, thơm béo.', 'Bảo quản lạnh 2-6°C, dùng trong 3 tuần.', 'hộp 10 quả', 62000, 0, '2026-12-25', '2027-01-20', 143.00, 12.60, 9.50, 0.70, 0.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(122, 5, 'Trứng gà thả vườn', 'Trứng gà thả vườn sạch, vỏ hồng tự nhiên, giàu đạm.', 'Bảo quản lạnh 2-6°C, dùng trong 3 tuần.', 'hộp 10 quả', 52000, 0, '2026-12-25', '2027-01-20', 143.00, 12.60, 9.50, 0.70, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(123, 5, 'Trứng vịt tươi', 'Trứng vịt tươi béo ngậy, thích hợp luộc, ốp la hoặc làm bánh.', 'Bảo quản lạnh 2-6°C, dùng trong 2 tuần.', 'hộp 10 quả', 42000, 0, '2026-12-25', '2027-01-15', 185.00, 12.80, 13.80, 1.50, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(124, 5, 'Trứng cút tươi', 'Trứng cút tươi nhỏ xinh, giàu dinh dưỡng, tiện chế biến.', 'Bảo quản lạnh 2-6°C, dùng trong 3 tuần.', 'hộp 20 quả', 28000, 0, '2026-12-25', '2027-01-20', 158.00, 13.00, 11.10, 0.40, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(125, 5, 'Trứng gà ác hữu cơ', 'Trứng gà ác hữu cơ nhỏ, vỏ sẫm, bổ dưỡng cho cả gia đình.', 'Bảo quản lạnh 2-6°C, dùng trong 3 tuần.', 'hộp 10 quả', 75000, 0, '2026-12-25', '2027-01-20', 154.00, 13.00, 10.00, 0.50, 0.00, 1, 'dang_ban', '2026-12-25 08:00:00'),
(126, 5, 'Trứng vịt muối', 'Trứng vịt muối lòng đỏ béo bùi, ăn kèm cháo hoặc làm bánh.', 'Bảo quản lạnh 2-6°C, dùng trong 1 tháng.', 'hộp 6 quả', 36000, 0, '2026-12-25', '2027-02-28', 190.00, 13.00, 14.00, 1.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(127, 5, 'Trứng gà non', 'Trứng gà non vỏ mỏng, vị thanh nhẹ, dễ ăn.', 'Bảo quản lạnh 2-6°C, dùng trong 2 tuần.', 'hộp 10 quả', 30000, 0, '2026-12-25', '2027-01-15', 120.00, 11.50, 8.00, 0.60, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(128, 5, 'Trứng ngỗng tươi', 'Trứng ngỗng tươi cỡ lớn, vị đậm, dùng luộc hoặc chiên.', 'Bảo quản lạnh 2-6°C, dùng trong 2 tuần.', 'quả', 25000, 0, '2026-12-25', '2027-01-20', 185.00, 13.90, 13.30, 1.40, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(129, 6, 'Thịt heo ba rọi rút sườn', 'Thịt ba rọi rút sườn tươi, có lớp mỡ và nạc xen kẽ, thích hợp nướng và kho.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 95000, 0, '2026-12-25', '2027-01-02', 518.00, 9.30, 53.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(130, 6, 'Thịt heo nạc dăm', 'Thịt heo nạc dăm mềm, ít mỡ, phù hợp xào, nấu canh, làm nhân.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 89000, 0, '2026-12-25', '2027-01-02', 143.00, 21.00, 5.70, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(131, 6, 'Thịt bò thăn nội', 'Thịt bò thăn nội mềm, thớ mịn, thích hợp nướng và áp chảo.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 300g', 165000, 0, '2026-12-25', '2027-01-02', 250.00, 26.00, 15.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(132, 6, 'Thịt bò bắp hoa', 'Thịt bò bắp hoa nhiều gân, nấu hầm mềm ngọt.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 195000, 0, '2026-12-25', '2027-01-02', 176.00, 24.00, 8.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(133, 6, 'Ức gà phi lê', 'Ức gà phi lê sạch da, giàu đạm, ít béo, dễ chế biến.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 78000, 0, '2026-12-25', '2027-01-02', 165.00, 31.00, 3.60, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(134, 6, 'Đùi gà góc tư', 'Đùi gà góc tư tươi, thịt chắc ngọt, thích hợp nướng, chiên, kho.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 68000, 0, '2026-12-25', '2027-01-02', 209.00, 18.00, 15.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(135, 6, 'Thịt heo xay', 'Thịt heo xay tươi, phù hợp làm chả, viên, bún bò, nấu canh.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 82000, 0, '2026-12-25', '2027-01-02', 263.00, 17.00, 21.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00'),
(136, 6, 'Sườn non heo', 'Sườn non heo tươi, nhiều thịt, thích hợp nướng, kho hoặc rim.', 'Bảo quản lạnh 0-4°C, dùng trong 2 ngày hoặc trữ đông.', 'khay 500g', 115000, 0, '2026-12-25', '2027-01-02', 277.00, 17.00, 23.00, 0.00, 0.00, 0, 'dang_ban', '2026-12-25 08:00:00');

-- ---------------------------------------------------------------------
-- 2) Hình ảnh sản phẩm mới (mã ảnh 201-236, mỗi sản phẩm 1 ảnh chính)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO hinh_anh_san_pham (ma_hinh_anh, ma_san_pham, duong_dan_hinh_anh) VALUES
(201, 101, '/images/products/101-xa-lach-romaine.jpg'),
(202, 102, '/images/products/102-cai-xoan-kale.jpg'),
(203, 103, '/images/products/103-sup-lo-xanh.jpg'),
(204, 104, '/images/products/104-rau-muong.jpg'),
(205, 105, '/images/products/105-rau-mong-toi.jpg'),
(206, 106, '/images/products/106-ca-rot.jpg'),
(207, 107, '/images/products/107-khoai-tay-da-lat.jpg'),
(208, 108, '/images/products/108-khoai-lang-mat.jpg'),
(209, 109, '/images/products/109-cu-cai-trang.jpg'),
(210, 110, '/images/products/110-cu-cai-do.jpg'),
(211, 111, '/images/products/111-hanh-tay.jpg'),
(212, 112, '/images/products/112-toi-ly-son.jpg'),
(213, 113, '/images/products/113-gung-tuoi.jpg'),
(214, 114, '/images/products/114-chuoi-su.jpg'),
(215, 115, '/images/products/115-xoai-cat.jpg'),
(216, 116, '/images/products/116-sua-chua-uong.jpg'),
(217, 117, '/images/products/117-pho-mai-mozzarella.jpg'),
(218, 118, '/images/products/118-bo-lat.jpg'),
(219, 119, '/images/products/119-sua-tuoi-nguyen-kem.jpg'),
(220, 120, '/images/products/120-sua-dac.jpg'),
(221, 121, '/images/products/121-trung-ga-ta-huu-co.jpg'),
(222, 122, '/images/products/122-trung-ga-tha-vuon.jpg'),
(223, 123, '/images/products/123-trung-vit-tuoi.png'),
(224, 124, '/images/products/124-trung-cut-tuoi.jpg'),
(225, 125, '/images/products/125-trung-ga-ac.jpg'),
(226, 126, '/images/products/126-trung-vit-muoi.jpg'),
(227, 127, '/images/products/127-trung-ga-non.jpg'),
(228, 128, '/images/products/128-trung-ngong.jpg'),
(229, 129, '/images/products/129-thit-heo-ba-roi.jpg'),
(230, 130, '/images/products/130-thit-heo-nac-dam.png'),
(231, 131, '/images/products/131-thit-bo-than-noi.jpg'),
(232, 132, '/images/products/132-thit-bo-bap-hoa.jpg'),
(233, 133, '/images/products/133-uc-ga-phi-le.jpg'),
(234, 134, '/images/products/134-dui-ga-goc-tu.jpg'),
(235, 135, '/images/products/135-thit-heo-xay.jpg'),
(236, 136, '/images/products/136-suon-non-heo.jpg');

-- ---------------------------------------------------------------------
-- 3) Tồn kho nhà cung cấp
--    NCC 11 (Nông trại Đà Lạt Xanh — Nông sản trồng trọt): rau, củ, quả
--    NCC 12 (Thủy sản Biển Xanh — Thực phẩm tươi sống): thịt
--    NCC 13 (Sữa sạch Mộc Châu — Thực phẩm chế biến): sữa, trứng
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho_nha_cung_cap (ma_nha_cung_cap, ma_san_pham, so_luong, ngay_cap_nhat) VALUES
(11, 101, 95, NOW()),
(11, 102, 108, NOW()),
(11, 103, 121, NOW()),
(11, 104, 44, NOW()),
(11, 105, 57, NOW()),
(11, 106, 77, NOW()),
(11, 107, 90, NOW()),
(11, 108, 103, NOW()),
(11, 109, 116, NOW()),
(11, 110, 39, NOW()),
(11, 111, 52, NOW()),
(11, 112, 65, NOW()),
(11, 113, 78, NOW()),
(11, 114, 98, NOW()),
(11, 115, 111, NOW()),
(13, 116, 41, NOW()),
(13, 117, 54, NOW()),
(13, 118, 67, NOW()),
(13, 119, 80, NOW()),
(13, 120, 93, NOW()),
(13, 121, 113, NOW()),
(13, 122, 36, NOW()),
(13, 123, 49, NOW()),
(13, 124, 62, NOW()),
(13, 125, 75, NOW()),
(13, 126, 88, NOW()),
(13, 127, 101, NOW()),
(13, 128, 114, NOW()),
(12, 129, 44, NOW()),
(12, 130, 57, NOW()),
(12, 131, 70, NOW()),
(12, 132, 83, NOW()),
(12, 133, 96, NOW()),
(12, 134, 109, NOW()),
(12, 135, 122, NOW()),
(12, 136, 45, NOW());

-- ---------------------------------------------------------------------
-- 4) Tồn kho theo 4 cửa hàng cho sản phẩm mới
--    (cùng công thức với 02_seed.sql để seed và CSDL live khớp nhau)
-- ---------------------------------------------------------------------
INSERT IGNORE INTO ton_kho (ma_cua_hang, ma_san_pham, so_luong_ton, ngay_cap_nhat)
SELECT c.ma_cua_hang, p.ma_san_pham,
       GREATEST(0, (p.ma_san_pham * 7 + c.ma_cua_hang * 11) MOD 90),
       NOW()
FROM cua_hang c CROSS JOIN san_pham p
WHERE p.ma_san_pham BETWEEN 101 AND 136;

-- Cập nhật tổng số lượng sản phẩm của toàn chuỗi cho sản phẩm mới
UPDATE san_pham p
SET p.so_luong = (SELECT COALESCE(SUM(t.so_luong_ton), 0) FROM ton_kho t WHERE t.ma_san_pham = p.ma_san_pham)
WHERE p.ma_san_pham BETWEEN 101 AND 136;

-- ---------------------------------------------------------------------
-- 5) Kiểm tra: số sản phẩm từng danh mục (yêu cầu mỗi nhóm >= 8)
-- ---------------------------------------------------------------------
SELECT dm.ma_danh_muc, dm.ten_danh_muc, COUNT(sp.ma_san_pham) AS so_san_pham
FROM danh_muc_san_pham dm
LEFT JOIN san_pham sp ON sp.ma_danh_muc = dm.ma_danh_muc
GROUP BY dm.ma_danh_muc, dm.ten_danh_muc
ORDER BY dm.ma_danh_muc;
