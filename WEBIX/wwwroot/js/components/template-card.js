// ============================================
// WEBIX — COMPONENTS/TEMPLATE-CARD.JS
// Dùng chung cho mọi trang có card template hoặc nút yêu thích:
// 1. Yêu thích ♥: bấm → POST /Wishlist/Toggle (server lưu: database nếu đã đăng nhập, cookie nếu chưa)
// 2. Ảnh lỗi: ẩn ảnh để hiện tên template phía dưới
//
// Nút yêu thích: bất kỳ phần tử nào có class "wx-wish" và data-id="<id template>".
// Danh sách ban đầu: <body data-wish-ids="5,7"> (Views/Shared/_Layout.cshtml).
// Bấm xong phát sự kiện "wx:wish" { id, on } trên document (trang Yêu thích dùng để ẩn card).
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Yêu thích ----------
    var wishlist = (document.body.dataset.wishIds || "").split(",").filter(Boolean);
    var tokenInput = document.querySelector("#wx-af input[name=__RequestVerificationToken]");
    var countBadge = document.querySelector("[data-wish-count]");

    function post(url, data) {
        var body = new FormData();
        Object.keys(data).forEach(function (k) {
            [].concat(data[k]).forEach(function (v) { body.append(k, v); });
        });
        return fetch(url, {
            method: "POST",
            body: body,
            headers: { "RequestVerificationToken": tokenInput ? tokenInput.value : "" }
        }).then(function (res) {
            if (!res.ok) throw new Error(res.status);
            return res.json();
        });
    }

    function setCount(n) {
        if (!countBadge) return;
        countBadge.textContent = n;
        countBadge.hidden = n === 0;
    }

    function renderWish(btn) {
        var on = wishlist.includes(btn.dataset.id);
        var icon = btn.querySelector("i");
        var label = btn.querySelector("[data-wish-label]");

        btn.classList.toggle("active", on);
        if (icon) icon.className = on ? "bi bi-heart-fill" : "bi bi-heart";
        if (label) label.textContent = on ? wxT("Đã yêu thích") : wxT("Yêu thích");
        btn.setAttribute("aria-pressed", on);
        btn.setAttribute("aria-label", on ? wxT("Bỏ khỏi yêu thích") : wxT("Thêm vào yêu thích"));
    }

    function renderAll(id) {
        var sel = id ? '.wx-wish[data-id="' + id + '"]' : ".wx-wish";
        document.querySelectorAll(sel).forEach(renderWish);
    }

    function setOn(id, on) {
        wishlist = wishlist.filter(function (x) { return x !== id; });
        if (on) wishlist.unshift(id);
        renderAll(id);
    }

    document.querySelectorAll(".wx-wish").forEach(function (btn) {
        renderWish(btn);

        btn.addEventListener("click", function () {
            var id = btn.dataset.id;
            var wasOn = wishlist.includes(id);
            if (btn.dataset.busy) return;
            btn.dataset.busy = "1";

            setOn(id, !wasOn);   // đổi ngay cho mượt, lỗi thì trả lại như cũ
            post("/Wishlist/Toggle", { id: id }).then(function (data) {
                setOn(id, data.on);
                setCount(data.count);
                document.dispatchEvent(new CustomEvent("wx:wish", { detail: { id: id, on: data.on, count: data.count } }));
            }).catch(function () {
                setOn(id, wasOn);
            }).finally(function () {
                delete btn.dataset.busy;
            });
        });
    });

    // Bản cũ lưu yêu thích trong localStorage "wx-wishlist" → chuyển lên server 1 lần rồi xóa
    var legacy = JSON.parse(localStorage.getItem("wx-wishlist") || "[]");
    if (legacy.length) {
        post("/Wishlist/Import", { ids: legacy }).then(function (data) {
            localStorage.removeItem("wx-wishlist");
            legacy.forEach(function (id) { if (!wishlist.includes(String(id))) wishlist.push(String(id)); });
            renderAll();
            setCount(data.count);
            document.dispatchEvent(new CustomEvent("wx:wish-import"));
        }).catch(function () { /* thử lại lần sau */ });
    }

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
