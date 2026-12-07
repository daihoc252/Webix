// Mộc Home — Shopify Lite (jQuery)
// 1. Danh sách sản phẩm (sửa mảng PRODUCTS để thay hàng của bạn)
// 2. Lọc theo loại + tìm kiếm
// 3. Giỏ hàng: thêm / tăng giảm / xóa, lưu trong localStorage, tính phí ship

var PRODUCTS = [
    { id: 1, name: "Cốc gốm men lam", maker: "Xưởng Bát Tràng", type: "gom", price: 185000, old: 230000, img: 30 },
    { id: 2, name: "Thớt gỗ me tây", maker: "Mộc Phú Hòa", type: "go", price: 320000, img: 42 },
    { id: 3, name: "Giỏ mây đựng đồ", maker: "Làng Phú Vinh", type: "may", price: 275000, img: 1080 },
    { id: 4, name: "Nến sáp đậu nành — Quế", maker: "Mộc Home", type: "nen", price: 159000, img: 56 },
    { id: 5, name: "Bình hoa gốm thô", maker: "Gốm Chu Đậu", type: "gom", price: 420000, img: 1068 },
    { id: 6, name: "Khay gỗ óc chó", maker: "Mộc Phú Hòa", type: "go", price: 390000, old: 450000, img: 1060 },
    { id: 7, name: "Đèn mây treo trần", maker: "Làng Phú Vinh", type: "may", price: 690000, img: 1008 },
    { id: 8, name: "Nến thơm — Trà xanh", maker: "Mộc Home", type: "nen", price: 159000, img: 63 }
];
var FREE_SHIP = 500000;

$(function () {
    var fmt = function (n) { return n.toLocaleString("vi-VN") + "đ"; };
    var cart = JSON.parse(localStorage.getItem("mh-cart") || "{}");   // { id: số lượng }
    var filter = "all", keyword = "";
    var toast = new bootstrap.Toast(document.getElementById("toast"));

    // ---------- 1. Hiện sản phẩm ----------
    function renderProducts() {
        var list = PRODUCTS.filter(function (p) {
            return (filter === "all" || p.type === filter) &&
                p.name.toLowerCase().indexOf(keyword) >= 0;
        });
        var $box = $("#products").empty();
        list.forEach(function (p) {
            $box.append(
                '<div class="col-6 col-md-4 col-lg-3"><article class="mh-product">' +
                '<div class="mh-product-img">' +
                (p.old ? '<span class="mh-sale">-' + Math.round(100 - p.price * 100 / p.old) + '%</span>' : "") +
                '<img src="https://picsum.photos/id/' + p.img + '/480/600" alt="' + p.name + '" loading="lazy" />' +
                '<button class="mh-add" data-id="' + p.id + '"><i class="bi bi-plus-lg"></i> Thêm vào giỏ</button></div>' +
                '<h3>' + p.name + '</h3><div class="mh-maker">' + p.maker + '</div>' +
                '<div class="mh-price">' + fmt(p.price) + (p.old ? '<del>' + fmt(p.old) + '</del>' : "") + '</div>' +
                '</article></div>');
        });
        $("#noResult").toggleClass("d-none", list.length > 0);
    }

    // ---------- 2. Lọc + tìm ----------
    $(".mh-filters button").on("click", function () {
        $(".mh-filters button").removeClass("active");
        $(this).addClass("active");
        filter = $(this).data("filter");
        renderProducts();
    });
    $(".mh-collection").on("click", function () {
        $('.mh-filters button[data-filter="' + $(this).data("go") + '"]').trigger("click");
    });
    $("#search").on("input", function () {
        keyword = $(this).val().trim().toLowerCase();
        renderProducts();
        if (keyword) document.getElementById("shop").scrollIntoView({ behavior: "smooth" });
    });

    // ---------- 3. Giỏ hàng ----------
    function save() { localStorage.setItem("mh-cart", JSON.stringify(cart)); }

    function renderCart() {
        var $list = $("#cartList").empty(), total = 0, count = 0;
        Object.keys(cart).forEach(function (id) {
            var p = PRODUCTS.find(function (x) { return x.id == id; });
            if (!p) return;
            var qty = cart[id];
            total += p.price * qty; count += qty;
            $list.append(
                '<li><img src="https://picsum.photos/id/' + p.img + '/140/168" alt="" />' +
                '<div class="info"><b>' + p.name + '</b><small class="text-muted">' + fmt(p.price) + '</small><br />' +
                '<div class="mh-qty"><button data-dec="' + id + '" aria-label="Giảm">−</button><span>' + qty + '</span><button data-inc="' + id + '" aria-label="Tăng">+</button></div></div>' +
                '<div class="text-end"><b>' + fmt(p.price * qty) + '</b><button class="mh-remove" data-del="' + id + '">Xóa</button></div></li>');
        });
        $("#cartCount").text(count);
        $("#cartTotal").text(fmt(total));
        $("#cartEmpty").toggle(count === 0);
        $("#checkout").prop("disabled", count === 0);

        var left = FREE_SHIP - total;
        $("#freeShip").html(
            (left > 0 ? "Mua thêm <b>" + fmt(left) + "</b> để được miễn phí giao hàng" : "🎉 Đơn của bạn được <b>miễn phí giao hàng</b>") +
            '<div class="progress"><div class="progress-bar" style="width:' + Math.min(100, total * 100 / FREE_SHIP) + '%"></div></div>');
    }

    function bump() {
        var $c = $("#cartCount").addClass("bump");
        setTimeout(function () { $c.removeClass("bump"); }, 200);
    }

    $(document).on("click", ".mh-add", function () {
        var id = $(this).data("id");
        cart[id] = (cart[id] || 0) + 1;
        save(); renderCart(); bump();
        $("#toastText").text("Đã thêm " + PRODUCTS.find(function (x) { return x.id == id; }).name + " vào giỏ");
        toast.show();
    });
    $(document).on("click", "[data-inc]", function () { cart[$(this).data("inc")]++; save(); renderCart(); });
    $(document).on("click", "[data-dec]", function () {
        var id = $(this).data("dec");
        if (--cart[id] <= 0) delete cart[id];
        save(); renderCart();
    });
    $(document).on("click", "[data-del]", function () { delete cart[$(this).data("del")]; save(); renderCart(); });

    $("#checkout").on("click", function () {
        alert("Demo: nối nút này với trang thanh toán của bạn.");
    });

    $("#newsForm").on("submit", function (e) {
        e.preventDefault();
        $(this).html('<p class="w-100 m-0">Mã của bạn: <b>MOCHOME10</b> 🎁</p>');
    });

    renderProducts();
    renderCart();
});
