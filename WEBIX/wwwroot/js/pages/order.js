// ============================================
// WEBIX — PAGES/ORDER.JS
// Trang đặt hàng thành công + chi tiết đơn: nút "Chép" số tài khoản, số tiền, nội dung chuyển khoản.
// ============================================

document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-copy]");
    if (!btn) return;

    var text = btn.dataset.copy;
    var done = function () {
        btn.textContent = wxT("Đã chép");
        btn.classList.add("copied");
        setTimeout(function () {
            btn.textContent = wxT("Chép");
            btn.classList.remove("copied");
        }, 1500);
    };

    if (navigator.clipboard && window.isSecureContext) {
        navigator.clipboard.writeText(text).then(done);
    } else {
        // http thường (không phải https/localhost): dùng cách cũ
        var input = document.createElement("textarea");
        input.value = text;
        input.style.position = "fixed";
        input.style.opacity = "0";
        document.body.appendChild(input);
        input.select();
        document.execCommand("copy");
        input.remove();
        done();
    }
});

// Hỏi lại trước khi hủy đơn (form[data-confirm])
document.addEventListener("submit", function (e) {
    var msg = e.target.dataset && e.target.dataset.confirm;
    if (msg && !confirm(msg)) e.preventDefault();
});

// Chờ tiền vào: hỏi server mỗi 5 giây (Order/Status), ngân hàng báo tiền vào là tải lại trang
// để khách thấy ngay "Hoàn tất" + link tải, không phải tự bấm F5.
(function () {
    var panel = document.querySelector("[data-order-poll]");
    var live = document.querySelector("[data-order-live]");
    if (!panel || !live) return;

    var code = panel.dataset.orderPoll;
    var tries = 0;
    var timer = setInterval(function () {
        if (document.hidden) return;              // tab ẩn thì nghỉ, đỡ tốn request
        if (++tries > 360) { clearInterval(timer); return; }   // tối đa ~30 phút

        fetch("/Order/Status/" + encodeURIComponent(code), { headers: { "Accept": "application/json" } })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                if (!data || data.status === "Pending") return;
                clearInterval(timer);
                live.classList.add("is-done");
                live.textContent = wxT("Đã nhận tiền! Đang cập nhật đơn...");
                setTimeout(function () { location.reload(); }, 900);
            })
            .catch(function () { });
    }, 5000);
})();
