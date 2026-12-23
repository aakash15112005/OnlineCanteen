(function () {
  'use strict';
  var api = document.body.getAttribute('data-api') || 'Api.ashx';
  function refresh() {
    var x = new XMLHttpRequest();
    x.open('GET', api + '?action=dashboard&t=' + Date.now(), true);
    x.onload = function () {
      if (x.status === 401) return;
      if (x.status !== 200) return;
      var data;
      try { data = JSON.parse(x.responseText); } catch (e) { return; }
      if (!data.ok || !data.stats) return;
      Object.keys(data.stats).forEach(function (key) {
        var el = document.querySelector('[data-stat="' + key + '"]');
        if (el) {
          var prefix = (key === 'todayRevenue' || key === 'monthRevenue') ? '₹' : '';
          el.textContent = prefix + data.stats[key];
        }
      });
    };
    x.send();
  }
  refresh();
  window.setInterval(function () { if (!document.hidden) refresh(); }, 20000);
})();
