(function () {
  'use strict';
  var api = document.body.getAttribute('data-api') || 'Api.ashx';
  function toast(message, error) {
    if (window.OCPS && window.OCPS.toast) window.OCPS.toast(message, error ? 'err' : 'ok');
  }
  document.addEventListener('click', function (e) {
    var btn = e.target.closest ? e.target.closest('.js-admin-order-save') : null;
    if (!btn) return;
    var row = btn.closest('tr');
    var select = row && row.querySelector('select');
    if (!select) return;
    btn.disabled = true;
    var x = new XMLHttpRequest();
    x.open('POST', api, true);
    x.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
    x.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
    x.onload = function () {
      var data = {};
      try { data = JSON.parse(x.responseText); } catch (err) {}
      if (x.status >= 200 && x.status < 300 && data.ok) {
        toast(data.msg || 'Order status updated.');
        var next = {
          Pending: ['Preparing', 'Cancelled'],
          Preparing: ['Ready', 'Cancelled'],
          Ready: ['Collected', 'Cancelled'],
          Collected: [],
          Cancelled: []
        };
        var current = select.value, choices = [current].concat(next[current] || []);
        select.innerHTML = '';
        choices.forEach(function (value) {
          var option = document.createElement('option');
          option.value = value;
          option.textContent = value;
          select.appendChild(option);
        });
        select.value = current;
        select.setAttribute('data-saved-status', current);
        if (current === 'Collected' || current === 'Cancelled') btn.disabled = true;
        if (current === 'Collected') {
          var payment = row.querySelector('td:nth-child(6) .badge');
          if (payment) { payment.className = 'badge badge-success'; payment.textContent = 'Success'; }
        }
      } else {
        toast(data.msg || 'Unable to update order.', true);
        btn.disabled = false;
      }
    };
    x.onerror = function () { toast('Network error. Please try again.', true); btn.disabled = false; };
    x.send('action=orderstatus&order=' + encodeURIComponent(btn.getAttribute('data-order')) +
      '&status=' + encodeURIComponent(select.value));
  });
})();
