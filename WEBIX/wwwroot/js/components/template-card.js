// ============================================
// WEBIX — COMPONENTS/TEMPLATE-CARD.JS
// Dùng chung cho mọi trang có card template hoặc nút yêu thích:
// 1. Yêu thích ♥ (lưu id template trong localStorage, key "wx-wishlist")
// 2. Ảnh lỗi: ẩn ảnh để hiện tên template phía dưới
//
// Nút yêu thích: bất kỳ phần tử nào có class "wx-wish" và data-id="<id template>".
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Yêu thích ----------
    var wishlist = JSON.parse(localStorage.getItem("wx-wishlist") || "[]");

    function renderWish(btn) {
        var on = wishlist.includes(btn.dataset.id);
        var icon = btn.querySelector("i");
        var label = btn.querySelector("[data-wish-label]");

        btn.classList.toggle("active", on);
        if (icon) icon.className = on ? "bi bi-heart-fill" : "bi bi-heart";
        if (label) label.textContent = on ? "Đã yêu thích" : "Yêu thích";
        btn.setAttribute("aria-pressed", on);
        btn.setAttribute("aria-label", on ? "Bỏ khỏi yêu thích" : "Thêm vào yêu thích");
    }

    document.querySelectorAll(".wx-wish").forEach(function (btn) {
        renderWish(btn);

        btn.addEventListener("click", function () {
            var id = btn.dataset.id;
            wishlist = wishlist.includes(id)
                ? wishlist.filter(function (x) { return x !== id; })
                : wishlist.concat(id);
            localStorage.setItem("wx-wishlist", JSON.stringify(wishlist));

            // Cập nhật mọi nút cùng template trên trang
            document.querySelectorAll('.wx-wish[data-id="' + id + '"]').forEach(renderWish);
        });
    });

    // ---------- 2. Ảnh lỗi ----------
    document.querySelectorAll(".wx-thumb img, [data-fallback] img").forEach(function (img) {
        img.addEventListener("error", function () {
            img.remove();
        });
        if (img.complete && img.naturalWidth === 0) {
            img.remove();
        }
    });
});
