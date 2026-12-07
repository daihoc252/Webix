// ============================================
// WEBIX — PAGES/ACCOUNT.JS
// Dùng cho: Views/Account/Login, Register, ForgotPassword, ResetPassword
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // 1. Nút con mắt: hiện / ẩn mật khẩu
    document.querySelectorAll(".wx-toggle-pass").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var input = btn.parentElement.querySelector("input");
            var icon = btn.querySelector("i");
            var show = input.type === "password";

            input.type = show ? "text" : "password";
            icon.className = show ? "bi bi-eye-slash" : "bi bi-eye";
            btn.setAttribute("aria-label", show ? wxT("Ẩn mật khẩu") : wxT("Hiện mật khẩu"));
        });
    });

    // 2. Tự đặt con trỏ vào ô đầu tiên của form
    var firstInput = document.querySelector(".wx-auth input:not([type=hidden])");
    if (firstInput) {
        firstInput.focus();
    }
});
