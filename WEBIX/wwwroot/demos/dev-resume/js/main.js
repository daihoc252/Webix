// Dev Resume
// 1. Đổi giao diện sáng / tối (nhớ lựa chọn)   2. Đánh dấu tab theo mục đang xem

document.addEventListener("DOMContentLoaded", function () {
    var html = document.documentElement;
    var btn = document.getElementById("themeBtn");

    function apply(theme) {
        html.setAttribute("data-bs-theme", theme);
        btn.innerHTML = theme === "dark" ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon-stars"></i>';
        localStorage.setItem("dr-theme", theme);
    }
    apply(localStorage.getItem("dr-theme") || "dark");
    btn.addEventListener("click", function () {
        apply(html.getAttribute("data-bs-theme") === "dark" ? "light" : "dark");
    });

    var links = document.querySelectorAll(".dr-tabs a");
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (e) {
            if (!e.isIntersecting) return;
            links.forEach(function (a) { a.classList.toggle("active", a.getAttribute("href") === "#" + e.target.id); });
        });
    }, { rootMargin: "-40% 0px -55% 0px" });
    ["exp", "projects", "edu"].forEach(function (id) { observer.observe(document.getElementById(id)); });
});
