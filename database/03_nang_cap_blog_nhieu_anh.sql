-- =====================================================================
--  Nâng cấp CSDL đã tạo từ phiên bản trước:
--  cột bai_viet.hinh_anh chuyển sang TEXT để lưu nhiều ảnh
--  (mỗi dòng một đường dẫn ảnh, ảnh đầu tiên là ảnh đại diện).
--  Chạy một lần trong MySQL Workbench hoặc dòng lệnh:
--    mysql -u root -p < database/03_nang_cap_blog_nhieu_anh.sql
-- =====================================================================

USE organic_chain;

ALTER TABLE bai_viet
  MODIFY COLUMN hinh_anh TEXT NULL COMMENT 'Nhiều ảnh: mỗi dòng một đường dẫn';
