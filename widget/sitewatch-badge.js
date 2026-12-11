/*!
 * SiteWatch uptime badge — embeddable widget (jQuery)
 *
 * Usage:
 *   <span class="sitewatch-badge" data-site="1"></span>
 *   <script src="https://code.jquery.com/jquery-3.7.1.min.js"></script>   (optional: loaded on demand)
 *   <script src="sitewatch-badge.js" data-api="https://your-api.example.com"></script>
 *
 * Per-badge options (data-*): site (required), label, theme ("dark" | "light"), refresh (seconds), demo ("true")
 */
(function (window, document) {
  "use strict";

  var JQUERY_CDN = "https://code.jquery.com/jquery-3.7.1.min.js";
  var script = document.currentScript;
  var DEFAULT_API = (script && script.getAttribute("data-api")) || "http://localhost:5080";

  // Load jQuery only if the host page doesn't already have it
  function withJQuery(callback) {
    if (window.jQuery) return callback(window.jQuery);
    var s = document.createElement("script");
    s.src = JQUERY_CDN;
    s.onload = function () { callback(window.jQuery); };
    document.head.appendChild(s);
  }

  var CSS = [
    ".swb{display:inline-flex;align-items:stretch;font:600 12px/1 ui-monospace,SFMono-Regular,Menlo,monospace;border-radius:6px;overflow:hidden;text-decoration:none;vertical-align:middle;box-shadow:0 1px 2px rgba(0,0,0,.15);transition:transform .15s ease}",
    ".swb:hover{transform:translateY(-1px)}",
    ".swb span{display:inline-flex;align-items:center;gap:6px;padding:6px 9px;white-space:nowrap}",
    ".swb .swb-l{background:#161920;color:#e6e8ec}",
    ".swb.swb-light .swb-l{background:#eef0f4;color:#1b1f27}",
    ".swb .swb-v{color:#0a0b0e}",
    ".swb .swb-dot{width:7px;height:7px;border-radius:50%;background:currentColor;position:relative}",
    ".swb .swb-dot:after{content:'';position:absolute;inset:0;border-radius:50%;background:currentColor;animation:swb-ping 1.8s cubic-bezier(0,0,.2,1) infinite}",
    "@keyframes swb-ping{75%,100%{transform:scale(2.4);opacity:0}}",
    "@media (prefers-reduced-motion:reduce){.swb .swb-dot:after{animation:none}}",
    ".swb-up .swb-v{background:#3dd68c}.swb-warn .swb-v{background:#f5a524}.swb-down .swb-v{background:#f2555a}.swb-none .swb-v{background:#8a90a0}",
    ".swb .swb-l .swb-dot{color:#3dd68c}.swb-down .swb-l .swb-dot{color:#f2555a}.swb-none .swb-l .swb-dot{color:#8a90a0}"
  ].join("");

  function injectStyles($) {
    if ($("#sitewatch-badge-css").length) return;
    $("<style>", { id: "sitewatch-badge-css", text: CSS }).appendTo("head");
  }

  function tone(data) {
    if (!data || data.uptime30d === null || data.uptime30d === undefined) return "none";
    if (data.status === "down") return "down";
    if (data.uptime30d >= 99.5) return "up";
    if (data.uptime30d >= 97) return "warn";
    return "down";
  }

  function formatUptime(value) {
    if (value === null || value === undefined) return "n/d";
    return (value === 100 ? "100" : value.toFixed(value >= 99.9 ? 2 : 1)) + "%";
  }

  function render($el, data) {
    var t = tone(data);
    var label = $el.data("label") || "Uptime";
    var value = data && data.status === "down" ? "caído" : formatUptime(data && data.uptime30d);
    var title = data ? data.name + " · uptime 30 días: " + formatUptime(data.uptime30d) + (data.lastResponseMs ? " · " + data.lastResponseMs + " ms" : "") : "Sin datos";

    var $badge = $("<span>", { "class": "swb swb-" + t + ($el.data("theme") === "light" ? " swb-light" : ""), title: title, role: "img", "aria-label": label + ": " + value })
      .append($("<span>", { "class": "swb-l" }).append($("<i>", { "class": "swb-dot" })).append(document.createTextNode(label)))
      .append($("<span>", { "class": "swb-v" }).text(value));

    $el.empty().append($badge);
  }

  function demoData(siteId) {
    var seed = Number(siteId) || 1;
    return { siteId: seed, name: "Demo", status: "up", uptime30d: 99.9 + ((seed * 7) % 10) / 100, lastResponseMs: 180 + seed * 17 };
  }

  function load($, $el) {
    var siteId = $el.data("site");
    if (!siteId) return render($el, null);
    if (String($el.data("demo")) === "true") return render($el, demoData(siteId));

    var api = ($el.data("api") || DEFAULT_API).replace(/\/$/, "");
    $.ajax({ url: api + "/api/public/badge/" + encodeURIComponent(siteId), dataType: "json", timeout: 8000 })
      .done(function (data) { render($el, data); })
      .fail(function () { render($el, null); });
  }

  function init($) {
    injectStyles($);
    $(".sitewatch-badge").each(function () {
      var $el = $(this);
      if ($el.data("swb-ready")) return;
      $el.data("swb-ready", true);
      load($, $el);
      var refresh = Math.max(30, Number($el.data("refresh")) || 60);
      setInterval(function () { load($, $el); }, refresh * 1000);
    });
  }

  withJQuery(function ($) {
    $(function () { init($); });
    // Public hook for badges added after page load
    window.SiteWatchBadge = { refresh: function () { init($); } };
  });
})(window, document);
