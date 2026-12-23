/* OCPS front-end: dropdowns, toasts, add-to-cart / favourites (Api.ashx), search suggestions, reveal animations, skeleton images. No libraries. */
(function () {
  'use strict';
  var d = document, body = d.body, root = d.documentElement;
  root.classList.remove('no-js');
  var API = body.getAttribute('data-api') || '';
  var MENU = body.getAttribute('data-menu') || 'Menu.aspx';
  var LOGIN = body.getAttribute('data-login') || 'Login.aspx';
  var FALLBACK = body.getAttribute('data-fallback') || '';
  var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  function $(s, c) { return (c || d).querySelector(s); }
  function $$(s, c) { return [].slice.call((c || d).querySelectorAll(s)); }
  function on(el, ev, fn) { if (el) el.addEventListener(ev, fn); }
  function enc(s) { return encodeURIComponent(s); }

  /* ---------- toasts ---------- */
  var box = $('#toasts');
  function toast(msg, type) {
    if (!box) return;
    var t = d.createElement('div');
    t.className = 'toast-i' + (type === 'err' ? ' err' : '');
    t.setAttribute('role', 'status');
    var i = d.createElement('i'); i.className = type === 'err' ? 'fa-solid fa-circle-exclamation' : 'fa-solid fa-circle-check';
    var s = d.createElement('span'); s.textContent = msg;
    t.appendChild(i); t.appendChild(s); box.appendChild(t);
    while (box.children.length > 3) box.removeChild(box.firstChild);
    setTimeout(function () { t.classList.add('out'); setTimeout(function () { if (t.parentNode) t.parentNode.removeChild(t); }, 320); }, 2600);
  }
  window.OCPS = { toast: toast };

  /* ---------- consistent submit-button loading feedback ---------- */
  (function () {
    var active = [];
    var skip = '.js-add,.js-fav,.js-cart-change,.js-cart-remove,.js-admin-order-save,[data-no-loading],.menu-btn';
    function labelFor(el) {
      var custom = el.getAttribute('data-loading-text');
      if (custom) return custom;
      var original = (el.tagName === 'INPUT' ? el.value : el.textContent).trim().toLowerCase();
      if (/delete|remove/.test(original)) return 'Deleting...';
      if (/enable|disable|toggle/.test(original)) return 'Updating...';
      if (/login|sign in/.test(original)) return 'Signing in...';
      if (/register|sign up/.test(original)) return 'Registering...';
      if (/forgot/.test(original)) return 'Sending...';
      if (/reset/.test(original)) return 'Resetting...';
      if (/update|edit|save changes/.test(original)) return 'Updating...';
      if (/save|add|create/.test(original)) return 'Saving...';
      if (/pay|checkout|place order/.test(original)) return 'Processing...';
      if (/search|filter/.test(original)) return 'Searching...';
      return 'Loading...';
    }
    function restore(el) {
      if (!el || !el.__ocpsLoading) return;
      var state = el.__ocpsLoading;
      if (el.tagName === 'INPUT') {
        el.value = state.value;
        if (state.wrapper && state.wrapper.parentNode) {
          state.wrapper.parentNode.insertBefore(el, state.wrapper);
          state.wrapper.parentNode.removeChild(state.wrapper);
        }
      } else el.innerHTML = state.html;
      el.disabled = state.disabled;
      el.classList.remove('ocps-loading');
      el.style.width = state.width;
      el.style.minWidth = state.minWidth;
      el.style.height = state.height;
      el.style.boxSizing = state.boxSizing;
      el.style.position = state.position;
      el.style.left = state.left;
      el.style.top = state.top;
      el.style.margin = state.margin;
      if (state.spinner && state.spinner.parentNode && !state.wrapper) state.spinner.parentNode.removeChild(state.spinner);
      el.__ocpsLoading = null;
    }
    function restoreAll() {
      active.slice().forEach(restore);
      active = [];
    }
    function startLoading(el, customLabel) {
      if (!el || el.disabled || el.__ocpsLoading) return;
      var rect = el.getBoundingClientRect();
      var state = {
        disabled: el.disabled, spinner: null,
        width: el.style.width, minWidth: el.style.minWidth,
        height: el.style.height, boxSizing: el.style.boxSizing,
        position: el.style.position, left: el.style.left, top: el.style.top,
        margin: el.style.margin
      };
      // Lock the measured dimensions before replacing the label so the control never shrinks.
      if (rect.width) el.style.width = rect.width + 'px';
      if (rect.width) el.style.minWidth = rect.width + 'px';
      if (rect.height) el.style.height = rect.height + 'px';
      el.style.boxSizing = 'border-box';
      if (el.tagName === 'INPUT') {
        state.value = el.value;
        el.value = customLabel || labelFor(el);
        // Keep the Web Forms input itself (including its postback name) intact.
        var wrap = document.createElement('span');
        wrap.className = 'ocps-input-loading-wrap';
        var parent = el.parentNode;
        if (parent) {
          parent.insertBefore(wrap, el);
          wrap.appendChild(el);
          var sp = document.createElement('span');
          sp.className = 'ocps-loading-spinner';
          sp.setAttribute('aria-hidden', 'true');
          wrap.appendChild(sp);
          state.spinner = sp;
          state.wrapper = wrap;
          // The wrapper occupies exactly the old control's footprint; the input is
          // absolutely positioned inside it so it cannot alter neighbouring layout.
          wrap.style.width = rect.width + 'px';
          wrap.style.height = rect.height + 'px';
          wrap.style.display = 'inline-block';
          wrap.style.position = 'relative';
          wrap.style.verticalAlign = 'baseline';
          el.style.position = 'absolute';
          el.style.left = '0';
          el.style.top = '0';
          el.style.width = '100%';
          el.style.height = '100%';
          el.style.margin = '0';
          state.position = state.position || '';
          state.left = state.left || '';
          state.top = state.top || '';
          state.margin = state.margin || '';
        }
      } else {
        state.html = el.innerHTML;
        el.innerHTML = '<span class="ocps-loading-content"><span class="ocps-loading-spinner" aria-hidden="true"></span><span class="ocps-loading-label"></span></span>';
        el.querySelector('.ocps-loading-label').textContent = customLabel || labelFor(el);
      }
      el.__ocpsLoading = state;
      el.disabled = true;
      el.classList.add('ocps-loading');
      active.push(el);
    }
    window.OCPS.startLoading = startLoading;
    window.OCPS.restoreLoading = restore;
    window.OCPS.confirmAndLoad = function (el, message, loadingText) {
      if (!window.confirm(message || 'Are you sure?')) return false;
      startLoading(el, loadingText || 'Processing...');
      return true;
    };
    document.addEventListener('click', function (ev) {
      var el = ev.target && ev.target.closest ? ev.target.closest('input[type="submit"],button[type="submit"],button:not([type])') : null;
      if (!el || el.disabled || el.matches(skip)) return;
      // Only submit controls and explicit submit buttons get automatic loading treatment.
      if (el.type !== 'submit') return;
      if (el.getAttribute('onclick') && (/confirm\s*\(/i.test(el.getAttribute('onclick')) || /OCPS\.confirmAndLoad/.test(el.getAttribute('onclick')))) return;
      window.setTimeout(function () {
        if (!document.documentElement.contains(el) || el.__ocpsLoading || window.Page_IsValid === false) return;
        startLoading(el);
      }, 0);
    }, true);
    window.addEventListener('pageshow', restoreAll);
    window.addEventListener('pagehide', restoreAll);
    if (window.Sys && window.Sys.WebForms && window.Sys.WebForms.PageRequestManager) {
      window.Sys.WebForms.PageRequestManager.getInstance().add_endRequest(restoreAll);
    }
  }());



  /* ---------- tiny API client ---------- */
  function post(action, data, ok, fail) {
    var x = new XMLHttpRequest();
    x.open('POST', API, true);
    x.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
    x.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
    x.onload = function () {
      var j = {};
      try { j = JSON.parse(x.responseText); } catch (e) { }
      if (x.status === 401) { window.location.href = LOGIN; return; }
      if (x.status >= 200 && x.status < 300 && j.ok) ok(j);
      else (fail || function (m) { toast(m, 'err'); })(j.msg || 'Something went wrong. Please try again.');
    };
    x.onerror = function () { (fail || function (m) { toast(m, 'err'); })('Network problem. Please check your connection.'); };
    var b = 'action=' + enc(action);
    for (var k in data) if (data.hasOwnProperty(k)) b += '&' + k + '=' + enc(data[k]);
    x.send(b);
  }

  /* ---------- cart count + fly animation ---------- */
  function setCount(n) {
    $$('.js-cart-count').forEach(function (el) {
      el.setAttribute('data-n', n); el.textContent = n > 99 ? '99+' : n;
      el.classList.remove('bump'); void el.offsetWidth; el.classList.add('bump');
    });
  }
  function fly(from) {
    if (reduce) return;
    var target = null;
    $$('.js-cart-target').forEach(function (t) { if (!target && t.offsetParent !== null) target = t; });
    if (!target) return;
    var a = from.getBoundingClientRect(), b = target.getBoundingClientRect();
    var dot = d.createElement('div'); dot.className = 'fly';
    dot.style.left = (a.left + a.width / 2 - 13) + 'px'; dot.style.top = (a.top + a.height / 2 - 13) + 'px';
    body.appendChild(dot);
    requestAnimationFrame(function () { requestAnimationFrame(function () {
      dot.style.transform = 'translate(' + (b.left + b.width / 2 - a.left - a.width / 2) + 'px,' + (b.top + b.height / 2 - a.top - a.height / 2) + 'px) scale(.35)';
      dot.style.opacity = '.25';
    }); });
    setTimeout(function () { if (dot.parentNode) dot.parentNode.removeChild(dot); }, 800);
  }

  /* ---------- clicks (delegated) ---------- */
  d.addEventListener('click', function (e) {
    var t = e.target;
    var cartAction = t.closest ? t.closest('.js-cart-change, .js-cart-remove') : null;
    if (cartAction) {
      e.preventDefault();
      if (cartAction.disabled) return;
      var line = cartAction.closest('.js-cart-line');
      if (!line) return;
      var cartId = line.getAttribute('data-cart-id');
      var op = cartAction.classList.contains('js-cart-remove') ? 'remove' : cartAction.getAttribute('data-op');
      if (op === 'remove' && !window.confirm('Remove this item from the cart?')) return;
      window.OCPS.startLoading(cartAction, op === 'remove' ? 'Removing...' : 'Updating...');
      post('cart', { cart: cartId, op: op }, function (j) {
        if (!j.exists) {
          if (line.parentNode) line.parentNode.removeChild(line);
        } else {
          var qty = $('.js-cart-qty', line), amount = $('.amt', line);
          if (qty) qty.textContent = j.qty;
          if (amount) amount.textContent = '₹' + j.amount;
          $$('.js-cart-change', line).forEach(function (b) { b.disabled = false; });
        }
        var count = $('#cartItemCount'), sub = $('#cartSubtotal'), total = $('#cartTotal');
        if (count) count.textContent = j.count;
        if (sub) sub.textContent = j.subtotal;
        if (total) total.textContent = j.subtotal;
        setCount(j.count);
        var checkout = $('.summary a');
        if (checkout) {
          checkout.classList.toggle('disabled', j.count <= 0 || !!$('.js-cart-line .text-danger'));
          if (j.count <= 0 || $('.js-cart-line .text-danger')) checkout.setAttribute('aria-disabled', 'true');
          else checkout.removeAttribute('aria-disabled');
        }
        window.OCPS.restoreLoading(cartAction);
        if (op === 'remove' || !j.exists) toast('Item removed from cart');
        else toast('Cart updated');
        if (!document.querySelector('.js-cart-line')) {
          var cartPanel = document.getElementById('pnlCart');
          var emptyPanel = document.getElementById('cartAjaxEmpty');
          if (cartPanel) cartPanel.style.display = 'none';
          if (emptyPanel) emptyPanel.hidden = false;
        }
      }, function (m) {
        toast(m, 'err');
        window.OCPS.restoreLoading(cartAction);
      });
      return;
    }
    var add = t.closest ? t.closest('.js-add') : null;
    if (add) {
      e.preventDefault();
      if (add.disabled) return;
      window.OCPS.startLoading(add, 'Adding...');
      var old = add.__ocpsLoading ? add.__ocpsLoading.html : add.innerHTML;
      post('add', { food: add.getAttribute('data-food') }, function (j) {
        fly(add); setCount(j.count); toast(j.msg);
        add.classList.add('done'); add.innerHTML = '<i class="fa-solid fa-check"></i><span>Added</span>';
        setTimeout(function () { add.classList.remove('done'); window.OCPS.restoreLoading(add); }, 1300);
      }, function (m) { toast(m, 'err'); window.OCPS.restoreLoading(add); });
      return;
    }
    var fav = t.closest ? t.closest('.js-fav') : null;
    if (fav) {
      e.preventDefault();
      if (fav.disabled) return;
      window.OCPS.startLoading(fav, 'Updating...');
      post('fav', { food: fav.getAttribute('data-food') }, function (j) {
        fav.classList.toggle('on', j.fav); fav.setAttribute('aria-pressed', j.fav ? 'true' : 'false'); toast(j.msg); window.OCPS.restoreLoading(fav);
        if (!j.fav && body.getAttribute('data-page') === 'favs') {
          var card = fav.closest('.food-card');
          if (card) { card.style.transition = '.3s'; card.style.opacity = '0'; card.style.transform = 'scale(.9)'; setTimeout(function () { card.parentNode && card.parentNode.removeChild(card); }, 300); }
        }
      }, function (m) { toast(m, 'err'); window.OCPS.restoreLoading(fav); });
      return;
    }
    var cp = t.closest ? t.closest('.js-copy') : null;
    if (cp) {
      var code = cp.getAttribute('data-code');
      var done = function () { toast('Code ' + code + ' copied. Paste it at checkout.'); };
      if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(code).then(done, done); else done();
      return;
    }
    var tg = t.closest ? t.closest('[data-dd-toggle]') : null;
    if (tg) {
      var dd = tg.closest('.dd'), was = dd.classList.contains('open');
      $$('.dd.open').forEach(function (x) { x.classList.remove('open'); });
      if (!was) {
        dd.classList.add('open');
        if (dd.getAttribute('data-notif') === '1' && dd.querySelector('.notif-item.unread')) {
          post('readnotif', {}, function () { $$('.js-notif-count').forEach(function (b) { b.setAttribute('data-n', 0); b.textContent = 0; }); }, function () { });
        }
      }
      return;
    }
    if (!(t.closest && t.closest('.dd-menu'))) $$('.dd.open').forEach(function (x) { x.classList.remove('open'); });
    if (t.closest && t.closest('.js-search-toggle')) {
      var pop = $('#searchPop'); if (pop) { pop.classList.toggle('open'); var inp = $('input', pop); if (inp && pop.classList.contains('open')) inp.focus(); }
    }
    if (t.closest && t.closest('.menu-btn')) body.classList.toggle('side-open');
    if (t.closest && t.closest('.scrim')) body.classList.remove('side-open');
    var nx = t.closest ? t.closest('.nag-x') : null;
    if (nx) { var nag = nx.closest('.nag'); if (nag) nag.style.display = 'none'; try { sessionStorage.setItem('nag', '1'); } catch (er) { } }
    // soft page transition for normal links
    var a = t.closest ? t.closest('a[href]') : null;
    if (a && !reduce && e.button === 0 && !e.metaKey && !e.ctrlKey && !e.shiftKey && !a.target && !a.hasAttribute('download') && !a.hasAttribute('data-no-fade')) {
      var h = a.getAttribute('href');
      if (h && h.charAt(0) !== '#' && h.indexOf('javascript:') !== 0 && h.indexOf('upi:') !== 0 && a.host === window.location.host && a.pathname !== window.location.pathname) {
        e.preventDefault(); body.classList.add('leaving');
        setTimeout(function () { window.location.href = a.href; }, 130);
      }
    }
  });
  d.addEventListener('keydown', function (e) { if (e.key === 'Escape') { $$('.dd.open').forEach(function (x) { x.classList.remove('open'); }); var p = $('#searchPop'); if (p) p.classList.remove('open'); body.classList.remove('side-open'); } });
  window.addEventListener('pageshow', function () { body.classList.remove('leaving'); });
  try { if (sessionStorage.getItem('nag') === '1') $$('.nag').forEach(function (n) { n.style.display = 'none'; }); } catch (er) { }

  /* ---------- server-authoritative menu availability (no page reload) ---------- */
  function refreshAvailability() {
    var cards = $$('[data-food-card]');
    if (!cards.length) return;
    var ids = cards.map(function (c) { return c.getAttribute('data-food-card'); }).filter(Boolean);
    var x = new XMLHttpRequest();
    x.open('GET', API + '?action=availability&ids=' + enc(ids.join(',')) + '&t=' + new Date().getTime(), true);
    x.onload = function () {
      if (x.status !== 200) return;
      var data;
      try { data = JSON.parse(x.responseText); } catch (e) { return; }
      if (!data.ok) return;
      data.items.forEach(function (item) {
        var card = $('[data-food-card="' + item.id + '"]');
        if (!card) return;
        var btn = $('.js-add', card);
        if (btn) {
          btn.disabled = !item.available;
          btn.classList.toggle('is-closed', !item.available);
          var label = $('span', btn);
          if (label) label.textContent = item.available ? 'Add' : 'Closed';
          else btn.textContent = item.available ? 'Add' : 'Closed';
        }
        card.classList.toggle('soldout', !item.available);
        var note = $('.availability-note', card);
        if (note && item.reason) note.textContent = item.reason;
        else if (note && item.available) note.textContent = card.getAttribute('data-availability-type') === 'AllDay' ? 'Available all day' : 'Available now';
      });
    };
    x.send();
  }
  refreshAvailability();
  window.setInterval(refreshAvailability, 30000);

  /* ---------- sticky navbar shadow ---------- */
  var nav = $('.topnav');
  function sc() { if (nav) nav.classList.toggle('scrolled', window.scrollY > 6); }
  window.addEventListener('scroll', sc, { passive: true }); sc();

  /* ---------- search box + suggestions ---------- */
  $$('.search-box').forEach(function (sb) {
    var inp = $('input', sb), clr = $('.s-clear', sb), list = $('.suggest', sb);
    if (!inp) return;
    var base = inp.getAttribute('data-base') || MENU, timer = null, idx = -1;
    function go(q) { window.location.href = base + (base.indexOf('?') >= 0 ? '&' : '?') + 'q=' + enc(q); }
    function sync() { sb.classList.toggle('has-text', inp.value.length > 0); }
    function close() { if (list) { list.classList.remove('open'); list.innerHTML = ''; } idx = -1; }
    sync();
    on(clr, 'click', function () {
      inp.value = ''; sync(); close(); inp.focus();
      if (/[?&]q=/.test(window.location.search)) window.location.href = base;
    });
    on(inp, 'keydown', function (e) {
      var items = list ? $$('a', list) : [];
      if (e.key === 'Enter') { e.preventDefault(); if (idx >= 0 && items[idx]) { window.location.href = items[idx].href; } else if (inp.value.trim()) go(inp.value.trim()); }
      else if (e.key === 'ArrowDown' && items.length) { e.preventDefault(); idx = (idx + 1) % items.length; items.forEach(function (a, i) { a.classList.toggle('hl', i === idx); }); }
      else if (e.key === 'ArrowUp' && items.length) { e.preventDefault(); idx = (idx - 1 + items.length) % items.length; items.forEach(function (a, i) { a.classList.toggle('hl', i === idx); }); }
    });
    on(inp, 'input', function () {
      sync(); clearTimeout(timer);
      var q = inp.value.trim();
      if (!list || !q) { close(); return; }
      timer = setTimeout(function () {
        var x = new XMLHttpRequest();
        x.open('GET', API + '?action=suggest&q=' + enc(q), true);
        x.onload = function () {
          var arr = []; try { arr = JSON.parse(x.responseText); } catch (e) { }
          list.innerHTML = ''; idx = -1;
          if (!arr.length) { close(); return; }
          arr.forEach(function (r) {
            var a = d.createElement('a'); a.href = base + (base.indexOf('?') >= 0 ? '&' : '?') + 'q=' + enc(r.n);
            var im = d.createElement('img'); im.src = r.i; im.alt = ''; im.onerror = function () { if (FALLBACK) im.src = FALLBACK; };
            var w = d.createElement('div'), b = d.createElement('b'), s = d.createElement('small'), p = d.createElement('span');
            b.textContent = r.n; s.textContent = r.c; p.className = 'pr'; p.textContent = '\u20B9' + r.p;
            w.appendChild(b); w.appendChild(s); a.appendChild(im); a.appendChild(w); a.appendChild(p); list.appendChild(a);
          });
          list.classList.add('open');
        };
        x.send();
      }, 180);
    });
    on(d, 'click', function (e) { if (!sb.contains(e.target)) close(); });
  });

  /* ---------- reveal on scroll ---------- */
  var rv = $$('.reveal');
  if ('IntersectionObserver' in window && !reduce) {
    var io = new IntersectionObserver(function (es) { es.forEach(function (en) { if (en.isIntersecting) { en.target.classList.add('in'); io.unobserve(en.target); } }); }, { rootMargin: '0px 0px -40px 0px' });
    rv.forEach(function (el) { io.observe(el); });
  } else rv.forEach(function (el) { el.classList.add('in'); });

  /* ---------- skeleton -> image ---------- */
  $$('img.sk-img').forEach(function (img) {
    var wrap = img.closest('.sk'), tried = false;
    function ok() { if (wrap) wrap.classList.add('loaded'); }
    function bad() { if (!tried && FALLBACK) { tried = true; img.src = FALLBACK; } else ok(); }
    img.addEventListener('load', ok); img.addEventListener('error', bad);
    if (img.complete) { if (img.naturalWidth > 0) ok(); else bad(); }
  });
})();
