-- =====================================================================
--  ORGANIC - CHUỖI CỬA HÀNG THỰC PHẨM SẠCH
--  01_schema.sql : tạo CSDL và 17 bảng THEO ĐÚNG ERD
--  Cách chạy (MySQL Workbench): File > Open Script > chọn file này > nhấn ⚡ (hoặc Ctrl+Shift+Enter)
--  hoặc dòng lệnh:  mysql -u root -p < database/01_schema.sql
--  Script dùng CREATE ... IF NOT EXISTS nên chạy lại nhiều lần không làm mất dữ liệu.
-- =====================================================================

CREATE DATABASE IF NOT EXISTS organic_chain
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

USE organic_chain;

-- ---------------------------------------------------------------------
-- 1. nguoi_dung : tài khoản của MỌI tác nhân (khách hàng, nhân viên, nhà cung cấp, admin)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS nguoi_dung (
  ma_nguoi_dung  INTEGER       NOT NULL AUTO_INCREMENT,
  ho_ten         VARCHAR(100)  NOT NULL,
  email          VARCHAR(150)  NOT NULL,
  mat_khau       VARCHAR(255)  NOT NULL,
  so_dien_thoai  VARCHAR(20)   NULL,
  dia_chi        VARCHAR(255)  NULL,
  ngay_sinh      DATE          NULL,
  anh_dai_dien   VARCHAR(500)  NULL,
  vai_tro        ENUM('khach_hang','cua_hang_truong','nhan_vien_ban_hang','nhan_vien_kho','nha_cung_cap','admin')
                 NOT NULL DEFAULT 'khach_hang',
  trang_thai     ENUM('hoat_dong','bi_khoa','cho_duyet') NOT NULL DEFAULT 'hoat_dong',
  ngay_tao       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
  ngay_cap_nhat  DATETIME      NULL,
  CONSTRAINT pk_nguoi_dung PRIMARY KEY (ma_nguoi_dung),
  CONSTRAINT uq_nguoi_dung_email    UNIQUE (email)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 2. cua_hang : các cửa hàng (chi nhánh) trong chuỗi
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS cua_hang (
  ma_cua_hang   INTEGER       NOT NULL AUTO_INCREMENT,
  ten_cua_hang  VARCHAR(150)  NOT NULL,
  dia_chi       VARCHAR(255)  NOT NULL,
  so_dien_thoai VARCHAR(20)   NULL,
  trang_thai    ENUM('hoat_dong','tam_ngung') NOT NULL DEFAULT 'hoat_dong',
  CONSTRAINT pk_cua_hang PRIMARY KEY (ma_cua_hang)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 3. nhan_vien : nhân viên (kế thừa nguoi_dung) và cửa hàng làm việc
--    chuc_vu nhận 1 trong 3 giá trị: cua_hang_truong | nhan_vien_ban_hang | nhan_vien_kho
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS nhan_vien (
  ma_nhan_vien  INTEGER      NOT NULL,
  ma_cua_hang   INTEGER      NOT NULL,
  chuc_vu       VARCHAR(80)  NULL,
  cccd          VARCHAR(20)  NULL,
  ngay_vao_lam  DATE         NULL,
  trang_thai    ENUM('dang_lam','nghi_viec') NULL,
  CONSTRAINT pk_nhan_vien PRIMARY KEY (ma_nhan_vien),
  CONSTRAINT uq_nhan_vien_cccd UNIQUE (cccd),
  CONSTRAINT fk_nhan_vien_nguoi_dung FOREIGN KEY (ma_nhan_vien) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_nhan_vien_cua_hang FOREIGN KEY (ma_cua_hang) REFERENCES cua_hang (ma_cua_hang)
    ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 4. nha_cung_cap : nhà cung cấp (kế thừa nguoi_dung)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS nha_cung_cap (
  ma_nha_cung_cap  INTEGER       NOT NULL,
  ten_nha_cung_cap VARCHAR(150)  NOT NULL,
  xuat_xu          VARCHAR(100)  NULL,
  loai_nha_cung_cap ENUM('nong_san_trong_trot','thuc_pham_che_bien','thuc_pham_tuoi_song') NOT NULL DEFAULT 'nong_san_trong_trot',
  trang_thai       ENUM('dang_hop_tac','tam_ngung') NOT NULL DEFAULT 'dang_hop_tac',
  CONSTRAINT pk_nha_cung_cap PRIMARY KEY (ma_nha_cung_cap),
  CONSTRAINT fk_nha_cung_cap_nguoi_dung FOREIGN KEY (ma_nha_cung_cap) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 5. danh_muc_san_pham : danh mục sản phẩm
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS danh_muc_san_pham (
  ma_danh_muc  INTEGER       NOT NULL AUTO_INCREMENT,
  ten_danh_muc VARCHAR(100)  NOT NULL,
  mo_ta        TEXT          NULL,
  CONSTRAINT pk_danh_muc PRIMARY KEY (ma_danh_muc)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 6. san_pham : sản phẩm (dùng chung cho toàn chuỗi)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS san_pham (
  ma_san_pham    INTEGER        NOT NULL AUTO_INCREMENT,
  ma_danh_muc    INTEGER        NOT NULL,
  ten_san_pham   VARCHAR(180)   NOT NULL,
  mo_ta          TEXT           NULL,
  cach_bao_quan  TEXT           NULL,
  don_vi_tinh    VARCHAR(40)    NOT NULL,
  gia_ban        DECIMAL(12,2)  NOT NULL,
  so_luong       INTEGER        NOT NULL DEFAULT 0,
  ngay_nhap      DATE           NULL,
  han_su_dung    DATE           NULL,
  nang_luong_kcal DECIMAL(8,2)  NULL,
  protein_g      DECIMAL(8,2)   NULL,
  chat_beo_g     DECIMAL(8,2)   NULL,
  carbohydrate_g DECIMAL(8,2)   NULL,
  chat_xo_g      DECIMAL(8,2)   NULL,
  la_huu_co      TINYINT(1)     NULL,
  trang_thai     ENUM('dang_ban','ngung_ban') NOT NULL DEFAULT 'dang_ban',
  ngay_tao       DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
  ngay_cap_nhat  DATETIME       NULL,
  CONSTRAINT pk_san_pham PRIMARY KEY (ma_san_pham),
  CONSTRAINT fk_san_pham_danh_muc FOREIGN KEY (ma_danh_muc) REFERENCES danh_muc_san_pham (ma_danh_muc)
    ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 7. hinh_anh_san_pham : hình ảnh sản phẩm (1 sản phẩm có nhiều hình)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS hinh_anh_san_pham (
  ma_hinh_anh        INTEGER       NOT NULL AUTO_INCREMENT,
  ma_san_pham        INTEGER       NOT NULL,
  duong_dan_hinh_anh VARCHAR(500)  NOT NULL,
  CONSTRAINT pk_hinh_anh_san_pham PRIMARY KEY (ma_hinh_anh),
  CONSTRAINT fk_hinh_anh_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 8. don_hang : đơn hàng (bán online hoặc bán tại quầy)
--    ma_nguoi_dung = NULL khi khách vãng lai mua trực tiếp tại quầy
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS don_hang (
  ma_don_hang   INTEGER        NOT NULL AUTO_INCREMENT,
  ma_nguoi_dung INTEGER        NULL,
  ma_cua_hang   INTEGER        NOT NULL,
  ngay_dat      DATETIME       NOT NULL,
  tong_tien     DECIMAL(12,2)  NOT NULL,
  trang_thai    ENUM('cho_xu_ly','da_xac_nhan','dang_giao','da_giao','da_huy') NOT NULL DEFAULT 'cho_xu_ly',
  ghi_chu       VARCHAR(500)   NULL,
  CONSTRAINT pk_don_hang PRIMARY KEY (ma_don_hang),
  CONSTRAINT fk_don_hang_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT fk_don_hang_cua_hang FOREIGN KEY (ma_cua_hang) REFERENCES cua_hang (ma_cua_hang)
    ON DELETE RESTRICT ON UPDATE CASCADE,
  INDEX ix_don_hang_ngay_dat (ngay_dat),
  INDEX ix_don_hang_trang_thai (trang_thai)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 9. chi_tiet_don_hang : sản phẩm trong đơn hàng (don_gia = giá tại thời điểm mua)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS chi_tiet_don_hang (
  ma_don_hang INTEGER        NOT NULL,
  ma_san_pham INTEGER        NOT NULL,
  so_luong    INTEGER        NOT NULL,
  don_gia     DECIMAL(12,2)  NOT NULL,
  CONSTRAINT pk_chi_tiet_don_hang PRIMARY KEY (ma_don_hang, ma_san_pham),
  CONSTRAINT fk_ctdh_don_hang FOREIGN KEY (ma_don_hang) REFERENCES don_hang (ma_don_hang)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_ctdh_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 10. dia_chi_nguoi_nhan : thông tin giao hàng của đơn hàng (1 - 1 với don_hang)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS dia_chi_nguoi_nhan (
  ma_don_hang  INTEGER       NOT NULL,
  ten_nguoi_nhan VARCHAR(100) NOT NULL,
  so_dien_thoai VARCHAR(20)  NOT NULL,
  dia_chi      VARCHAR(255)  NOT NULL,
  CONSTRAINT pk_dia_chi_nguoi_nhan PRIMARY KEY (ma_don_hang),
  CONSTRAINT fk_dcn_don_hang FOREIGN KEY (ma_don_hang) REFERENCES don_hang (ma_don_hang)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 11. thanh_toan : thanh toán của đơn hàng (1 - 1 với don_hang)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS thanh_toan (
  ma_don_hang     INTEGER       NOT NULL,
  ma_nguoi_xac_nhan INTEGER     NULL,
  phuong_thuc     VARCHAR(50)   NOT NULL,
  ma_giao_dich    VARCHAR(100)  NOT NULL,
  trang_thai      ENUM('cho_xac_nhan','thanh_cong','that_bai','da_hoan_tien') NOT NULL DEFAULT 'cho_xac_nhan',
  ngay_thanh_toan DATETIME      NOT NULL,
  ngay_xac_nhan   DATETIME      NULL,
  ghi_chu         VARCHAR(255)  NULL,
  CONSTRAINT pk_thanh_toan PRIMARY KEY (ma_don_hang),
  CONSTRAINT fk_thanh_toan_don_hang FOREIGN KEY (ma_don_hang) REFERENCES don_hang (ma_don_hang)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_thanh_toan_nguoi_dung FOREIGN KEY (ma_nguoi_xac_nhan) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE SET NULL ON UPDATE CASCADE,
  INDEX ix_thanh_toan_trang_thai (trang_thai),
  INDEX ix_thanh_toan_ngay_thanh_toan (ngay_thanh_toan)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 12. danh_gia_san_pham : đánh giá sản phẩm của khách hàng + phản hồi của cửa hàng
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS danh_gia_san_pham (
  ma_danh_gia      INTEGER   NOT NULL AUTO_INCREMENT,
  ma_nguoi_dung    INTEGER   NOT NULL,
  ma_san_pham      INTEGER   NOT NULL,
  so_sao           TINYINT   NOT NULL,
  noi_dung         TEXT      NOT NULL,
  ngay_danh_gia    DATETIME  NOT NULL,
  phan_hoi         TEXT      NULL,
  ma_nguoi_phan_hoi INTEGER  NULL,
  ngay_phan_hoi    DATETIME  NULL,
  phan_hoi_khach   TEXT      NULL,
  ngay_phan_hoi_khach DATETIME NULL,
  trang_thai       ENUM('hien_thi','an') NOT NULL DEFAULT 'hien_thi',
  CONSTRAINT pk_danh_gia PRIMARY KEY (ma_danh_gia),
  CONSTRAINT fk_danh_gia_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_danh_gia_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_danh_gia_nguoi_phan_hoi FOREIGN KEY (ma_nguoi_phan_hoi) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE SET NULL ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 13. phieu_nhap_kho : phiếu nhập hàng của cửa hàng từ nhà cung cấp
--     Quy trình: tạo (cho_duyet) -> nhà cung cấp xác nhận xuất (da_xac_nhan)
--                -> nhân viên kho xác nhận nhập (hoan_thành) -> tăng tồn kho
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS phieu_nhap_kho (
  ma_phieu_nhap     INTEGER        NOT NULL AUTO_INCREMENT,
  ma_cua_hang       INTEGER        NOT NULL,
  ma_nha_cung_cap   INTEGER        NOT NULL,
  ma_nhan_vien_tao  INTEGER        NOT NULL,
  ma_nhan_vien_kho  INTEGER        NULL,
  ngay_tao          DATETIME       NOT NULL,
  ngay_nhan_du_kien DATE           NULL,
  ngay_xac_nhan_xuat DATETIME      NULL,
  ngay_xac_nhan_nhap DATETIME      NULL,
  tong_tien         DECIMAL(12,2)  NULL,
  trang_thai        ENUM('cho_duyet','da_xac_nhan','hoan_thanh','bi_tu_choi','da_huy') NOT NULL DEFAULT 'cho_duyet',
  ghi_chu           VARCHAR(500)   NULL,
  CONSTRAINT pk_phieu_nhap PRIMARY KEY (ma_phieu_nhap),
  CONSTRAINT fk_phieu_nhap_cua_hang FOREIGN KEY (ma_cua_hang) REFERENCES cua_hang (ma_cua_hang)
    ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT fk_phieu_nhap_nha_cung_cap FOREIGN KEY (ma_nha_cung_cap) REFERENCES nha_cung_cap (ma_nha_cung_cap)
    ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT fk_phieu_nhap_nv_tao FOREIGN KEY (ma_nhan_vien_tao) REFERENCES nhan_vien (ma_nhan_vien)
    ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT fk_phieu_nhap_nv_kho FOREIGN KEY (ma_nhan_vien_kho) REFERENCES nhan_vien (ma_nhan_vien)
    ON DELETE SET NULL ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 14. chi_tiet_phieu_nhap : sản phẩm trong phiếu nhập
--     so_luong_yeu_cau (cửa hàng đề xuất) -> so_luong_xuat (NCC xác nhận) -> so_luong_thuc_nhan (kho nhận)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS chi_tiet_phieu_nhap (
  ma_phieu_nhap    INTEGER        NOT NULL,
  ma_san_pham      INTEGER        NOT NULL,
  so_luong_yeu_cau INTEGER        NOT NULL,
  so_luong_xuat    INTEGER        NULL,
  so_luong_thuc_nhan INTEGER       NULL,
  don_gia_nhap     DECIMAL(12,2)  NOT NULL,
  CONSTRAINT pk_chi_tiet_phieu_nhap PRIMARY KEY (ma_phieu_nhap, ma_san_pham),
  CONSTRAINT fk_ctpn_phieu_nhap FOREIGN KEY (ma_phieu_nhap) REFERENCES phieu_nhap_kho (ma_phieu_nhap)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_ctpn_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 15. ton_kho : tồn kho theo TỪNG cửa hàng (1 sản phẩm - 1 cửa hàng)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ton_kho (
  ma_cua_hang  INTEGER   NOT NULL,
  ma_san_pham  INTEGER   NOT NULL,
  so_luong_ton INTEGER   NOT NULL DEFAULT 0,
  ngay_cap_nhat DATETIME NOT NULL,
  CONSTRAINT pk_ton_kho PRIMARY KEY (ma_cua_hang, ma_san_pham),
  CONSTRAINT fk_ton_kho_cua_hang FOREIGN KEY (ma_cua_hang) REFERENCES cua_hang (ma_cua_hang)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_ton_kho_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 16. san_pham_nguoi_dung : tương tác người dùng - sản phẩm
--     loai_tuong_tac = 'yeu_thich' (so_luong NULL) | 'gio_hang' (so_luong > 0)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS san_pham_nguoi_dung (
  ma_nguoi_dung  INTEGER     NOT NULL,
  ma_san_pham    INTEGER     NOT NULL,
  loai_tuong_tac ENUM('yeu_thich','gio_hang') NOT NULL,
  so_luong       INTEGER     NULL,
  ngay_tao       DATETIME    NOT NULL,
  CONSTRAINT pk_san_pham_nguoi_dung PRIMARY KEY (ma_nguoi_dung, ma_san_pham, loai_tuong_tac),
  CONSTRAINT fk_spnd_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_spnd_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 17. ton_kho_nha_cung_cap : số lượng mặt hàng hiện có của nhà cung cấp
--     Nhà cung cấp tự khai báo số lượng cho các sản phẩm thuộc nhóm hàng của mình
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ton_kho_nha_cung_cap (
  ma_nha_cung_cap INTEGER  NOT NULL,
  ma_san_pham     INTEGER  NOT NULL,
  so_luong        INTEGER  NOT NULL DEFAULT 0,
  ngay_cap_nhat   DATETIME NULL,
  CONSTRAINT pk_ton_kho_nha_cung_cap PRIMARY KEY (ma_nha_cung_cap, ma_san_pham),
  CONSTRAINT fk_tkncc_nha_cung_cap FOREIGN KEY (ma_nha_cung_cap) REFERENCES nha_cung_cap (ma_nha_cung_cap)
    ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT fk_tkncc_san_pham FOREIGN KEY (ma_san_pham) REFERENCES san_pham (ma_san_pham)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- 18. bai_viet : tin/bài viết do nhân viên bán hàng đăng, hiển thị ở trang Blog
--     (bảng bổ sung ngoài ERD gốc để phục vụ chức năng "Đăng tin")
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS bai_viet (
  ma_bai_viet   INTEGER      NOT NULL AUTO_INCREMENT,
  ma_nguoi_dung INTEGER      NOT NULL,
  tieu_de       VARCHAR(255) NOT NULL,
  chuyen_muc    VARCHAR(80)  NULL,
  hinh_anh      TEXT         NULL COMMENT 'Nhiều ảnh: mỗi dòng một đường dẫn',
  mo_ta         VARCHAR(500) NULL,
  noi_dung      TEXT         NOT NULL,
  trang_thai    VARCHAR(20)  NOT NULL DEFAULT 'hien_thi',
  ngay_tao      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  ngay_cap_nhat DATETIME     NULL,
  CONSTRAINT pk_bai_viet PRIMARY KEY (ma_bai_viet),
  CONSTRAINT fk_bai_viet_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung (ma_nguoi_dung)
    ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE = InnoDB;

-- Kiểm tra kết quả
SELECT TABLE_NAME AS `Bảng`, TABLE_ROWS AS `Số dòng (ước tính)`
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'organic_chain'
ORDER BY TABLE_NAME;
