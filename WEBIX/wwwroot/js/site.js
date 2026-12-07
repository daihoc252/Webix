// ============================================
// WEBIX — SITE.JS (JS DÙNG CHUNG TOÀN WEBSITE)
// Chạy trên mọi trang vì được nạp trong _Layout.cshtml.
//
// Cấu trúc JS của project:
// - js/site.js          → navbar, menu mobile (mọi trang)
// - js/pages/home.js    → riêng trang chủ
// - js/pages/account.js → riêng trang Đăng nhập / Đăng ký
//
// Trong file: 1. Tô sáng menu  2. Menu mobile  3. Thêm vào giỏ không tải lại trang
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

    // 3. Thêm vào giỏ: form[data-cart-add] gửi bằng fetch → hiện thông báo + cập nhật số trên icon giỏ.
    //    Nút "Mua ngay" (name="buyNow") vẫn gửi form bình thường để sang trang thanh toán.
    var cartCount = document.querySelector("[data-cart-count]");
    var toastTimer = null;

    function showCartToast(text) {
        var old = document.querySelector(".wx-cart-toast");
        if (old) old.remove();

        var toast = document.createElement("div");
        toast.className = "wx-cart-toast";
        toast.setAttribute("role", "status");
        var icon = document.createElement("i");
        icon.className = "bi bi-bag-check";
        var span = document.createElement("span");
        span.textContent = text;
        var link = document.createElement("a");
        link.href = "/Cart";
        link.textContent = wxT("Xem giỏ");
        toast.append(icon, span, link);
        document.body.appendChild(toast);

        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { toast.remove(); }, 4000);
    }

    document.querySelectorAll("form[data-cart-add]").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            if (e.submitter && e.submitter.name === "buyNow") return;
            e.preventDefault();

            var btn = e.submitter || form.querySelector("[type=submit]");
            if (btn) btn.disabled = true;

            fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: { "X-Requested-With": "fetch" }
            }).then(function (res) {
                if (!res.ok) throw new Error();
                return res.json();
            }).then(function (data) {
                if (cartCount) {
                    cartCount.textContent = data.count;
                    cartCount.hidden = data.count === 0;
                }
                showCartToast(data.existed
                    ? wxT("“{0}” đã có trong giỏ, đã cập nhật giấy phép.").replace("{0}", data.name)
                    : wxT("Đã thêm “{0}” vào giỏ hàng.").replace("{0}", data.name));
            }).catch(function () {
                form.submit();          // lỗi mạng → gửi form bình thường
            }).finally(function () {
                if (btn) btn.disabled = false;
            });
        });
    });
});
