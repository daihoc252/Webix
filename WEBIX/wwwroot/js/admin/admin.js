// ============================================
// WEBIX — ADMIN/ADMIN.JS
// Dùng chung cho mọi trang quản trị (nạp trong Areas/Admin/Views/Shared/_Layout.cshtml)
// 1. Mở / đóng sidebar trên điện thoại
// 2. Đóng thông báo, tự ẩn sau 5 giây
// 3. Tìm kiếm + lọc bảng ngay trên trình duyệt  (bảng có data-filter-table)
// 4. Xem trước ảnh khi nhập link ảnh             (ô có data-image-preview)
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Sidebar ----------
    var body = document.body;

    document.querySelectorAll("[data-open-sidebar]").forEach(function (btn) {
        btn.addEventListener("click", function () { body.classList.add("side-open"); });
    });
    document.querySelectorAll("[data-close-sidebar]").forEach(function (el) {
        el.addEventListener("click", function () { body.classList.remove("side-open"); });
    });
    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") body.classList.remove("side-open");
    });

    // ---------- 2. Thông báo ----------
    var flash = document.querySelector(".wx-flash");
    if (flash) {
        var hide = function () {
            flash.style.opacity = "0";
            setTimeout(function () { flash.remove(); }, 300);
        };
        flash.querySelector("[data-close-flash]").addEventListener("click", hide);
        setTimeout(hide, 5000);
    }

    // ---------- 3. Tìm kiếm + lọc bảng ----------
    //   <input data-table-search="#productTable">
    //   <select data-table-filter="#productTable" data-filter-key="category">
    //   <tr data-search="tên mô tả..." data-category="Blog">
    document.querySelectorAll("table[data-filter-table]").forEach(function (table) {
        var id = "#" + table.id;
        var search = document.querySelector('[data-table-search="' + id + '"]');
        var filters = document.querySelectorAll('[data-table-filter="' + id + '"]');
        var counter = document.querySelector('[data-table-count="' + id + '"]');
        var empty = table.querySelector(".wx-table-empty-row");
        var rows = Array.from(table.querySelectorAll("tbody tr[data-search]"));

        function apply() {
            var q = (search ? search.value : "").trim().toLowerCase();
            var shown = 0;

            rows.forEach(function (row) {
                var ok = !q || row.dataset.search.toLowerCase().includes(q);
                filters.forEach(function (f) {
                    if (f.value && row.dataset[f.dataset.filterKey] !== f.value) ok = false;
                });
                row.hidden = !ok;
                if (ok) shown++;
            });

            if (counter) counter.textContent = shown + " / " + rows.length + " " + (counter.dataset.countLabel || "sản phẩm");
            if (empty) empty.hidden = shown !== 0;
        }

        // Chọn sẵn bộ lọc theo link, ví dụ /Admin/Products?category=Blog
        var params = new URLSearchParams(location.search);
        filters.forEach(function (f) {
            var v = params.get(f.dataset.filterKey);
            if (v) f.value = v;
        });

        if (search) search.addEventListener("input", apply);
        filters.forEach(function (f) { f.addEventListener("change", apply); });
        apply();
    });

    // ---------- 4. Xem trước ảnh ----------
    //   <input data-image-preview="#preview">   <div id="preview" class="wx-image-preview">
    document.querySelectorAll("[data-image-preview]").forEach(function (input) {
        var box = document.querySelector(input.dataset.imagePreview);
        if (!box) return;
        var placeholder = box.innerHTML;

        function render() {
            var url = input.value.trim();
            if (!url) { box.innerHTML = placeholder; return; }

            var img = new Image();
            img.alt = "Xem trước ảnh";
            img.onload = function () { box.innerHTML = ""; box.appendChild(img); };
            img.onerror = function () { box.innerHTML = "Không tải được ảnh từ link này"; };
            img.src = url;
        }

        input.addEventListener("change", render);
        input.addEventListener("blur", render);
        render();
    });

    // ===== 5. HỎI LẠI TRƯỚC KHI GỬI FORM =====
    // <form data-confirm="Bạn chắc chứ?"> → hiện hộp xác nhận, bấm Hủy thì không gửi
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            if (!window.confirm(form.dataset.confirm)) e.preventDefault();
        });
    });
});
