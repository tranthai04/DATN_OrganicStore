-- =====================================================================
--  00_reset.sql : XÓA TOÀN BỘ CSDL organic_chain (để tạo lại từ đầu)
--  ⚠ CẢNH BÁO: mọi dữ liệu trong CSDL sẽ bị xóa vĩnh viễn.
--  Sau khi chạy file này, chạy lại 01_schema.sql rồi 02_seed.sql.
-- =====================================================================

DROP DATABASE IF EXISTS organic_chain;
