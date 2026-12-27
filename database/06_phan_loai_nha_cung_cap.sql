-- =====================================================================
--  06_phan_loai_nha_cung_cap.sql
--  Chuyển loại hình nhà cung cấp sang 3 loại:
--    nong_san_trong_trot : Nông sản (trồng trọt) — Rau, Củ, Quả (danh mục 1–3)
--    thuc_pham_che_bien  : Thực phẩm chế biến    — Sữa, Trứng    (danh mục 4–5)
--    thuc_pham_tuoi_song : Thực phẩm tươi sống   — Thịt, Hải sản (danh mục 6–7)
--  Dùng cho CSDL đã tạo từ phiên bản trước (đang dùng nong_trai / co_so_thuy_san).
--  Chạy MỘT LẦN; nếu tạo lại CSDL từ 01_schema.sql + 02_seed.sql thì không cần chạy file này.
-- =====================================================================

USE organic_chain;
SET NAMES utf8mb4;

-- 1. Mở rộng ENUM để chứa cả giá trị cũ lẫn giá trị mới trong lúc chuyển dữ liệu
ALTER TABLE nha_cung_cap
  MODIFY COLUMN loai_nha_cung_cap ENUM(
    'nong_trai','co_so_thuy_san',
    'nong_san_trong_trot','thuc_pham_che_bien','thuc_pham_tuoi_song'
  ) NOT NULL DEFAULT 'nong_san_trong_trot';

-- 2. Cơ sở thủy sản → Thực phẩm tươi sống (thịt, hải sản)
UPDATE nha_cung_cap
SET loai_nha_cung_cap = 'thuc_pham_tuoi_song'
WHERE loai_nha_cung_cap = 'co_so_thuy_san';

-- 3. Nông trại chuyên sữa / trứng / chế biến → Thực phẩm chế biến
UPDATE nha_cung_cap
SET loai_nha_cung_cap = 'thuc_pham_che_bien'
WHERE loai_nha_cung_cap = 'nong_trai'
  AND (ma_nha_cung_cap = 13
       OR ten_nha_cung_cap LIKE '%Sữa%'
       OR ten_nha_cung_cap LIKE '%Trứng%'
       OR ten_nha_cung_cap LIKE '%chế biến%');

-- 4. Các nông trại còn lại → Nông sản (trồng trọt)
UPDATE nha_cung_cap
SET loai_nha_cung_cap = 'nong_san_trong_trot'
WHERE loai_nha_cung_cap = 'nong_trai';

-- 5. Thu gọn ENUM còn đúng 3 loại hình mới
ALTER TABLE nha_cung_cap
  MODIFY COLUMN loai_nha_cung_cap ENUM(
    'nong_san_trong_trot','thuc_pham_che_bien','thuc_pham_tuoi_song'
  ) NOT NULL DEFAULT 'nong_san_trong_trot';
