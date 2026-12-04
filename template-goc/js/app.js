/* Logic dùng chung: giỏ hàng, yêu thích, tài khoản, header/footer. Dữ liệu lưu localStorage. */
(function () {
  var KEY = { cart: "organic_cart", wish: "organic_wish", user: "organic_user", users: "organic_users", orders: "organic_orders", coupon: "organic_coupon", last: "organic_last_order" };
  var SHIP_FEE = 25000, FREE_SHIP_FROM = 300000;

  function get(k, d) { try { var v = JSON.parse(localStorage.getItem(k)); return v === null || v === undefined ? d : v; } catch (e) { return d; } }
  function set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) {} }
  function fmt(n) { return new Intl.NumberFormat("vi-VN").format(Math.round(n)) + "₫"; }
  function byId(id) { return window.PRODUCTS.find(function (p) { return p.id === Number(id); }); }
  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]; }); }
  function catName(id) { var c = window.CATEGORIES.find(function (x) { return x.id === id; }); return c ? c.name : ""; }
  function qs(name) { return new URLSearchParams(location.search).get(name); }

  /* ---------- Giỏ hàng ---------- */
  var Cart = {
    items: function () { return get(KEY.cart, []).filter(function (i) { return byId(i.id); }); },
    save: function (items) { set(KEY.cart, items); refreshUI(); },
    add: function (id, qty) {
      var items = this.items(); id = Number(id); qty = Math.max(1, Number(qty) || 1);
      var it = items.find(function (i) { return i.id === id; });
      if (it) it.qty += qty; else items.push({ id: id, qty: qty });
      this.save(items);
    },
    setQty: function (id, qty) {
      var items = this.items(); id = Number(id);
      items.forEach(function (i) { if (i.id === id) i.qty = Math.max(1, Number(qty) || 1); });
      this.save(items);
    },
    remove: function (id) { this.save(this.items().filter(function (i) { return i.id !== Number(id); })); },
    clear: function () { this.save([]); localStorage.removeItem(KEY.coupon); },
    count: function () { return this.items().reduce(function (s, i) { return s + i.qty; }, 0); },
    subtotal: function () { return this.items().reduce(function (s, i) { return s + byId(i.id).price * i.qty; }, 0); },
    coupon: function () { var c = get(KEY.coupon, null); return c && window.COUPONS[c] ? c : null; },
    applyCoupon: function (code) {
      code = String(code || "").trim().toUpperCase();
      if (!window.COUPONS[code]) return false;
      set(KEY.coupon, code); refreshUI(); return true;
    },
    removeCoupon: function () { localStorage.removeItem(KEY.coupon); refreshUI(); },
    totals: function () {
      var sub = this.subtotal(), code = this.coupon(), c = code ? window.COUPONS[code] : null, discount = 0;
      var ship = (sub === 0 || sub >= FREE_SHIP_FROM) ? 0 : SHIP_FEE;
      if (c) {
        if (c.type === "percent") discount = sub * c.value / 100;
        if (c.type === "fixed") discount = Math.min(c.value, sub);
        if (c.type === "ship") ship = 0;
      }
      return { subtotal: sub, discount: discount, shipping: ship, total: Math.max(0, sub - discount + ship), code: code };
    }
  };

  /* ---------- Yêu thích ---------- */
  var Wish = {
    list: function () { return get(KEY.wish, []); },
    has: function (id) { return this.list().indexOf(Number(id)) > -1; },
    toggle: function (id) {
      id = Number(id); var l = this.list(), i = l.indexOf(id);
      if (i > -1) l.splice(i, 1); else l.push(id);
      set(KEY.wish, l); refreshUI(); return i === -1;
    }
  };

  /* ---------- Tài khoản (demo, lưu trên trình duyệt) ---------- */
  var Auth = {
    user: function () { return get(KEY.user, null); },
    register: function (name, email, pass) {
      var users = get(KEY.users, []); email = email.toLowerCase();
      if (users.some(function (u) { return u.email === email; })) return { ok: false, msg: "Email này đã được đăng ký." };
      var u = { name: name, email: email, pass: pass, phone: "", address: "" };
      users.push(u); set(KEY.users, users); set(KEY.user, { name: name, email: email }); return { ok: true };
    },
    login: function (email, pass) {
      var u = get(KEY.users, []).find(function (x) { return x.email === email.toLowerCase() && x.pass === pass; });
      if (!u) return { ok: false, msg: "Email hoặc mật khẩu không đúng." };
      set(KEY.user, { name: u.name, email: u.email }); return { ok: true };
    },
    logout: function () { localStorage.removeItem(KEY.user); }
  };

  /* ---------- Đơn hàng ---------- */
  var Orders = {
    list: function () { return get(KEY.orders, []); },
    create: function (info) {
      var t = Cart.totals();
      var order = {
        id: "OG" + Date.now().toString().slice(-8),
        date: new Date().toLocaleString("vi-VN"),
        email: (Auth.user() || {}).email || info.email,
        info: info,
        items: Cart.items().map(function (i) { var p = byId(i.id); return { id: p.id, name: p.name, price: p.price, qty: i.qty, img: p.img }; }),
        totals: t, status: "Đang xử lý"
      };
      var all = this.list(); all.unshift(order); set(KEY.orders, all); set(KEY.last, order);
      Cart.clear(); return order;
    },
    last: function () { return get(KEY.last, null); }
  };

  /* ---------- Giao diện dùng chung ---------- */
  function stars(r) {
    var h = "", full = Math.floor(r), half = r - full >= 0.5;
    for (var i = 0; i < full; i++) h += '<svg width="18" height="18" class="text-warning"><use xlink:href="#star-full"></use></svg>';
    if (half) h += '<svg width="18" height="18" class="text-warning"><use xlink:href="#star-half"></use></svg>';
    return h;
  }

  function card(p, mode) {
    var off = Math.round((1 - p.price / p.old) * 100);
    var wished = Wish.has(p.id) ? " active" : "";
    var inner =
      '<figure><a href="product.html?id=' + p.id + '" title="' + esc(p.name) + '"><img src="' + p.img + '" alt="' + esc(p.name) + '" class="tab-image"></a></figure>' +
      '<div class="d-flex flex-column text-center">' +
      '<h3 class="fs-6 fw-normal"><a href="product.html?id=' + p.id + '" class="text-decoration-none text-dark">' + esc(p.name) + '</a></h3>' +
      '<div><span class="rating">' + stars(p.rating) + '</span> <span>(' + p.reviews + ')</span></div>' +
      '<div class="d-flex justify-content-center align-items-center gap-2"><del>' + fmt(p.old) + '</del><span class="text-dark fw-semibold">' + fmt(p.price) + '</span>' +
      '<span class="badge border border-dark-subtle rounded-0 fw-normal px-1 fs-7 lh-1 text-body-tertiary">-' + off + '%</span></div>' +
      '<div class="button-area p-3 pt-0"><div class="row g-1 mt-2">' +
      '<div class="col-3"><input type="number" min="1" class="form-control border-dark-subtle input-number quantity" value="1"></div>' +
      '<div class="col-7"><a href="#" data-add="' + p.id + '" class="btn btn-primary rounded-1 p-2 fs-7 btn-cart"><svg width="18" height="18"><use xlink:href="#cart"></use></svg> Thêm vào giỏ</a></div>' +
      '<div class="col-2"><a href="#" data-wish="' + p.id + '" class="btn btn-outline-dark rounded-1 p-2 fs-6 btn-wish' + wished + '" title="Yêu thích"><svg width="18" height="18"><use xlink:href="#heart"></use></svg></a></div>' +
      '</div></div></div>';
    if (mode === "slide") return '<div class="product-item swiper-slide">' + inner + '</div>';
    return '<div class="col"><div class="product-item">' + inner + '</div></div>';
  }

  var SPRITE = '<svg xmlns="http://www.w3.org/2000/svg" style="display:none"><defs>' +
    '<symbol id="menu" viewBox="0 0 24 24"><path fill="currentColor" d="M2 6a1 1 0 0 1 1-1h18a1 1 0 1 1 0 2H3a1 1 0 0 1-1-1m0 6.032a1 1 0 0 1 1-1h18a1 1 0 1 1 0 2H3a1 1 0 0 1-1-1m1 5.033a1 1 0 1 0 0 2h18a1 1 0 0 0 0-2z"/></symbol>' +
    '<symbol id="search" viewBox="0 0 24 24"><path fill="currentColor" d="M21.71 20.29L18 16.61A9 9 0 1 0 16.61 18l3.68 3.68a1 1 0 0 0 1.42 0a1 1 0 0 0 0-1.39ZM11 18a7 7 0 1 1 7-7a7 7 0 0 1-7 7Z"/></symbol>' +
    '<symbol id="heart" viewBox="0 0 24 24"><path fill="currentColor" d="M20.16 4.61A6.27 6.27 0 0 0 12 4a6.27 6.27 0 0 0-8.16 9.48l7.45 7.45a1 1 0 0 0 1.42 0l7.45-7.45a6.27 6.27 0 0 0 0-8.87Zm-1.41 7.46L12 18.81l-6.75-6.74a4.28 4.28 0 0 1 3-7.3a4.25 4.25 0 0 1 3 1.25a1 1 0 0 0 1.42 0a4.27 4.27 0 0 1 6 6.05Z"/></symbol>' +
    '<symbol id="cart" viewBox="0 0 24 24"><path fill="currentColor" d="M8.5 19a1.5 1.5 0 1 0 1.5 1.5A1.5 1.5 0 0 0 8.5 19ZM19 16H7a1 1 0 0 1 0-2h8.491a3.013 3.013 0 0 0 2.885-2.176l1.585-5.55A1 1 0 0 0 19 5H6.74a3.007 3.007 0 0 0-2.82-2H3a1 1 0 0 0 0 2h.921a1.005 1.005 0 0 1 .962.725l.155.545v.005l1.641 5.742A3 3 0 0 0 7 18h12a1 1 0 0 0 0-2Zm-1.326-9l-1.22 4.274a1.005 1.005 0 0 1-.963.726H8.754l-.255-.892L7.326 7ZM16.5 19a1.5 1.5 0 1 0 1.5 1.5a1.5 1.5 0 0 0-1.5-1.5Z"/></symbol>' +
    '<symbol id="trash" viewBox="0 0 24 24"><path fill="currentColor" d="M10 18a1 1 0 0 0 1-1v-6a1 1 0 0 0-2 0v6a1 1 0 0 0 1 1ZM20 6h-4V5a3 3 0 0 0-3-3h-2a3 3 0 0 0-3 3v1H4a1 1 0 0 0 0 2h1v11a3 3 0 0 0 3 3h8a3 3 0 0 0 3-3V8h1a1 1 0 0 0 0-2ZM10 5a1 1 0 0 1 1-1h2a1 1 0 0 1 1 1v1h-4Zm7 14a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1V8h10Zm-3-1a1 1 0 0 0 1-1v-6a1 1 0 0 0-2 0v6a1 1 0 0 0 1 1Z"/></symbol>' +
    '<symbol id="calendar" viewBox="0 0 24 24"><path fill="currentColor" d="M19 4h-2V3a1 1 0 0 0-2 0v1H9V3a1 1 0 0 0-2 0v1H5a3 3 0 0 0-3 3v12a3 3 0 0 0 3 3h14a3 3 0 0 0 3-3V7a3 3 0 0 0-3-3Zm1 15a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1v-7h16Zm0-9H4V7a1 1 0 0 1 1-1h2v1a1 1 0 0 0 2 0V6h6v1a1 1 0 0 0 2 0V6h2a1 1 0 0 1 1 1Z"/></symbol>' +
    '<symbol id="category" viewBox="0 0 24 24"><path fill="currentColor" d="M19 5.5h-6.28l-.32-1a3 3 0 0 0-2.84-2H5a3 3 0 0 0-3 3v13a3 3 0 0 0 3 3h14a3 3 0 0 0 3-3v-10a3 3 0 0 0-3-3Zm1 13a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1v-13a1 1 0 0 1 1-1h4.56a1 1 0 0 1 .95.68l.54 1.64a1 1 0 0 0 .95.68h7a1 1 0 0 1 1 1Z"/></symbol>' +
    '<symbol id="check" viewBox="0 0 24 24"><path fill="currentColor" d="M18.71 7.21a1 1 0 0 0-1.42 0l-7.45 7.46l-3.13-3.14A1 1 0 1 0 5.29 13l3.84 3.84a1 1 0 0 0 1.42 0l8.16-8.16a1 1 0 0 0 0-1.47Z"/></symbol>' +
    '<symbol id="star-full" viewBox="0 0 24 24"><path fill="currentColor" d="m3.1 11.3l3.6 3.3l-1 4.6c-.1.6.1 1.2.6 1.5c.2.2.5.3.8.3c.2 0 .4 0 .6-.1c0 0 .1 0 .1-.1l4.1-2.3l4.1 2.3s.1 0 .1.1c.5.2 1.1.2 1.5-.1c.5-.3.7-.9.6-1.5l-1-4.6c.4-.3 1-.9 1.6-1.5l1.9-1.7l.1-.1c.4-.4.5-1 .3-1.5s-.6-.9-1.2-1h-.1l-4.7-.5l-1.9-4.3s0-.1-.1-.1c-.1-.7-.6-1-1.1-1c-.5 0-1 .3-1.3.8c0 0 0 .1-.1.1L8.7 8.2L4 8.7h-.1c-.5.1-1 .5-1.2 1c-.1.6 0 1.2.4 1.6"/></symbol>' +
    '<symbol id="star-half" viewBox="0 0 24 24"><path fill="currentColor" d="m3.1 11.3l3.6 3.3l-1 4.6c-.1.6.1 1.2.6 1.5c.2.2.5.3.8.3c.2 0 .4 0 .6-.1c0 0 .1 0 .1-.1l4.1-2.3l4.1 2.3s.1 0 .1.1c.5.2 1.1.2 1.5-.1c.5-.3.7-.9.6-1.5l-1-4.6c.4-.3 1-.9 1.6-1.5l1.9-1.7l.1-.1c.4-.4.5-1 .3-1.5s-.6-.9-1.2-1h-.1l-4.7-.5l-1.9-4.3s0-.1-.1-.1c-.1-.7-.6-1-1.1-1c-.5 0-1 .3-1.3.8c0 0 0 .1-.1.1L8.7 8.2L4 8.7h-.1c-.5.1-1 .5-1.2 1c-.1.6 0 1.2.4 1.6m8.9 5V5.8l1.7 3.8c.1.3.5.5.8.6l4.2.5l-3.1 2.8c-.3.2-.4.6-.3 1c0 .2.5 2.2.8 4.1l-3.6-2.1c-.2-.2-.3-.2-.5-.2"/></symbol>' +
    '<symbol id="user" viewBox="0 0 24 24"><g fill="none" stroke="currentColor" stroke-width="1.5"><circle cx="12" cy="9" r="3"/><circle cx="12" cy="12" r="10"/><path stroke-linecap="round" d="M17.97 20c-.16-2.892-1.045-5-5.97-5s-5.81 2.108-5.97 5"/></g></symbol>' +
    '<symbol id="wishlist" viewBox="0 0 24 24"><g fill="none" stroke="currentColor" stroke-width="1.5"><path d="M21 16.09v-4.992c0-4.29 0-6.433-1.318-7.766C18.364 2 16.242 2 12 2C7.757 2 5.636 2 4.318 3.332C3 4.665 3 6.81 3 11.098v4.993c0 3.096 0 4.645.734 5.321c.35.323.792.526 1.263.58c.987.113 2.14-.907 4.445-2.946c1.02-.901 1.529-1.352 2.118-1.47c.29-.06.59-.06.88 0c.59.118 1.099.569 2.118 1.47c2.305 2.039 3.458 3.059 4.445 2.945c.47-.053.913-.256 1.263-.579c.734-.676.734-2.224.734-5.321Z"/><path stroke-linecap="round" d="M15 6H9"/></g></symbol>' +
    '<symbol id="shopping-bag" viewBox="0 0 24 24"><g fill="none" stroke="currentColor" stroke-width="1.5"><path d="M3.864 16.455c-.858-3.432-1.287-5.147-.386-6.301C4.378 9 6.148 9 9.685 9h4.63c3.538 0 5.306 0 6.207 1.154c.901 1.153.472 2.87-.386 6.301c-.546 2.183-.818 3.274-1.632 3.91c-.814.635-1.939.635-4.189.635h-4.63c-2.25 0-3.375 0-4.189-.635c-.814-.636-1.087-1.727-1.632-3.91Z"/><path d="m19.5 9.5l-.71-2.605c-.274-1.005-.411-1.507-.692-1.886A2.5 2.5 0 0 0 17 4.172C16.56 4 16.04 4 15 4M4.5 9.5l.71-2.605c.274-1.005.411-1.507.692-1.886A2.5 2.5 0 0 1 7 4.172C7.44 4 7.96 4 9 4"/><path d="M9 4a1 1 0 0 1 1-1h4a1 1 0 1 1 0 2h-4a1 1 0 0 1-1-1Z"/><path stroke-linecap="round" stroke-linejoin="round" d="M8 13v4m8-4v4m-4-4v4"/></g></symbol>' +
    '<symbol id="facebook" viewBox="0 0 24 24"><path fill="currentColor" d="M15.12 5.32H17V2.14A26.11 26.11 0 0 0 14.26 2c-2.72 0-4.58 1.66-4.58 4.7v2.62H6.61v3.56h3.07V22h3.68v-9.12h3.06l.46-3.56h-3.52V7.05c0-1.05.28-1.73 1.76-1.73Z"/></symbol>' +
    '<symbol id="youtube" viewBox="0 0 24 24"><path fill="currentColor" d="M23 9.71a8.5 8.5 0 0 0-.91-4.13a2.92 2.92 0 0 0-1.72-1A78.36 78.36 0 0 0 12 4.27a78.45 78.45 0 0 0-8.34.3a2.87 2.87 0 0 0-1.46.74c-.9.83-1 2.25-1.1 3.45a48.29 48.29 0 0 0 0 6.48a9.55 9.55 0 0 0 .3 2a3.14 3.14 0 0 0 .71 1.36a2.86 2.86 0 0 0 1.49.78a45.18 45.18 0 0 0 6.5.33c3.5.05 6.57 0 10.2-.28a2.88 2.88 0 0 0 1.53-.78a2.49 2.49 0 0 0 .61-1a10.58 10.58 0 0 0 .52-3.4c.04-.56.04-3.94.04-4.54ZM9.74 14.85V8.66l5.92 3.11c-1.66.92-3.85 1.96-5.92 3.08Z"/></symbol>' +
    '<symbol id="instagram" viewBox="0 0 24 24"><path fill="currentColor" d="M17.34 5.46a1.2 1.2 0 1 0 1.2 1.2a1.2 1.2 0 0 0-1.2-1.2Zm4.6 2.42a7.59 7.59 0 0 0-.46-2.43a4.94 4.94 0 0 0-1.16-1.77a4.7 4.7 0 0 0-1.77-1.15a7.3 7.3 0 0 0-2.43-.47C15.06 2 14.72 2 12 2s-3.06 0-4.12.06a7.3 7.3 0 0 0-2.43.47a4.78 4.78 0 0 0-1.77 1.15a4.7 4.7 0 0 0-1.15 1.77a7.3 7.3 0 0 0-.47 2.43C2 8.94 2 9.28 2 12s0 3.06.06 4.12a7.3 7.3 0 0 0 .47 2.43a4.7 4.7 0 0 0 1.15 1.77a4.78 4.78 0 0 0 1.77 1.15a7.3 7.3 0 0 0 2.43.47C8.94 22 9.28 22 12 22s3.06 0 4.12-.06a7.3 7.3 0 0 0 2.43-.47a4.7 4.7 0 0 0 1.77-1.15a4.85 4.85 0 0 0 1.16-1.77a7.59 7.59 0 0 0 .46-2.43c0-1.06.06-1.4.06-4.12s0-3.06-.06-4.12ZM12 6.87A5.13 5.13 0 1 0 17.14 12A5.12 5.12 0 0 0 12 6.87Zm0 8.46A3.33 3.33 0 1 1 15.33 12A3.33 3.33 0 0 1 12 15.33Z"/></symbol>' +
    '<symbol id="delivery" viewBox="0 0 32 32"><path fill="currentColor" d="m29.92 16.61l-3-7A1 1 0 0 0 26 9h-3V7a1 1 0 0 0-1-1H3a1 1 0 0 0-1 1v17a1 1 0 0 0 1 1h2.14a4 4 0 0 0 7.72 0h6.28a4 4 0 0 0 7.72 0H29a1 1 0 0 0 1-1v-7a1 1 0 0 0-.08-.39M23 11h2.34l2.14 5H23ZM9 26a2 2 0 1 1 2-2a2 2 0 0 1-2 2m10.14-3h-6.28a4 4 0 0 0-7.72 0H4V8h17v12.56A4 4 0 0 0 19.14 23M23 26a2 2 0 1 1 2-2a2 2 0 0 1-2 2m5-3h-1.14A4 4 0 0 0 23 20v-2h5Z"/></symbol>' +
    '<symbol id="organic" viewBox="0 0 24 24"><path fill="currentColor" d="M0 2.84c1.402 2.71 1.445 5.241 2.977 10.4c1.855 5.341 8.703 5.701 9.21 5.711c.46.726 1.513 1.704 3.926 2.21l.268-1.272c-2.082-.436-2.844-1.239-3.106-1.68l-.005.006c.087-.484 1.523-5.377-1.323-9.352C7.182 3.583 0 2.84 0 2.84m24 .84c-3.898.611-4.293-.92-11.473 3.093a11.879 11.879 0 0 1 2.625 10.05c3.723-1.486 5.166-3.976 5.606-6.466c0 0 1.27-4.716 3.242-6.677M12.527 6.773l-.002-.002v.004zM2.643 5.22s5.422 1.426 8.543 11.543c-2.945-.889-4.203-3.796-4.63-5.168h.006a15.863 15.863 0 0 0-3.92-6.375z"/></symbol>' +
    '<symbol id="fresh" viewBox="0 0 24 24"><path fill="currentColor" d="M20 9a1 1 0 0 1 1 1v1a8 8 0 0 1-8 8H9.414l.793.793a1 1 0 0 1-1.414 1.414l-2.496-2.496a.997.997 0 0 1-.287-.567L6 17.991a.996.996 0 0 1 .237-.638l.056-.06l2.5-2.5a1 1 0 0 1 1.414 1.414L9.414 17H13a6 6 0 0 0 6-6v-1a1 1 0 0 1 1-1m-4.793-6.207l2.5 2.5a1 1 0 0 1 0 1.414l-2.5 2.5a1 1 0 1 1-1.414-1.414L14.586 7H11a6 6 0 0 0-6 6v1a1 1 0 1 1-2 0v-1a8 8 0 0 1 8-8h3.586l-.793-.793a1 1 0 0 1 1.414-1.414"/></symbol>' +
    '<symbol id="package" viewBox="0 0 48 48"><g fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="m24 13.264l7.288 4.21L24 21.681l-7.288-4.209Z"/><path d="M16.712 17.473v8.418L24 30.101l7.288-4.21v-8.418M24 30.1v-8.418"/><path d="M40.905 21.405a16.905 16.905 0 1 0-23.389 15.611L24 43.5l6.484-6.484a16.906 16.906 0 0 0 10.42-15.611"/></g></symbol>' +
    '<symbol id="quality" viewBox="0 0 48 48"><g fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="m30.59 13.45l4.77 2.94L24 34.68l-10.33-7l3.11-4.6l5.52 3.71l8.26-13.38Z"/><path d="M24 4.5s-11.26 2-15.25 2v20a11.16 11.16 0 0 0 .8 4.1a15 15 0 0 0 2 3.61a22 22 0 0 0 2.81 3.07a34.47 34.47 0 0 0 3 2.48a34 34 0 0 0 2.89 1.86c1 .59 1.71 1 2.13 1.19l1 .49a1.44 1.44 0 0 0 1.24 0l1-.49c.42-.2 1.13-.6 2.13-1.19a34 34 0 0 0 2.89-1.86a34.47 34.47 0 0 0 3-2.48a22 22 0 0 0 2.81-3.07a15 15 0 0 0 2-3.61a11.16 11.16 0 0 0 .8-4.1v-20c-3.99.03-15.25-2-15.25-2"/></g></symbol>' +
    '<symbol id="savings" viewBox="0 0 48 48"><g fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><circle cx="24" cy="24" r="21.5"/><path d="M12.5 23.684a3.298 3.298 0 0 1 5.63-2.332l3.212 3.212h0l8.53-8.53a3.298 3.298 0 0 1 5.628 2.333h0c0 .875-.348 1.714-.966 2.333L22.983 32.25a2.321 2.321 0 0 1-3.283 0l-6.234-6.233a3.298 3.298 0 0 1-.966-2.333"/></g></symbol>' +
    '</defs></svg>';

  function header() {
    var u = Auth.user();
    var path = (location.pathname.split("/").pop() || "index.html");
    function nav(href, label, extra) {
      var active = path === href || (extra && extra.indexOf(path) > -1) ? " active" : "";
      return '<li class="nav-item' + active + '"><a href="' + href + '" class="nav-link">' + label + '</a></li>';
    }
    var cats = window.CATEGORIES.map(function (c) {
      return '<li class="nav-item border-dashed"><a href="shop.html?cat=' + c.id + '" class="nav-link d-flex align-items-center gap-3 text-dark p-2"><span>' + c.name + '</span></a></li>';
    }).join("");
    return '' +
      '<div class="offcanvas offcanvas-start" tabindex="-1" id="offcanvasNavbar">' +
      '<div class="offcanvas-header justify-content-between"><h4 class="fw-normal text-uppercase fs-6">Danh mục</h4><button type="button" class="btn-close" data-bs-dismiss="offcanvas" aria-label="Đóng"></button></div>' +
      '<div class="offcanvas-body"><ul class="navbar-nav menu-list list-unstyled d-flex gap-md-3 mb-0">' +
      '<li class="nav-item border-dashed"><a href="shop.html" class="nav-link text-dark p-2 fw-bold">Tất cả sản phẩm</a></li>' + cats + '</ul></div></div>' +
      '<div class="offcanvas offcanvas-end" data-bs-scroll="true" tabindex="-1" id="offcanvasCart">' +
      '<div class="offcanvas-header justify-content-center"><button type="button" class="btn-close" data-bs-dismiss="offcanvas" aria-label="Đóng"></button></div>' +
      '<div class="offcanvas-body"><div id="mini-cart"></div></div></div>' +
      '<header><div class="container-fluid"><div class="row py-3 border-bottom">' +
      '<div class="col-sm-4 col-lg-2 text-center text-sm-start d-flex gap-3 justify-content-center justify-content-md-start">' +
      '<div class="d-flex align-items-center my-3 my-sm-0"><a href="index.html"><img src="images/logo.svg" alt="Organic" class="img-fluid"></a></div>' +
      '<button class="navbar-toggler" type="button" data-bs-toggle="offcanvas" data-bs-target="#offcanvasNavbar" aria-controls="offcanvasNavbar" aria-label="Danh mục"><svg width="24" height="24"><use xlink:href="#menu"></use></svg></button></div>' +
      '<div class="col-sm-6 offset-sm-2 offset-md-0 col-lg-4"><form id="search-form" action="shop.html" method="get" class="search-bar row bg-light p-2 rounded-4 mx-0">' +
      '<div class="col-11"><input type="text" name="q" class="form-control border-0 bg-transparent" placeholder="Tìm trong hơn 20.000 sản phẩm" value="' + esc(qs("q") || "") + '"></div>' +
      '<div class="col-1 p-0"><button type="submit" class="btn p-0 border-0" aria-label="Tìm kiếm"><svg width="24" height="24"><use xlink:href="#search"></use></svg></button></div></form></div>' +
      '<div class="col-lg-4"><ul class="navbar-nav list-unstyled d-flex flex-row gap-3 gap-lg-5 justify-content-center flex-wrap align-items-center mb-0 fw-bold text-uppercase text-dark">' +
      nav("index.html", "Trang chủ") + nav("shop.html", "Cửa hàng", ["product.html"]) + nav("about.html", "Giới thiệu") + nav("blog.html", "Blog", ["blog-single.html"]) + nav("contact.html", "Liên hệ") +
      '</ul></div>' +
      '<div class="col-sm-8 col-lg-2 d-flex gap-5 align-items-center justify-content-center justify-content-sm-end"><ul class="d-flex justify-content-end list-unstyled m-0 align-items-center">' +
      '<li><a href="account.html" class="p-2 mx-1 d-flex align-items-center gap-1 text-dark text-decoration-none" title="Tài khoản"><svg width="24" height="24"><use xlink:href="#user"></use></svg>' + (u ? '<small class="d-none d-xl-inline">' + esc(u.name.split(" ").pop()) + '</small>' : '') + '</a></li>' +
      '<li class="position-relative"><a href="wishlist.html" class="p-2 mx-1" title="Yêu thích"><svg width="24" height="24"><use xlink:href="#wishlist"></use></svg></a><span class="badge rounded-pill bg-danger count-badge" data-wish-count>0</span></li>' +
      '<li class="position-relative"><a href="#" class="p-2 mx-1" data-bs-toggle="offcanvas" data-bs-target="#offcanvasCart" aria-controls="offcanvasCart" title="Giỏ hàng"><svg width="24" height="24"><use xlink:href="#shopping-bag"></use></svg></a><span class="badge rounded-pill bg-primary count-badge" data-cart-count>0</span></li>' +
      '</ul></div></div></div></header>';
  }

  function footer() {
    return '<footer class="py-5"><div class="container-lg"><div class="row">' +
      '<div class="col-lg-3 col-md-6 col-sm-6"><div class="footer-menu"><img src="images/logo.svg" width="240" height="70" alt="Organic">' +
      '<p class="mt-3 small">Thực phẩm sạch, hữu cơ - tươi ngon từ nông trại đến bàn ăn của bạn.</p>' +
      '<div class="social-links mt-3"><ul class="d-flex list-unstyled gap-2">' +
      '<li><a href="#" class="btn btn-outline-light"><svg width="16" height="16"><use xlink:href="#facebook"></use></svg></a></li>' +
      '<li><a href="#" class="btn btn-outline-light"><svg width="16" height="16"><use xlink:href="#youtube"></use></svg></a></li>' +
      '<li><a href="#" class="btn btn-outline-light"><svg width="16" height="16"><use xlink:href="#instagram"></use></svg></a></li></ul></div></div></div>' +
      '<div class="col-md-2 col-sm-6"><div class="footer-menu"><h5 class="widget-title">Organic</h5><ul class="menu-list list-unstyled">' +
      '<li class="menu-item"><a href="about.html" class="nav-link">Về chúng tôi</a></li><li class="menu-item"><a href="blog.html" class="nav-link">Blog</a></li><li class="menu-item"><a href="contact.html" class="nav-link">Liên hệ</a></li></ul></div></div>' +
      '<div class="col-md-2 col-sm-6"><div class="footer-menu"><h5 class="widget-title">Liên kết nhanh</h5><ul class="menu-list list-unstyled">' +
      '<li class="menu-item"><a href="shop.html" class="nav-link">Cửa hàng</a></li><li class="menu-item"><a href="cart.html" class="nav-link">Giỏ hàng</a></li><li class="menu-item"><a href="wishlist.html" class="nav-link">Yêu thích</a></li><li class="menu-item"><a href="account.html" class="nav-link">Tài khoản &amp; đơn hàng</a></li></ul></div></div>' +
      '<div class="col-md-2 col-sm-6"><div class="footer-menu"><h5 class="widget-title">Hỗ trợ</h5><ul class="menu-list list-unstyled">' +
      '<li class="menu-item"><a href="contact.html" class="nav-link">Câu hỏi thường gặp</a></li><li class="menu-item"><a href="contact.html" class="nav-link">Chính sách đổi trả</a></li><li class="menu-item"><a href="contact.html" class="nav-link">Chính sách bảo mật</a></li><li class="menu-item"><a href="contact.html" class="nav-link">Giao hàng</a></li></ul></div></div>' +
      '<div class="col-lg-3 col-md-6 col-sm-6"><div class="footer-menu"><h5 class="widget-title">Đăng ký nhận tin</h5><p>Nhận thông tin khuyến mãi mới nhất qua email.</p>' +
      '<form class="d-flex mt-3 gap-0" id="footer-newsletter"><input class="form-control rounded-start rounded-0 bg-light" type="email" required placeholder="Địa chỉ email" aria-label="Email"><button class="btn btn-dark rounded-end rounded-0" type="submit">Đăng ký</button></form></div></div>' +
      '</div></div></footer>' +
      '<div id="footer-bottom"><div class="container-lg"><div class="row"><div class="col-md-6 copyright"><p>© 2026 Organic. Bảo lưu mọi quyền.</p></div>' +
      '<div class="col-md-6 credit-link text-start text-md-end"><p>HTML Template by <a href="https://templatesjungle.com/">TemplatesJungle</a> - <a href="https://themewagon.com">ThemeWagon</a></p></div></div></div></div>' +
      '<div class="toast-container position-fixed bottom-0 end-0 p-3" id="toast-box" style="z-index:2000"></div>';
  }

  function miniCart() {
    var el = document.getElementById("mini-cart"); if (!el) return;
    var items = Cart.items(), t = Cart.totals();
    if (!items.length) {
      el.innerHTML = '<h4 class="mb-3 text-primary">Giỏ hàng</h4><p class="text-muted">Giỏ hàng của bạn đang trống.</p><a href="shop.html" class="btn btn-primary w-100">Tiếp tục mua sắm</a>';
      return;
    }
    el.innerHTML = '<h4 class="d-flex justify-content-between align-items-center mb-3"><span class="text-primary">Giỏ hàng</span><span class="badge bg-primary rounded-pill">' + Cart.count() + '</span></h4>' +
      '<ul class="list-group mb-3">' + items.map(function (i) {
        var p = byId(i.id);
        return '<li class="list-group-item d-flex justify-content-between lh-sm gap-2"><div><h6 class="my-0">' + esc(p.name) + '</h6><small class="text-body-secondary">' + i.qty + ' × ' + fmt(p.price) + '</small></div><span class="text-body-secondary">' + fmt(p.price * i.qty) + '</span></li>';
      }).join("") + '<li class="list-group-item d-flex justify-content-between"><span>Tạm tính</span><strong>' + fmt(t.subtotal) + '</strong></li></ul>' +
      '<a href="cart.html" class="btn btn-outline-dark w-100 mb-2">Xem giỏ hàng</a><a href="checkout.html" class="btn btn-primary w-100 btn-lg">Thanh toán</a>';
  }

  function refreshUI() {
    document.querySelectorAll("[data-cart-count]").forEach(function (e) { var n = Cart.count(); e.textContent = n; e.style.display = n ? "" : "none"; });
    document.querySelectorAll("[data-wish-count]").forEach(function (e) { var n = Wish.list().length; e.textContent = n; e.style.display = n ? "" : "none"; });
    document.querySelectorAll("[data-wish]").forEach(function (e) { e.classList.toggle("active", Wish.has(e.getAttribute("data-wish"))); });
    miniCart();
    document.dispatchEvent(new CustomEvent("organic:update"));
  }

  function toast(msg, type) {
    var box = document.getElementById("toast-box"); if (!box) return;
    var d = document.createElement("div");
    d.className = "toast align-items-center text-bg-" + (type || "success") + " border-0";
    d.setAttribute("role", "alert");
    d.innerHTML = '<div class="d-flex"><div class="toast-body">' + msg + '</div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button></div>';
    box.appendChild(d);
    if (window.bootstrap) { var t = new bootstrap.Toast(d, { delay: 2200 }); t.show(); d.addEventListener("hidden.bs.toast", function () { d.remove(); }); }
  }

  function bindGlobal() {
    document.addEventListener("click", function (e) {
      var add = e.target.closest("[data-add]");
      if (add) {
        e.preventDefault();
        var holder = add.closest(".product-item, .product-detail");
        var q = holder ? holder.querySelector("input.quantity") : null;
        Cart.add(add.getAttribute("data-add"), q ? q.value : 1);
        toast("Đã thêm <b>" + esc(byId(add.getAttribute("data-add")).name) + "</b> vào giỏ hàng");
        return;
      }
      var w = e.target.closest("[data-wish]");
      if (w) {
        e.preventDefault();
        var added = Wish.toggle(w.getAttribute("data-wish"));
        toast(added ? "Đã thêm vào danh sách yêu thích" : "Đã xóa khỏi danh sách yêu thích", added ? "success" : "secondary");
      }
    });
    document.addEventListener("submit", function (e) {
      if (e.target.id === "footer-newsletter" || e.target.classList.contains("newsletter-form")) {
        e.preventDefault(); e.target.reset(); toast("Cảm ơn bạn đã đăng ký nhận tin!");
      }
    });
  }

  function init() {
    var h = document.getElementById("site-header"), f = document.getElementById("site-footer");
    document.body.insertAdjacentHTML("afterbegin", SPRITE);
    if (h) h.innerHTML = header();
    if (f) f.innerHTML = footer();
    bindGlobal();
    refreshUI();
  }

  window.Organic = { Cart: Cart, Wish: Wish, Auth: Auth, Orders: Orders, fmt: fmt, byId: byId, esc: esc, card: card, stars: stars, toast: toast, qs: qs, catName: catName, refresh: refreshUI, FREE_SHIP_FROM: FREE_SHIP_FROM };
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init); else init();
})();
