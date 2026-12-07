// ============================================
// WEBIX — PAGES/WISHLIST.JS
// Trang Yêu thích: bỏ ♥ trên card → card mờ dần rồi biến mất, cập nhật tổng số,
// hết card thì hiện khung "Chưa có template yêu thích".
// (Bấm ♥ và gọi server do js/components/template-card.js lo.)
// ============================================

document.addEventListener("wx:wish", function (e) {
    if (e.detail.on) return;

    var card = document.querySelector('[data-wl-grid] .wx-card[data-id="' + e.detail.id + '"]');
    if (!card) return;

    var total = document.querySelector("[data-wl-total]");
    if (total) {
        total.textContent = "(" + e.detail.count + ")";
        total.hidden = e.detail.count === 0;
    }

    card.classList.add("is-leaving");
    setTimeout(function () {
        card.remove();
        var grid = document.querySelector("[data-wl-grid]");
        if (grid && !grid.querySelector(".wx-card")) {
            grid.remove();
            document.querySelector("[data-wl-empty]").hidden = false;
        }
    }, 250);
});

// Vừa chuyển danh sách cũ (localStorage) lên server → tải lại để hiện đủ card
document.addEventListener("wx:wish-import", function () {
    location.reload();
});
