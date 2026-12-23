// Live order updates are applied in place; status changes never force a full-page reload.
(function () {
    var urlInput = document.getElementById('liveStatusUrl');
    if (!urlInput) return;
    var url = urlInput.value, busy = false, previous = {};
    function statusLabel(s) {
        return ({ Pending: 'Order Placed', Preparing: 'Preparing', Ready: 'Ready for Pickup',
                  Collected: 'Completed', Cancelled: 'Cancelled' })[s] || s;
    }
    function badgeClass(s) {
        return ({ Pending: 'badge-warning', Preparing: 'badge-info', Ready: 'badge-primary',
                  Collected: 'badge-success', Cancelled: 'badge-secondary' })[s] || 'badge-light';
    }
    function badgeHtml(s) {
        var span = document.createElement('span');
        span.className = 'badge ' + badgeClass(s);
        span.textContent = statusLabel(s);
        return span;
    }
    function update(order) {
        var card = document.querySelector('.order-card[data-order-id="' + order.id + '"]');
        if (card) {
            var status = card.querySelector('.oc-status');
            if (status) { status.innerHTML = ''; status.appendChild(badgeHtml(order.status)); }
            var cancel = card.querySelector('.js-order-cancel');
            if (cancel && order.status !== 'Pending') cancel.style.display = 'none';
        }
        var details = document.getElementById('liveOrderDetails');
        if (details && details.getAttribute('data-order-id') === String(order.id)) {
            var st = document.getElementById('liveOrderStatus');
            if (st) { st.innerHTML = ''; st.appendChild(badgeHtml(order.status)); }
            var pay = document.getElementById('liveOrderPaymentStatus');
            if (pay) {
                pay.className = 'badge ' + (order.payment === 'Success' ? 'badge-success' : 'badge-warning');
                pay.textContent = order.payment;
            }
            var progress = document.getElementById('liveProgress');
            if (progress) {
                progress.setAttribute('data-current-status', order.status);
                progress.setAttribute('aria-label', 'Order status: ' + statusLabel(order.status));
                var steps = ['Pending', 'Preparing', 'Ready', 'Collected'];
                var labels = ['Order Placed', 'Preparing', 'Ready for Pickup', 'Completed'];
                var icons = ['fa-hourglass-half', 'fa-fire', 'fa-bell', 'fa-bag-shopping'];
                if (order.status === 'Cancelled') {
                    progress.innerHTML = '<div class="progress-steps"><div class="st cancel now done"><div class="dot"><i class="fa-solid fa-xmark"></i></div>Order cancelled</div></div>';
                } else {
                    var current = steps.indexOf(order.status), html = '<div class="progress-steps">';
                    for (var i = 0; i < steps.length; i++) {
                        var cls = i < current ? ' done' : (i === current ? ' done now' : '');
                        html += '<div class="st' + cls + '"><div class="dot"><i class="fa-solid ' + icons[i] + '"></i></div>' + labels[i] + '</div>';
                    }
                    progress.innerHTML = html + '</div>';
                }
            }
            var prep = document.getElementById('prepCountdown');
            var prepPanel = document.getElementById('pnlPrepTime');
            if (prepPanel) prepPanel.style.display = order.status === 'Preparing' ? '' : 'none';
            if (order.status === 'Preparing' && prep) {
                var ready = document.getElementById('liveEstimatedReady');
                if (ready && order.estimatedReady) ready.textContent = order.estimatedReady;
                var seconds = Math.max(0, parseInt(order.prepSeconds || '0', 10));
                if (window.__orderPrepTimer) window.clearInterval(window.__orderPrepTimer);
                function drawPrep() {
                    var mm = Math.floor(seconds / 60), ss = seconds % 60;
                    prep.textContent = (mm < 10 ? '0' : '') + mm + ':' + (ss < 10 ? '0' : '') + ss;
                    if (seconds > 0) seconds--;
                }
                drawPrep();
                window.__orderPrepTimer = window.setInterval(drawPrep, 1000);
            }
        }
    }
    function check() {
        if (document.hidden || busy) return;
        busy = true;
        var x = new XMLHttpRequest();
        x.open('GET', url + '?t=' + Date.now(), true);
        x.onload = function () {
            busy = false;
            if (x.status === 401) { window.location.href = 'Login.aspx?expired=1'; return; }
            if (x.status !== 200) return;
            var data;
            try { data = JSON.parse(x.responseText); } catch (e) { return; }
            if (!data.orders) return;
            data.orders.forEach(function (o) {
                var key = String(o.id), sig = o.status + ':' + o.payment + ':' + o.prepSeconds;
                if (previous[key] !== undefined && previous[key] !== sig) update(o);
                previous[key] = sig;
            });
        };
        x.onerror = function () { busy = false; };
        x.send();
    }
    check();
    window.setInterval(check, 8000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) check(); });
})();
