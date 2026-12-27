-- =====================================================================
--  04_tach_7_danh_muc.sql
--  Nâng cấp CSDL đang dùng từ 8 danh mục (4 nhóm đầu gộp + 4 nhóm chế biến)
--  thành ĐÚNG 7 danh mục:
--    1 Rau | 2 Củ | 3 Quả | 4 Sữa | 5 Trứng | 6 Thịt | 7 Hải sản
--  Đồng thời xóa 4 nhóm chế biến (Bánh mì & bánh ngọt, Ngũ cốc & mì,
--  Đồ uống, Đồ ăn vặt), toàn bộ sản phẩm và dữ liệu liên quan của các nhóm này,
--  xóa tài khoản nhà cung cấp loại "cơ sở chế biến" không còn nhóm hàng.
--  Chỉ cần chạy MỘT LẦN (nếu tạo lại CSDL từ 01_schema.sql + 02_seed.sql
--  thì không cần chạy file này).
-- =====================================================================

USE organic_chain;
SET NAMES utf8mb4;

START TRANSACTION;

-- 1. Xác định các sản phẩm thuộc 4 nhóm chế biến cần xóa
DROP TEMPORARY TABLE IF EXISTS tmp_sp_xoa;
CREATE TEMPORARY TABLE tmp_sp_xoa (ma_san_pham INT PRIMARY KEY);
INSERT INTO tmp_sp_xoa (ma_san_pham)
SELECT ma_san_pham FROM san_pham WHERE ma_danh_muc IN (5, 6, 7, 8);

-- 2. Các đơn hàng bị ảnh hưởng và các đơn còn món khác giữ lại
DROP TEMPORARY TABLE IF EXISTS tmp_don_xoa;
CREATE TEMPORARY TABLE tmp_don_xoa (ma_don_hang INT PRIMARY KEY);
INSERT INTO tmp_don_xoa (ma_don_hang)
SELECT DISTINCT c.ma_don_hang
FROM chi_tiet_don_hang c
JOIN tmp_sp_xoa x ON x.ma_san_pham = c.ma_san_pham;

DROP TEMPORARY TABLE IF EXISTS tmp_don_con_lai;
CREATE TEMPORARY TABLE tmp_don_con_lai (ma_don_hang INT PRIMARY KEY);
INSERT INTO tmp_don_con_lai (ma_don_hang)
SELECT DISTINCT c.ma_don_hang
FROM chi_tiet_don_hang c
WHERE c.ma_don_hang IN (SELECT ma_don_hang FROM tmp_don_xoa)
  AND c.ma_san_pham NOT IN (SELECT ma_san_pham FROM tmp_sp_xoa);

-- 3. Các đơn còn món giữ lại: trừ đúng giá trị các dòng bị xóa khỏi tổng tiền
--    (giữ nguyên phí giao hàng / giảm giá đã cộng trong tổng tiền cũ)
UPDATE don_hang dh
JOIN (
    SELECT c.ma_don_hang, SUM(c.so_luong * c.don_gia) AS tien_xoa
    FROM chi_tiet_don_hang c
    JOIN tmp_sp_xoa x ON x.ma_san_pham = c.ma_san_pham
    GROUP BY c.ma_don_hang
) t ON t.ma_don_hang = dh.ma_don_hang
JOIN tmp_don_con_lai k ON k.ma_don_hang = dh.ma_don_hang
SET dh.tong_tien = GREATEST(0, dh.tong_tien - t.tien_xoa);

-- 4. Xóa dữ liệu con liên quan đến sản phẩm bị xóa
DELETE FROM danh_gia_san_pham
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM san_pham_nguoi_dung
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM ton_kho
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM ton_kho_nha_cung_cap
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM hinh_anh_san_pham
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM chi_tiet_don_hang
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

DELETE FROM chi_tiet_phieu_nhap
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

-- 5. Xóa các đơn hàng không còn dòng sản phẩm nào
DELETE FROM thanh_toan
WHERE ma_don_hang IN (
    SELECT ma_don_hang FROM tmp_don_xoa
    WHERE ma_don_hang NOT IN (SELECT ma_don_hang FROM tmp_don_con_lai)
);

DELETE FROM dia_chi_nguoi_nhan
WHERE ma_don_hang IN (
    SELECT ma_don_hang FROM tmp_don_xoa
    WHERE ma_don_hang NOT IN (SELECT ma_don_hang FROM tmp_don_con_lai)
);

DELETE FROM don_hang
WHERE ma_don_hang IN (
    SELECT ma_don_hang FROM tmp_don_xoa
    WHERE ma_don_hang NOT IN (SELECT ma_don_hang FROM tmp_don_con_lai)
);

-- 6. Xóa các phiếu nhập không còn dòng sản phẩm nào
DELETE FROM phieu_nhap_kho pn
WHERE NOT EXISTS (
    SELECT 1 FROM chi_tiet_phieu_nhap c WHERE c.ma_phieu_nhap = pn.ma_phieu_nhap
);

