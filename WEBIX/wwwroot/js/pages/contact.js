// ============================================
// WEBIX — PAGES/CONTACT.JS
// Riêng trang Liên hệ.
// 1. Đếm số ký tự nội dung   (textarea có data-char-count="#id")
// 2. Khóa nút Gửi sau khi bấm để không gửi trùng
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Đếm ký tự ----------
    document.querySelectorAll("[data-char-count]").forEach(function (box) {
        var counter = document.querySelector(box.dataset.charCount);
        var max = parseInt(box.getAttribute("maxlength"), 10) || 0;
        if (!counter) return;

        function update() {
            var n = box.value.length;
            counter.textContent = n + " / " + max;
            counter.classList.toggle("is-near", max && n > max * 0.9);
        }

        box.addEventListener("input", update);
        update();
    });

    // ---------- 2. Chống gửi trùng ----------
    var form = document.querySelector("[data-contact-form]");
    if (form) {
        form.addEventListener("submit", function () {
            // jQuery Validation chặn submit nếu form sai → chỉ khóa nút khi form hợp lệ
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;

            var btn = form.querySelector("button[type=submit]");
            btn.disabled = true;
            btn.innerHTML = wxT("Đang gửi...") + ' <i class="bi bi-hourglass-split"></i>';
        });
    }
});
