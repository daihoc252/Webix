// ============================================
// WEBIX — PAGES/CHECKOUT.JS
// Trang thanh toán (Views/Checkout/Index.cshtml):
// chống bấm "Đặt hàng" 2 lần (tạo trùng đơn) khi form đã hợp lệ.
// ============================================

document.addEventListener("DOMContentLoaded", function () {
    var form = document.querySelector("[data-checkout-form]");
    var btn = document.querySelector("[data-checkout-submit]");
    if (!form || !btn) return;

    form.addEventListener("submit", function () {
        // jQuery Validation (nếu có) chặn form sai trước khi tới đây
        if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;
        setTimeout(function () {
            btn.disabled = true;
            btn.innerHTML = '<i class="bi bi-hourglass-split"></i> Đang đặt hàng...';
        }, 0);
    });
});
