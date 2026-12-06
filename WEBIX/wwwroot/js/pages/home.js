// ============================================
// WEBIX — PAGES/HOME.JS
// Chỉ dùng cho trang chủ: Views/Home/Index.cshtml
// 1. Phím tắt tìm kiếm   2. Tự sắp xếp khi đổi select
// 3. Chuyển dạng lưới / danh sách
// (Yêu thích và ảnh lỗi nằm ở js/components/template-card.js)
// ============================================

document.addEventListener("DOMContentLoaded", function () {

    // ---------- 1. Tìm kiếm ----------
    var searchInput = document.querySelector(".wx-search input[name='q']");

    if (searchInput) {
        // Nhấn "/" để nhảy vào ô tìm kiếm
        document.addEventListener("keydown", function (e) {
            var typing = ["INPUT", "TEXTAREA", "SELECT"].includes(document.activeElement.tagName);
            if (e.key === "/" && !typing) {
                e.preventDefault();
                searchInput.focus();
                searchInput.select();
            }
        });

        // Nhấn Esc: xóa chữ; nếu đang lọc theo từ khóa thì tải lại danh sách đầy đủ
        searchInput.addEventListener("keydown", function (e) {
            if (e.key !== "Escape") return;

            var hadQuery = new URLSearchParams(window.location.search).get("q");
            searchInput.value = "";
            if (hadQuery) {
                searchInput.form.submit();
            } else {
                searchInput.blur();
            }
        });
    }

    // ---------- 2. Sắp xếp: đổi lựa chọn là gửi form luôn ----------
    var sortSelect = document.getElementById("sort");
    if (sortSelect) {
        sortSelect.addEventListener("change", function () {
            sortSelect.form.submit();
        });
    }

    // ---------- 3. Dạng lưới / danh sách (nhớ lựa chọn) ----------
    var grid = document.getElementById("productGrid");
    var viewButtons = document.querySelectorAll(".wx-view-toggle button");

    function setView(view) {
        if (!grid) return;
        grid.classList.toggle("is-list", view === "list");
        viewButtons.forEach(function (b) {
            b.classList.toggle("active", b.dataset.view === view);
        });
        localStorage.setItem("wx-view", view);
    }

    viewButtons.forEach(function (btn) {
        btn.addEventListener("click", function () {
            setView(btn.dataset.view);
        });
    });
    setView(localStorage.getItem("wx-view") || "grid");
});
