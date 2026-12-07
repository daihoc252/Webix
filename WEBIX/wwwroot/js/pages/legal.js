// ============================================
// WEBIX — PAGES/LEGAL.JS
// Trang Điều khoản / Chính sách bảo mật: tô sáng mục lục theo phần đang đọc.
// ============================================

(function () {
    var links = document.querySelectorAll("[data-legal-link]");
    if (!links.length || !("IntersectionObserver" in window)) return;

    var byId = {};
    links.forEach(function (a) { byId[a.dataset.legalLink] = a; });

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            links.forEach(function (a) { a.classList.remove("active"); });
            var link = byId[entry.target.id];
            if (link) link.classList.add("active");
        });
    }, { rootMargin: "-20% 0px -70% 0px" });   // phần nằm ở khoảng 1/4 trên màn hình là "đang đọc"

    document.querySelectorAll(".wx-legal-body section[id]").forEach(function (s) { observer.observe(s); });
})();
