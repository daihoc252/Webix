// ============================================
// WEBIX — SITE.JS (JS DÙNG CHUNG TOÀN WEBSITE)
// Chạy trên mọi trang vì được nạp trong _Layout.cshtml.
//
// Cấu trúc JS của project:
// - js/site.js          → navbar, menu mobile (mọi trang)
// - js/pages/home.js    → riêng trang chủ
// - js/pages/account.js → riêng trang Đăng nhập / Đăng ký
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // 1. Tô sáng link menu của trang đang mở
    var path = window.location.pathname.toLowerCase();
    document.querySelectorAll(".wx-links a").forEach(function (link) {
        var href = (link.getAttribute("href") || "").toLowerCase();
        if (href === path || (href === "/" && path === "/home/index")) {
            link.classList.add("active");
        }
    });

    // 2. Menu mobile: đóng khi bấm ra ngoài hoặc nhấn phím Esc
    var mobileMenu = document.querySelector(".wx-mobile-menu");
    if (mobileMenu) {
        document.addEventListener("click", function (e) {
            if (mobileMenu.open && !mobileMenu.contains(e.target)) {
                mobileMenu.open = false;
            }
        });

        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape") {
                mobileMenu.open = false;
            }
        });
    }
});
