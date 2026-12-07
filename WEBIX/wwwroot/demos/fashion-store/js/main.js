// LUNE — Fashion Store (JavaScript thuần, không thư viện)
// 1. Hiện sản phẩm + lọc   2. Xem nhanh (chọn màu, size)   3. Túi đồ   4. Menu mobile

var ITEMS = [
    { id: 1, name: "Áo sơ mi linen oversize", cat: "ao", price: 890000, imgs: [1005, 64], colors: ["#f1ebe1", "#2d2a26"], tag: "Mới" },
    { id: 2, name: "Váy dài cổ vuông", cat: "vay", price: 1290000, imgs: [65, 1027], colors: ["#c9a27e", "#6b4f3a"] },
    { id: 3, name: "Quần ống rộng lưng cao", cat: "quan", price: 990000, imgs: [22, 1001], colors: ["#2d2a26", "#a49c90"] },
    { id: 4, name: "Áo len cổ lọ", cat: "ao", price: 1150000, imgs: [1025, 1005], colors: ["#e8dccb", "#7b2e2e", "#2d2a26"], tag: "Bán chạy" },
    { id: 5, name: "Chân váy xếp ly", cat: "vay", price: 790000, imgs: [1011, 65], colors: ["#3c4a3e", "#2d2a26"] },
    { id: 6, name: "Áo khoác dạ dáng dài", cat: "ao", price: 2490000, imgs: [91, 22], colors: ["#b59b7c", "#2d2a26"], tag: "Mới" },
    { id: 7, name: "Quần tây suông", cat: "quan", price: 890000, imgs: [26, 21], colors: ["#d9cfc1", "#2d2a26"] },
    { id: 8, name: "Váy hai dây lụa", cat: "vay", price: 1090000, imgs: [1027, 64], colors: ["#e7c9b5", "#1f2a3a"] }
];
var CAT = { ao: "Áo", vay: "Váy", quan: "Quần" };

