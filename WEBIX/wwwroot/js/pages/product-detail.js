// ============================================
// WEBIX — PAGES/PRODUCT-DETAIL.JS
// Chỉ dùng cho: Views/Product/Detail.cshtml
// 1. Xem trước theo thiết bị   2. Tabs   3. Đổi giá theo giấy phép
// 4. Chia sẻ (copy link)   5. Thanh mua nhanh trên điện thoại
// (Yêu thích và ảnh lỗi nằm ở js/components/template-card.js)
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Xem trước: Máy tính / Máy tính bảng / Điện thoại ----------
    //     Có demo thật (iframe): trang demo hiển thị ở đúng bề rộng thiết bị rồi thu nhỏ cho vừa khung
    var screen = document.getElementById("previewScreen");
    var deviceButtons = document.querySelectorAll(".wx-device button");
    var frame = document.querySelector("[data-preview-frame]");
    var DEVICE_WIDTH = { desktop: 1440, tablet: 820, mobile: 390 };
    var device = "desktop";

    function fitFrame() {
        if (!frame) return;
        var w = window.innerWidth < 640 ? DEVICE_WIDTH.mobile : DEVICE_WIDTH[device];   // màn hình nhỏ: luôn xem bản điện thoại
        var scale = screen.clientWidth / w;
        frame.style.width = w + "px";
        frame.style.height = (screen.clientHeight / scale) + "px";
        frame.style.transform = "scale(" + scale + ")";
    }

    deviceButtons.forEach(function (btn) {
        btn.addEventListener("click", function () {
            device = btn.dataset.device;
            screen.classList.toggle("is-tablet", device === "tablet");
            screen.classList.toggle("is-mobile", device === "mobile");
            deviceButtons.forEach(function (b) {
                b.classList.toggle("active", b === btn);
            });
            fitFrame();
        });
    });

    if (frame) {
        new ResizeObserver(fitFrame).observe(screen);   // khung đổi cỡ (đổi thiết bị, xoay màn hình) → tính lại
        frame.addEventListener("load", function () { screen.classList.add("is-live"); });
        fitFrame();
    }

    // ---------- 2. Tabs (hỗ trợ phím mũi tên trái / phải) ----------
    var tabs = Array.from(document.querySelectorAll(".wx-tabs [role=tab]"));

    function selectTab(tab) {
        tabs.forEach(function (t) {
            var on = t === tab;
            t.classList.toggle("active", on);
            t.setAttribute("aria-selected", on);
            t.tabIndex = on ? 0 : -1;

            var panel = document.getElementById(t.getAttribute("aria-controls"));
            panel.hidden = !on;
            panel.classList.toggle("active", on);
        });
    }

    tabs.forEach(function (tab, i) {
        tab.tabIndex = tab.classList.contains("active") ? 0 : -1;

        tab.addEventListener("click", function () {
            selectTab(tab);
        });

        tab.addEventListener("keydown", function (e) {
            var next = null;
            if (e.key === "ArrowRight") next = tabs[(i + 1) % tabs.length];
            if (e.key === "ArrowLeft") next = tabs[(i - 1 + tabs.length) % tabs.length];
            if (next) {
                e.preventDefault();
                selectTab(next);
                next.focus();
            }
        });
    });

    // ---------- 3. Đổi giá khi chọn giấy phép ----------
    var totalEl = document.getElementById("totalPrice");
    var formatVnd = new Intl.NumberFormat("vi-VN");

    document.querySelectorAll("input[name=license]").forEach(function (radio) {
        radio.addEventListener("change", function () {
            totalEl.textContent = formatVnd.format(Number(radio.dataset.price)) + " đ";
        });
    });

    // ---------- 4. Chia sẻ: copy đường dẫn trang ----------
    var shareBtn = document.getElementById("shareBtn");
    if (shareBtn) {
        var shareLabel = shareBtn.querySelector("span");

        shareBtn.addEventListener("click", function () {
            if (navigator.share) {
                navigator.share({ title: document.title, url: location.href }).catch(function () { });
                return;
            }
            navigator.clipboard.writeText(location.href).then(function () {
                shareLabel.textContent = wxT("Đã copy link");
                setTimeout(function () { shareLabel.textContent = wxT("Chia sẻ"); }, 2000);
            });
        });
    }

    // ---------- 5. Thanh mua nhanh: hiện khi đã cuộn qua khung mua hàng ----------
    var mobileBuy = document.querySelector(".wx-mobile-buy");
    var buyBox = document.querySelector(".wx-buy");

    if (mobileBuy && buyBox && "IntersectionObserver" in window) {
        new IntersectionObserver(function (entries) {
            var e = entries[0];
            var passed = !e.isIntersecting && e.boundingClientRect.top < 0;
            mobileBuy.classList.toggle("show", passed);
        }).observe(buyBox);

        // Sản phẩm miễn phí: nút là link tải thẳng, không có data-scroll-buy
        var scrollBuy = mobileBuy.querySelector("[data-scroll-buy]");
        if (scrollBuy) scrollBuy.addEventListener("click", function (e) {
            e.preventDefault();
            buyBox.scrollIntoView({ behavior: "smooth", block: "center" });
        });
    }
});
