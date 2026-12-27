/* Organic — mã JavaScript dùng chung của website */
(function () {
  "use strict";

  /* ---------- Thông báo nổi (toast) ---------- */
  function toast(msg, type) {
    var box = document.getElementById("toast-box");
    if (!box) return;
    var kieuHopLe = ["success", "danger", "warning", "info", "primary", "secondary"];
    var kieu = kieuHopLe.indexOf(type) >= 0 ? type : "success";
    var d = document.createElement("div");
    d.className = "toast align-items-center text-bg-" + kieu + " border-0";
    d.setAttribute("role", "alert");

    var hang = document.createElement("div");
    hang.className = "d-flex";
    var than = document.createElement("div");
    than.className = "toast-body";
    than.textContent = msg == null ? "" : String(msg);
    var nutDong = document.createElement("button");
    nutDong.type = "button";
    nutDong.className = "btn-close btn-close-white me-2 m-auto";
    nutDong.setAttribute("data-bs-dismiss", "toast");
    nutDong.setAttribute("aria-label", "Đóng");
    hang.appendChild(than);
    hang.appendChild(nutDong);
    d.appendChild(hang);

    box.appendChild(d);
    if (window.bootstrap) {
      var t = new bootstrap.Toast(d, { delay: 2600 });
      t.show();
      d.addEventListener("hidden.bs.toast", function () { d.remove(); });
    }
  }

  function fmt(n) { return new Intl.NumberFormat("vi-VN").format(Math.round(Number(n) || 0)) + "₫"; }

  /* Tạo thẻ DOM an toàn: chỉ gán textContent, không ghép chuỗi HTML từ dữ liệu máy chủ. */
  function taoThe(tag, className, text) {
    var e = document.createElement(tag);
    if (className) e.className = className;
    if (text !== undefined && text !== null) e.textContent = String(text);
    return e;
  }

  /* ---------- Cập nhật số lượng trên biểu tượng giỏ hàng ---------- */
  function capNhatBadge(count) {
    document.querySelectorAll("[data-cart-count]").forEach(function (e) {
      e.textContent = count;
      e.style.display = count > 0 ? "" : "none";
    });
  }

  /* ---------- Mini giỏ hàng trong offcanvas ---------- */
  function veMiniCart(data) {
    var hop = document.getElementById("mini-cart");
    if (!hop) return;
    hop.textContent = "";

    if (!data || !data.items || !data.items.length) {
      hop.appendChild(taoThe("h4", "mb-3 text-primary", "Giỏ hàng"));
      hop.appendChild(taoThe("p", "text-muted", hop.getAttribute("data-empty") || "Giỏ hàng trống."));
      var nutMua = taoThe("a", "btn btn-primary w-100", "Tiếp tục mua sắm");
      nutMua.href = "/GioHang";
      hop.appendChild(nutMua);
      return;
    }

    var tieuDe = taoThe("h4", "d-flex justify-content-between align-items-center mb-3");
    tieuDe.appendChild(taoThe("span", "text-primary", "Giỏ hàng"));
    tieuDe.appendChild(taoThe("span", "badge bg-primary rounded-pill", data.count == null ? "" : data.count));
    hop.appendChild(tieuDe);

    var ds = taoThe("ul", "list-group mb-3");
    data.items.forEach(function (i) {
      var gia = Number(i.price) || 0;
      var soLuong = Number(i.qty) || 0;
      var dong = taoThe("li", "list-group-item d-flex justify-content-between lh-sm gap-2");

      var trai = taoThe("div", "d-flex gap-2 align-items-center");
      var img = document.createElement("img");
      img.src = i.img || "/images/sample-image.jpg";
      img.alt = "";
      img.style.cssText = "width:44px;height:44px;object-fit:contain";
      var thongTin = document.createElement("div");
      thongTin.appendChild(taoThe("h6", "my-0 small", i.name || ""));
      thongTin.appendChild(taoThe("small", "text-body-secondary", soLuong + " × " + fmt(gia)));
      trai.appendChild(img);
      trai.appendChild(thongTin);

      dong.appendChild(trai);
      dong.appendChild(taoThe("span", "text-body-secondary", fmt(gia * soLuong)));
      ds.appendChild(dong);
    });

    var dongTong = taoThe("li", "list-group-item d-flex justify-content-between");
    dongTong.appendChild(taoThe("span", "", "Tạm tính"));
    dongTong.appendChild(taoThe("strong", "", fmt(data.subtotal)));
    ds.appendChild(dongTong);
    hop.appendChild(ds);

    var nutXem = taoThe("a", "btn btn-outline-dark w-100 mb-2", "Xem giỏ hàng");
    nutXem.href = "/GioHang";
    hop.appendChild(nutXem);

    var nutThanhToan = taoThe("a", "btn btn-primary w-100 btn-lg", "Thanh toán");
    nutThanhToan.href = "/ThanhToan";
    hop.appendChild(nutThanhToan);
  }

  function napMiniCart() {
    fetch("/GioHang/Mini", { headers: { "X-Requested-With": "XMLHttpRequest" } })
      .then(function (r) { return r.json(); })
      .then(function (data) { capNhatBadge(data.count); veMiniCart(data); })
      .catch(function () { });
  }

  /* Nạp mini giỏ khi mở offcanvas giỏ hàng */
  var offcanvasCart = document.getElementById("offcanvasCart");
  if (offcanvasCart) {
    offcanvasCart.addEventListener("show.bs.offcanvas", napMiniCart);
  }

  /* ---------- Thêm vào giỏ / yêu thích không tải lại trang ---------- */
  function capNhatWish(count) {
    document.querySelectorAll("[data-wish-count]").forEach(function (e) {
      e.textContent = count;
      e.style.display = count > 0 ? "" : "none";
    });
  }

  function capNhatMotNutYeuThich(form, dangYeu) {
    var nut = form.querySelector('button[type="submit"]');
    if (!nut) return;
    nut.title = dangYeu ? "Xóa khỏi yêu thích" : "Thêm vào yêu thích";

    if (nut.classList.contains("btn-wish") || nut.classList.contains("product-wish-btn")) {
      nut.classList.toggle("active", dangYeu);
    } else {
      nut.classList.toggle("btn-danger", dangYeu);
      nut.classList.toggle("btn-outline-danger", !dangYeu);
    }
  }

  function doiTrangThaiNutYeuThich(form, dangYeu) {
    var oId = form.querySelector('input[name="id"]');
    var maSanPham = oId ? oId.value : null;

    capNhatMotNutYeuThich(form, dangYeu);

    // Cùng một sản phẩm có thể xuất hiện ở nhiều khu vực trên trang: cập nhật tất cả
    if (maSanPham) {
      document.querySelectorAll("form").forEach(function (f) {
        if (f === form) return;
        if (!/\/sanpham\/yeuthich$/i.test((f.getAttribute("action") || "").toLowerCase())) return;
        var o = f.querySelector('input[name="id"]');
        if (o && o.value === maSanPham) capNhatMotNutYeuThich(f, dangYeu);
      });
    }

    // Đang ở trang "Danh sách yêu thích": bỏ thẻ vừa xóa khỏi danh sách
    if (!dangYeu && /\/sanpham\/yeuthich\/?$/i.test(window.location.pathname)) {
      var the = form.closest(".col") || form.closest(".product-item");
      if (the) the.remove();
      if (!document.querySelector(".product-item")) window.location.reload();
    }
  }

  document.addEventListener("submit", function (e) {
    var form = e.target;
    if (!form || form.tagName !== "FORM") return;

    var action = (form.getAttribute("action") || "").toLowerCase();
    var laGioHang = /\/giohang\/them$/.test(action);
    var laYeuThich = /\/sanpham\/yeuthich$/.test(action);
    if (!laGioHang && !laYeuThich) return;

    e.preventDefault();
    if (form.dataset.dangGui === "1") return;
    form.dataset.dangGui = "1";

    var nut = form.querySelector('button[type="submit"]');
    var nutBiKhoa = nut && nut.disabled;
    if (nut) nut.disabled = true;

    fetch(form.action, {
      method: "POST",
      body: new FormData(form),
      headers: { "X-Requested-With": "XMLHttpRequest" }
    })
      .then(function (r) {
        if (!r.ok) throw new Error("HTTP " + r.status);
        return r.json();
      })
      .then(function (data) {
        if (laGioHang) {
          toast(data.tb || (data.ok ? "Đã thêm vào giỏ hàng." : "Không thể thêm vào giỏ hàng."),
            data.ok ? "success" : "danger");
          if (typeof data.count === "number") capNhatBadge(data.count);
          napMiniCart();
        } else {
          toast(data.tb || "Đã cập nhật danh sách yêu thích.",
            data.ok ? (data.yeuThich ? "success" : "secondary") : "danger");
          if (typeof data.count === "number") capNhatWish(data.count);
          if (data.ok) doiTrangThaiNutYeuThich(form, data.yeuThich);
        }
      })
      .catch(function () {
        // Lỗi mạng/máy chủ: gửi form theo cách thường để không mất thao tác
        delete form.dataset.dangGui;
        form.submit();
      })
      .finally(function () {
        form.dataset.dangGui = "";
        if (nut) nut.disabled = nutBiKhoa;
      });
  });

  /* ---------- Nút tăng/giảm số lượng (trang giỏ hàng) ---------- */
  document.addEventListener("click", function (e) {
    var dec = e.target.closest("[data-dec]");
    var inc = e.target.closest("[data-inc]");
    var input;
    if (dec) { e.preventDefault(); input = dec.parentElement.querySelector("input"); if (input && +input.value > 1) { input.value = +input.value - 1; input.dispatchEvent(new Event("change", { bubbles: true })); } }
    if (inc) {
      e.preventDefault();
      input = inc.parentElement.querySelector("input");
      if (input) {
        var toiDa = parseInt(input.getAttribute("max"), 10);
        if (!toiDa || +input.value < toiDa) {
          input.value = +input.value + 1;
          input.dispatchEvent(new Event("change", { bubbles: true }));
        }
      }
    }

    /* Xác nhận trước khi hủy/thao tác nguy hiểm */
    var xn = e.target.closest("[data-xacnhan]");
    if (xn && !window.confirm(xn.getAttribute("data-xacnhan"))) {
      e.preventDefault();
      e.stopPropagation();
    }
  });

  /* Tự submit khi đổi số lượng trong giỏ hàng */
  document.addEventListener("change", function (e) {
    var q = e.target.closest("[data-submit-change]");
    if (q && q.form) q.form.submit();
  });

  /* Nút "Mua ngay" trên thẻ sản phẩm: lấy đúng số lượng đang chọn */
  document.addEventListener("submit", function (e) {
    var form = e.target.closest("form[data-dong-bo-so-luong]");
    if (!form) return;
    var idNguon = form.getAttribute("data-dong-bo-so-luong");
    var nguon = idNguon ? document.querySelector('input[form="' + idNguon + '"]') : null;
    var dich = form.querySelector('input[name="soLuong"]');
    if (nguon && dich) {
      var sl = parseInt(nguon.value, 10);
      if (!sl || sl < 1) sl = 1;
      dich.value = sl;
    }
  });

  /* ---------- Chọn ảnh từ máy cho form sản phẩm ---------- */
  document.addEventListener("change", function (e) {
    var input = e.target.closest("[data-tai-anh]");
    if (!input || !input.files || !input.files.length) return;

    var dich = document.getElementById(input.getAttribute("data-tai-anh"));
    if (!dich) return;

    var form = input.closest("form");
    var token = (form && form.querySelector('input[name="__RequestVerificationToken"]'))
      || document.querySelector('input[name="__RequestVerificationToken"]');
    var xemTruoc = input.parentElement.querySelector("[data-anh-xem-truoc]");
    var tep = Array.prototype.slice.call(input.files);
    input.disabled = true;
    toast("Đang tải " + tep.length + " ảnh lên...", "primary");

    (function taiTiep(i) {
      if (i >= tep.length) {
        input.disabled = false;
        input.value = "";
        toast("Đã thêm ảnh vào danh sách. Bấm Lưu hoặc Đăng tin để hoàn tất.");
        return;
      }
      var fd = new FormData();
      fd.append("tep", tep[i]);
      if (token) fd.append("__RequestVerificationToken", token.value);
      fetch("/TaiAnh/TaiLen", { method: "POST", body: fd, credentials: "same-origin" })
        .then(function (r) { return r.json(); })
        .then(function (kq) {
          if (kq && kq.ok) {
            var ds = dich.value.split(/\r?\n/).map(function (s) { return s.trim(); }).filter(Boolean);
            if (ds.indexOf(kq.url) < 0) ds.push(kq.url);
            dich.value = ds.join("\n");
            if (window.OrganicAnh) {
              window.OrganicAnh.veTatCa();
            } else if (xemTruoc) {
              var img = document.createElement("img");
              img.src = kq.url;
              img.alt = "Ảnh vừa chọn";
              img.className = "rounded border";
              img.style.cssText = "width:56px;height:56px;object-fit:cover;";
              xemTruoc.appendChild(img);
            }
          } else {
            toast((kq && kq.loi) || "Không tải được ảnh.", "danger");
          }
        })
        .catch(function () { toast("Lỗi kết nối khi tải ảnh.", "danger"); })
        .finally(function () { taiTiep(i + 1); });
    })(0);
  });

  /* ---------- Quản lý ảnh sản phẩm: xem ảnh cũ, xóa, đặt ảnh chính ---------- */
  function anhDocDanhSach(ta) {
    return ta.value.split(/\r?\n/).map(function (s) { return s.trim(); }).filter(Boolean);
  }

  function anhGhiDanhSach(ta, ds) {
    ta.value = ds.join("\n");
  }

  function anhVeKhoi(khoi) {
    var ta = document.getElementById(khoi.getAttribute("data-danh-sach-anh"));
    if (!ta) return;

    var hop = khoi.querySelector("[data-anh-hien-co]");
    var trong = khoi.querySelector("[data-anh-trong]");
    if (!hop) return;

    var ds = anhDocDanhSach(ta);
    hop.innerHTML = "";
    if (trong) trong.style.display = ds.length ? "none" : "";

    ds.forEach(function (url, i) {
      var o = document.createElement("div");
      o.className = "vi-tri-anh";
      o.style.cssText = "position:relative;width:92px;border:1px solid #dee2e6;border-radius:8px;padding:4px;background:#fff;";

      var img = document.createElement("img");
      img.src = url;
      img.alt = "Ảnh sản phẩm " + (i + 1);
      img.style.cssText = "width:82px;height:82px;object-fit:cover;border-radius:6px;display:block;";
      o.appendChild(img);

      var nutXoa = document.createElement("button");
      nutXoa.type = "button";
      nutXoa.className = "btn btn-danger";
      nutXoa.innerHTML = "&times;";
      nutXoa.title = "Xóa ảnh này";
      nutXoa.style.cssText = "position:absolute;top:-8px;right:-8px;width:24px;height:24px;padding:0;line-height:1;border-radius:50%;font-size:14px;";
      nutXoa.addEventListener("click", function () {
        anhGhiDanhSach(ta, anhDocDanhSach(ta).filter(function (u) { return u !== url; }));
        anhVeKhoi(khoi);
      });
      o.appendChild(nutXoa);

      var nhan = document.createElement("div");
      nhan.className = "text-center small mt-1";
      if (i === 0) {
        nhan.innerHTML = '<span class="badge bg-success">Ảnh chính</span>';
      } else {
        var nutChinh = document.createElement("button");
        nutChinh.type = "button";
        nutChinh.className = "btn btn-link btn-sm p-0 small text-decoration-none";
        nutChinh.textContent = "Đặt ảnh chính";
        nutChinh.addEventListener("click", function () {
          var dsMoi = anhDocDanhSach(ta).filter(function (u) { return u !== url; });
          dsMoi.unshift(url);
          anhGhiDanhSach(ta, dsMoi);
          anhVeKhoi(khoi);
        });
        nhan.appendChild(nutChinh);
      }
      o.appendChild(nhan);
      hop.appendChild(o);
    });
  }

  function anhVeTatCa() {
    Array.prototype.forEach.call(document.querySelectorAll("[data-quan-ly-anh]"), anhVeKhoi);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", anhVeTatCa);
  } else {
    anhVeTatCa();
  }

  document.addEventListener("input", function (e) {
    var ta = e.target;
    if (!ta || !ta.id) return;
    var khoi = document.querySelector('[data-quan-ly-anh][data-danh-sach-anh="' + ta.id + '"]');
    if (khoi) anhVeKhoi(khoi);
  });

  window.OrganicAnh = { veTatCa: anhVeTatCa };

  /* ---------- In một vùng: hóa đơn / phiếu nhập / phiếu giao nhận ---------- */
  function inVung(id) {
    var goc = document.getElementById(id);
    if (!goc) {
      window.print();
      return;
    }

    // Sao chép ra ngoài modal để khi in không bị giới hạn chiều cao / cuộn của hộp thoại
    var banSao = goc.cloneNode(true);
    var khungIn = document.createElement("div");
    khungIn.id = "khungInTam";
    khungIn.appendChild(banSao);
    document.body.appendChild(khungIn);

    var hienCu = goc.style.display;
    goc.style.display = "none";
    document.body.setAttribute("data-in-vung", id);

    var daDon = false;
    function donDep() {
      if (daDon) return;
      daDon = true;
      goc.style.display = hienCu;
      if (khungIn.parentNode) khungIn.parentNode.removeChild(khungIn);
      document.body.removeAttribute("data-in-vung");
      window.removeEventListener("afterprint", donDep);
    }
    window.addEventListener("afterprint", donDep);
    window.print();
    setTimeout(donDep, 1000);
  }
  window.inVung = inVung;

  /* ---------- Form đăng ký nhận tin (demo) ---------- */
  window.OrganicSite = {
    dangKyNhanTin: function (form) {
      toast("Cảm ơn bạn đã đăng ký nhận tin!");
      form.reset();
      return false;
    },
    toast: toast,
    tien: fmt
  };
})();
