// Nimbus — Startup Landing
// 1. Đổi giá theo tháng / năm   2. Năm ở footer   3. Đóng menu mobile khi bấm link

document.addEventListener("DOMContentLoaded", function () {
    var fmt = new Intl.NumberFormat("vi-VN");

    document.querySelectorAll(".nb-toggle button").forEach(function (btn) {
        btn.addEventListener("click", function () {
            document.querySelectorAll(".nb-toggle button").forEach(function (b) { b.classList.remove("active"); });
            btn.classList.add("active");
            var cycle = btn.dataset.cycle;
            document.querySelectorAll(".nb-amount b").forEach(function (el) {
                el.textContent = fmt.format(Number(el.dataset[cycle]));
            });
        });
    });

    var year = document.querySelector("[data-copy-year]");
    if (year) year.textContent = new Date().getFullYear();

    var nav = document.getElementById("nav");
    document.querySelectorAll("#nav .nav-link").forEach(function (link) {
        link.addEventListener("click", function () {
            if (nav.classList.contains("show")) bootstrap.Collapse.getOrCreateInstance(nav).hide();
        });
    });
});
