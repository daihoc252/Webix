// ============================================
// WEBIX — PAGES/ABOUT.JS
// Riêng trang Giới thiệu.
// 1. Hỏi đáp: mở câu này thì tự đóng các câu khác
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Hỏi đáp ----------
    document.querySelectorAll("[data-faq]").forEach(function (faq) {
        var items = faq.querySelectorAll("details");

        items.forEach(function (item) {
            item.addEventListener("toggle", function () {
                if (!item.open) return;
                items.forEach(function (other) {
                    if (other !== item) other.open = false;
                });
            });
        });
    });
});
