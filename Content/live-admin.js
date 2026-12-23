// Admin order polling never forces a full-page reload. It only notifies the admin;
// the visible Refresh button can be used when the full order table needs a manual refresh.
(function () {
    var urlInput = document.getElementById('liveNewOrdersUrl');
    if (!urlInput) return;
    var url = urlInput.value, last = null, busy = false, notified = false;
    function check() {
        if (document.hidden || busy) return;
        busy = true;
        var x = new XMLHttpRequest();
        x.open('GET', url + '?t=' + new Date().getTime(), true);
        x.onload = function () {
            busy = false;
            if (x.status !== 200) return;
            if (last === null) { last = x.responseText; return; }
            if (x.responseText !== last) {
                last = x.responseText;
                if (!notified && window.OCPS && window.OCPS.toast) {
                    window.OCPS.toast('New order activity detected. Refresh the order list when ready.');
                    notified = true;
                }
            }
        };
        x.onerror = function () { busy = false; };
        x.send();
    }
    check();
    window.setInterval(check, 10000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) check(); });
})();