document.addEventListener("DOMContentLoaded", function () {
    var $ = function (s, r) { return (r || document).querySelector(s); };
    var $$ = function (s, r) { return Array.from((r || document).querySelectorAll(s)); };
    var money = function (n) { return n.toLocaleString("vi-VN") + "đ"; };
    var img = function (id, w, h) { return "https://picsum.photos/id/" + id + "/" + w + "/" + h; };

    // ---------- 1. Sản phẩm ----------
    var grid = $("[data-grid]");
    function render(cat) {
        grid.innerHTML = ITEMS.filter(function (p) { return cat === "all" || p.cat === cat; }).map(function (p) {
            return '<article class="fs-item" data-id="' + p.id + '" tabindex="0">' +
                '<div class="fs-item-img">' + (p.tag ? "<span>" + p.tag + "</span>" : "") +
                '<img src="' + img(p.imgs[0], 600, 800) + '" alt="' + p.name + '" loading="lazy" />' +
                '<img src="' + img(p.imgs[1], 600, 800) + '" alt="" loading="lazy" />' +
                "<em>Xem nhanh</em></div>" +
                "<h3>" + p.name + "</h3><p>" + money(p.price) + "</p>" +
                '<div class="fs-dots">' + p.colors.map(function (c) { return '<i style="background:' + c + '"></i>'; }).join("") + "</div></article>";
        }).join("");
    }
    $$(".fs-tabs button").forEach(function (b) {
        b.addEventListener("click", function () {
            $$(".fs-tabs button").forEach(function (x) { x.classList.remove("active"); x.setAttribute("aria-selected", "false"); });
            b.classList.add("active"); b.setAttribute("aria-selected", "true");
            render(b.dataset.cat);
        });
    });
    render("all");

    // ---------- 2. Xem nhanh ----------
    var dlg = $("[data-quick]"), current = null, size = null, color = null;
    var addBtn = $("[data-qv-add]"), hint = $("[data-qv-hint]");

    function openQuick(id) {
        current = ITEMS.find(function (p) { return p.id == id; });
        size = null; color = current.colors[0];
        $("[data-qv-img]").src = img(current.imgs[0], 700, 930);
        $("[data-qv-img]").alt = current.name;
        $("[data-qv-cat]").textContent = CAT[current.cat];
        $("[data-qv-name]").textContent = current.name;
        $("[data-qv-price]").textContent = money(current.price);
        $("[data-qv-colors]").innerHTML = current.colors.map(function (c, i) {
            return '<button style="background:' + c + '" data-color="' + c + '" class="' + (i ? "" : "active") + '" aria-label="Màu ' + (i + 1) + '"></button>';
        }).join("");
        $$("[data-qv-sizes] button").forEach(function (b) { b.classList.remove("active"); });
        addBtn.disabled = true; hint.textContent = "Chọn size để thêm vào túi";
        dlg.showModal();
    }
    grid.addEventListener("click", function (e) { var it = e.target.closest(".fs-item"); if (it) openQuick(it.dataset.id); });
    grid.addEventListener("keydown", function (e) { if (e.key === "Enter" && e.target.classList.contains("fs-item")) openQuick(e.target.dataset.id); });
    $("[data-quick-close]").addEventListener("click", function () { dlg.close(); });
    dlg.addEventListener("click", function (e) { if (e.target === dlg) dlg.close(); });

    $("[data-qv-colors]").addEventListener("click", function (e) {
        var b = e.target.closest("button"); if (!b) return;
        $$("[data-qv-colors] button").forEach(function (x) { x.classList.remove("active"); });
        b.classList.add("active"); color = b.dataset.color;
    });
    $("[data-qv-sizes]").addEventListener("click", function (e) {
        var b = e.target.closest("button"); if (!b || b.disabled) return;
        $$("[data-qv-sizes] button").forEach(function (x) { x.classList.remove("active"); });
        b.classList.add("active"); size = b.textContent;
        addBtn.disabled = false; hint.textContent = "Size " + size + " — còn hàng";
    });

    // ---------- 3. Túi đồ ----------
    var bag = JSON.parse(localStorage.getItem("lune-bag") || "[]");
    var bagEl = $("[data-bag]"), overlay = $("[data-overlay]");

    function renderBag() {
        $("[data-bag-list]").innerHTML = bag.map(function (b, i) {
            var p = ITEMS.find(function (x) { return x.id === b.id; });
            return '<li><img src="' + img(p.imgs[0], 150, 200) + '" alt="" /><div><b>' + p.name + "</b>" +
                "<small>Size " + b.size + ' · <i style="display:inline-block;width:10px;height:10px;border-radius:50%;background:' + b.color + '"></i></small>' +
                '<button data-remove="' + i + '">Xóa</button></div><span>' + money(p.price) + "</span></li>";
        }).join("");
        var total = bag.reduce(function (s, b) { return s + ITEMS.find(function (x) { return x.id === b.id; }).price; }, 0);
        $("[data-bag-total]").textContent = money(total);
        $("[data-bag-count]").textContent = bag.length;
        $("[data-bag-empty]").hidden = bag.length > 0;
        localStorage.setItem("lune-bag", JSON.stringify(bag));
    }
    function toggleBag(open) {
        bagEl.classList.toggle("open", open); overlay.classList.toggle("show", open);
        bagEl.setAttribute("aria-hidden", !open);
    }
    addBtn.addEventListener("click", function () {
        bag.push({ id: current.id, size: size, color: color });
        renderBag(); dlg.close(); toggleBag(true);
    });
    $("[data-bag-list]").addEventListener("click", function (e) {
        var b = e.target.closest("[data-remove]"); if (!b) return;
        bag.splice(Number(b.dataset.remove), 1); renderBag();
    });
    $("[data-bag-open]").addEventListener("click", function () { toggleBag(true); });
    $("[data-bag-close]").addEventListener("click", function () { toggleBag(false); });
    overlay.addEventListener("click", function () { toggleBag(false); });
    document.addEventListener("keydown", function (e) { if (e.key === "Escape") toggleBag(false); });
    renderBag();

    // ---------- 4. Menu mobile + đăng ký ----------
    var menuBtn = $("[data-menu-toggle]"), menu = $("[data-menu]");
    menuBtn.addEventListener("click", function () {
        var open = menu.classList.toggle("open");
        menuBtn.setAttribute("aria-expanded", open);
    });
    $$("[data-menu] a").forEach(function (a) { a.addEventListener("click", function () { menu.classList.remove("open"); }); });

    $("[data-news]").addEventListener("submit", function (e) {
        e.preventDefault();
        e.target.outerHTML = "<p>Cảm ơn bạn! Hẹn gặp ở bộ sưu tập tiếp theo.</p>";
    });
});
