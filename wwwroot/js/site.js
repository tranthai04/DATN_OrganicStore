/* Organic — mã JavaScript dùng chung của website */
(function () {
  "use strict";

  /* ---------- Thông báo nổi (toast) ---------- */
  function toast(msg, type) {
    var box = document.getElementById("toast-box");
    if (!box) return;
    var d = document.createElement("div");
    d.className = "toast align-items-center text-bg-" + (type || "success") + " border-0";
    d.setAttribute("role", "alert");
    d.innerHTML = '<div class="d-flex"><div class="toast-body">' + msg +
      '</div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button></div>';
    box.appendChild(d);
    if (window.bootstrap) {
      var t = new bootstrap.Toast(d, { delay: 2600 });
      t.show();
      d.addEventListener("hidden.bs.toast", function () { d.remove(); });
    }
  }

  function fmt(n) { return new Intl.NumberFormat("vi-VN").format(Math.round(n)) + "₫"; }

  /* ---------- Cập nhật số lượng trên biểu tượng giỏ hàng ---------- */
  function capNhatBadge(count) {
    document.querySelectorAll("[data-cart-count]").forEach(function (e) {
      e.textContent = count;
      e.style.display = count > 0 ? "" : "none";
    });
  }

  /* ---------- Mini giỏ hàng trong offcanvas ---------- */
  function veMiniCart(data) {
    var el = document.getElementById("mini-cart");
    if (!el) return;
    if (!data.items || !data.items.length) {
      el.innerHTML = '<h4 class="mb-3 text-primary">Giỏ hàng</h4><p class="text-muted">' +
        (el.getAttribute("data-empty") || "Giỏ hàng trống.") + '</p>' +
        '<a href="/GioHang" class="btn btn-primary w-100">Tiếp tục mua sắm</a>';
      return;
    }
    var rows = data.items.map(function (i) {
      return '<li class="list-group-item d-flex justify-content-between lh-sm gap-2"><div class="d-flex gap-2 align-items-center">' +
        '<img src="' + i.img + '" style="width:44px;height:44px;object-fit:contain" alt="">' +
        '<div><h6 class="my-0 small">' + i.name + '</h6><small class="text-body-secondary">' + i.qty + ' × ' + fmt(i.price) + '</small></div></div>' +
        '<span class="text-body-secondary">' + fmt(i.price * i.qty) + '</span></li>';
    }).join("");
    el.innerHTML = '<h4 class="d-flex justify-content-between align-items-center mb-3"><span class="text-primary">Giỏ hàng</span>' +
      '<span class="badge bg-primary rounded-pill">' + data.count + '</span></h4>' +
      '<ul class="list-group mb-3">' + rows +
      '<li class="list-group-item d-flex justify-content-between"><span>Tạm tính</span><strong>' + fmt(data.subtotal) + '</strong></li></ul>' +
      '<a href="/GioHang" class="btn btn-outline-dark w-100 mb-2">Xem giỏ hàng</a>' +
      '<a href="/ThanhToan" class="btn btn-primary w-100 btn-lg">Thanh toán</a>';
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

  /* ---------- Nút tăng/giảm số lượng (trang giỏ hàng) ---------- */
  document.addEventListener("click", function (e) {
    var dec = e.target.closest("[data-dec]");
    var inc = e.target.closest("[data-inc]");
    var input;
    if (dec) { e.preventDefault(); input = dec.parentElement.querySelector("input"); if (input && +input.value > 1) { input.value = +input.value - 1; input.dispatchEvent(new Event("change", { bubbles: true })); } }
    if (inc) { e.preventDefault(); input = inc.parentElement.querySelector("input"); if (input) { input.value = +input.value + 1; input.dispatchEvent(new Event("change", { bubbles: true })); } }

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

  /* ---------- Form đăng ký nhận tin (demo) ---------- */
  window.OrganicSite = {
    dangKyNhanTin: function (form) {
      toast("Cảm ơn bạn đã đăng ký nhận tin!");
      form.reset();
      return false;
    },
    toast: toast
  };
})();