-- 7. Xóa sản phẩm thuộc 4 nhóm chế biến
DELETE FROM san_pham
WHERE ma_san_pham IN (SELECT ma_san_pham FROM tmp_sp_xoa);

-- 8. Xóa tài khoản nhà cung cấp loại "cơ sở chế biến" (không còn nhóm hàng;
--    các phiếu nhập của họ đã được xóa ở bước 6)
DELETE FROM nguoi_dung
WHERE vai_tro = 'nha_cung_cap'
  AND ma_nguoi_dung IN (
      SELECT ma_nha_cung_cap FROM nha_cung_cap WHERE loai_nha_cung_cap = 'co_so_che_bien'
  );

-- 9. Tách 4 nhóm đầu thành 7 nhóm mới qua mã tạm 101..107
INSERT INTO danh_muc_san_pham (ma_danh_muc, ten_danh_muc, mo_ta) VALUES
(101, 'Rau',     'Rau tươi, rau ăn lá và rau gia vị trồng theo tiêu chuẩn VietGAP và hữu cơ.'),
(102, 'Củ',      'Các loại củ tươi như cà rốt, khoai tây, củ cải, hành, tỏi.'),
(103, 'Quả',     'Trái cây và quả tươi giàu vitamin, thu hoạch tự nhiên.'),
(104, 'Sữa',     'Sữa tươi, sữa chua, phô mai và các sản phẩm từ sữa sạch, tươi mỗi ngày.'),
(105, 'Trứng',   'Trứng gà, trứng vịt và trứng gia cầm sạch, có nguồn gốc rõ ràng.'),
(106, 'Thịt',    'Thịt heo, gà, bò có nguồn gốc rõ ràng, kiểm định thú y.'),
(107, 'Hải sản', 'Cá, tôm, cua, mực và hải sản tươi sống, đánh bắt và nuôi trồng bền vững.');

UPDATE san_pham
SET ma_danh_muc = CASE
    WHEN ma_san_pham IN (4, 5, 14) THEN 101            -- Rau
    WHEN ma_san_pham IN (8, 12, 16, 18, 23, 29) THEN 103 -- Quả
    WHEN ma_san_pham IN (3, 9, 10) THEN 104            -- Sữa
    WHEN ma_san_pham IN (6, 31, 32, 33, 34, 35, 36, 37) THEN 107 -- Hải sản
    ELSE ma_danh_muc
END
WHERE ma_danh_muc IN (1, 2, 4);

-- Xóa các danh mục cũ (lúc này không còn sản phẩm tham chiếu)
DELETE FROM danh_muc_san_pham WHERE ma_danh_muc IN (1, 2, 3, 4, 5, 6, 7, 8);

-- Tạo lại 7 danh mục với mã 1..7
INSERT INTO danh_muc_san_pham (ma_danh_muc, ten_danh_muc, mo_ta) VALUES
(1, 'Rau',     'Rau tươi, rau ăn lá và rau gia vị trồng theo tiêu chuẩn VietGAP và hữu cơ.'),
(2, 'Củ',      'Các loại củ tươi như cà rốt, khoai tây, củ cải, hành, tỏi.'),
(3, 'Quả',     'Trái cây và quả tươi giàu vitamin, thu hoạch tự nhiên.'),
(4, 'Sữa',     'Sữa tươi, sữa chua, phô mai và các sản phẩm từ sữa sạch, tươi mỗi ngày.'),
(5, 'Trứng',   'Trứng gà, trứng vịt và trứng gia cầm sạch, có nguồn gốc rõ ràng.'),
(6, 'Thịt',    'Thịt heo, gà, bò có nguồn gốc rõ ràng, kiểm định thú y.'),
(7, 'Hải sản', 'Cá, tôm, cua, mực và hải sản tươi sống, đánh bắt và nuôi trồng bền vững.');

UPDATE san_pham
SET ma_danh_muc = ma_danh_muc - 100
WHERE ma_danh_muc IN (101, 102, 103, 104, 105, 106, 107);

DELETE FROM danh_muc_san_pham WHERE ma_danh_muc BETWEEN 101 AND 107;

-- Cập nhật lại tổng tồn của sản phẩm còn lại
UPDATE san_pham p
SET p.so_luong = COALESCE((
    SELECT SUM(t.so_luong_ton) FROM ton_kho t WHERE t.ma_san_pham = p.ma_san_pham
), 0);

COMMIT;

-- 10. Loại hình NCC còn 2 loại cũ: nông trại và cơ sở thủy sản
--     (chạy tiếp 06_phan_loai_nha_cung_cap.sql để chuyển sang 3 loại hình mới)
ALTER TABLE nha_cung_cap
  MODIFY COLUMN loai_nha_cung_cap ENUM('nong_trai','co_so_thuy_san') NOT NULL DEFAULT 'nong_trai';

ALTER TABLE danh_muc_san_pham AUTO_INCREMENT = 8;
