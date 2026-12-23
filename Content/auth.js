/* Login / Register / password reset: eye buttons, strength meter, Google button. */
(function () {
  'use strict';
  var d = document;
  function each(sel, fn) { [].slice.call(d.querySelectorAll(sel)).forEach(fn); }

  /* show / hide password */
  each('.auth-form input[type=password]', function (input) {
    var wrap = d.createElement('div'); wrap.className = 'pw-wrap';
    input.parentNode.insertBefore(wrap, input); wrap.appendChild(input);
    var b = d.createElement('button'); b.type = 'button'; b.className = 'pw-eye';
    function paint(shown) {
      b.innerHTML = '<i class="fa-regular ' + (shown ? 'fa-eye-slash' : 'fa-eye') + '"></i>';
      b.setAttribute('aria-label', shown ? 'Hide password' : 'Show password');
    }
    b.addEventListener('click', function () {
      var show = input.type === 'password';
      input.type = show ? 'text' : 'password'; paint(show);
    });
    paint(false); wrap.appendChild(b);
  });

  /* strength meter */
  each('input.js-strength', function (input) {
    var meter = d.createElement('div'); meter.className = 'pw-meter'; meter.innerHTML = '<i></i>';
    var label = d.createElement('div'); label.className = 'pw-label'; label.setAttribute('aria-live', 'polite');
    var wrap = input.parentNode;
    wrap.parentNode.insertBefore(meter, wrap.nextSibling);
    meter.parentNode.insertBefore(label, meter.nextSibling);
    input.addEventListener('input', function () {
      var v = input.value, kinds = 0;
      [/[a-z]/, /[A-Z]/, /[0-9]/, /[^A-Za-z0-9]/].forEach(function (r) { if (r.test(v)) kinds++; });
      var level = !v ? 0 : (v.length < 8 || !/[A-Za-z]/.test(v) || !/[0-9]/.test(v)) ? 1 : (v.length >= 12 && kinds >= 3) || (v.length >= 10 && kinds === 4) ? 3 : 2;
      var bar = meter.firstChild;
      bar.style.width = ['0', '33%', '66%', '100%'][level];
      bar.style.backgroundColor = ['', '#D9534F', '#E8A33D', '#78B94B'][level];
      label.textContent = ['', 'Weak', 'Medium', 'Strong'][level];
    });
  });

  /* Prevent duplicate submits without changing the button or showing an animation. */
  var form = d.querySelector('form'), busy = false;
  form.addEventListener('submit', function (e) {
    if (busy) { e.preventDefault(); return; }
    if (e.defaultPrevented || window.Page_IsValid === false) return;
    busy = true;
  });

  /* server messages also appear as toasts */
  window.addEventListener('load', function () {
    var a = d.querySelector('.auth-form .alert');
    if (a && window.OCPS) window.OCPS.toast(a.textContent, a.classList.contains('alert-danger') ? 'err' : 'ok');

    /* Google button (Google's script is loaded async) */
    var holder = d.getElementById('googleBtn');
    if (!holder) return;
    var tries = 0;
    (function start() {
      if (!window.google || !window.google.accounts) {
        if (++tries < 50) setTimeout(start, 100);
        else holder.textContent = 'Google sign-in is unavailable. Check your internet connection.';
        return;
      }
      window.google.accounts.id.initialize({
        client_id: holder.getAttribute('data-client'),
        nonce: holder.getAttribute('data-nonce'),
        callback: function (res) {
          d.querySelector('input[type=hidden][id$=hidCredential]').value = res.credential;
          d.querySelector('.js-google-submit').click();
        }
      });
      window.google.accounts.id.renderButton(holder, {
        theme: 'outline', size: 'large', shape: 'pill', text: holder.getAttribute('data-text'),
        width: Math.min(360, holder.clientWidth || 300)
      });
    })();
  });
})();
