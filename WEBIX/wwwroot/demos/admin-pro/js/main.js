// Admin Pro
// 1. Biểu đồ (Chart.js)   2. Bảng đơn hàng + lọc + tìm   3. Sáng / tối   4. Xuất CSV   5. Phím "/" để tìm

var ORDERS = [
    { code: "#1048", name: "Lê Hoa", date: "12/12/2026", total: 1250000, status: "paid" },
    { code: "#1047", name: "Phạm Tuấn", date: "12/12/2026", total: 480000, status: "pending" },
    { code: "#1046", name: "Ngô Mai", date: "11/12/2026", total: 2190000, status: "paid" },
    { code: "#1045", name: "Đặng Khôi", date: "11/12/2026", total: 320000, status: "cancel" },
    { code: "#1044", name: "Vũ Thảo", date: "10/12/2026", total: 875000, status: "paid" },
    { code: "#1043", name: "Bùi Long", date: "10/12/2026", total: 1540000, status: "pending" },
    { code: "#1042", name: "Hồ Ngân", date: "09/12/2026", total: 690000, status: "paid" }
];
var STATUS = { paid: ["Đã thanh toán", "s-paid"], pending: ["Chờ xử lý", "s-pending"], cancel: ["Đã hủy", "s-cancel"] };
var AVATAR = [["#e0e7ff", "#4338ca"], ["#dcfce7", "#166534"], ["#fce7f3", "#9d174d"], ["#fef3c7", "#92400e"], ["#e0f2fe", "#075985"]];

document.addEventListener("DOMContentLoaded", function () {
    var money = function (n) { return n.toLocaleString("vi-VN") + "đ"; };
    var css = function (v) { return getComputedStyle(document.documentElement).getPropertyValue(v).trim(); };
    var toast = new bootstrap.Toast(document.getElementById("toast"));
    function notify(text) { document.getElementById("toastText").textContent = text; toast.show(); }

    // ---------- 1. Biểu đồ ----------
    var months = ["T1", "T2", "T3", "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "T12"];
    var thisYear = [120, 135, 128, 162, 178, 171, 196, 210, 205, 228, 241, 248];
    var lastYear = [98, 104, 112, 118, 130, 126, 140, 151, 149, 160, 172, 181];

    var revenue = new Chart(document.getElementById("revenueChart"), {
        type: "line",
        data: {
            labels: months,
            datasets: [
                { label: "Năm nay", data: thisYear, borderColor: "#4f46e5", backgroundColor: "rgba(79,70,229,.12)", fill: true, tension: .4, borderWidth: 2.5, pointRadius: 0, pointHoverRadius: 5 },
                { label: "Năm trước", data: lastYear, borderColor: "#cbd5e1", borderDash: [6, 6], tension: .4, borderWidth: 2, pointRadius: 0 }
            ]
        },
        options: {
            maintainAspectRatio: false,
            interaction: { mode: "index", intersect: false },
            plugins: { legend: { display: false }, tooltip: { callbacks: { label: function (c) { return c.dataset.label + ": " + c.parsed.y + " triệu"; } } } },
            scales: { x: { grid: { display: false } }, y: { ticks: { callback: function (v) { return v + "tr"; } } } }
        }
    });

    var channel = new Chart(document.getElementById("channelChart"), {
        type: "doughnut",
        data: { labels: ["Website", "Sàn TMĐT", "Cửa hàng", "Mạng xã hội"], datasets: [{ data: [48, 32, 14, 6], backgroundColor: ["#4f46e5", "#0ea5e9", "#10b981", "#f59e0b"], borderWidth: 0 }] },
        options: { maintainAspectRatio: false, cutout: "72%", plugins: { legend: { display: false } } }
    });

    function themeCharts() {
        Chart.defaults.color = css("--ap-muted");
        [revenue, channel].forEach(function (ch) {
            if (ch.options.scales && ch.options.scales.y) ch.options.scales.y.grid = { color: css("--ap-line") };
            ch.update();
        });
    }

    // Đổi khoảng thời gian: số liệu mẫu được nhân hệ số để thấy biểu đồ thay đổi
    document.getElementById("range").addEventListener("change", function () {
        var k = { 7: .3, 30: 1, 90: 2.6 }[this.value];
        revenue.data.datasets[0].data = thisYear.map(function (v, i) { return Math.round(v * k * (0.9 + (i % 3) * .07)); });
        revenue.data.datasets[1].data = lastYear.map(function (v) { return Math.round(v * k); });
        revenue.update();
        document.querySelector('[data-kpi="revenue"]').textContent = (248.5 * k).toFixed(1).replace(".", ",") + " tr";
        document.querySelector('[data-kpi="orders"]').textContent = Math.round(1284 * k).toLocaleString("vi-VN");
    });

    // ---------- 2. Bảng đơn hàng ----------
    var filter = "all", keyword = "";
    function renderOrders() {
        var rows = ORDERS.filter(function (o) {
            return (filter === "all" || o.status === filter) &&
                (o.name + o.code).toLowerCase().indexOf(keyword) >= 0;
        });
        document.getElementById("orders").innerHTML = rows.length ? rows.map(function (o, i) {
            var a = AVATAR[i % AVATAR.length];
            var initials = o.name.split(" ").map(function (w) { return w[0]; }).join("").slice(-2);
            return "<tr><td><b>" + o.code + '</b></td><td><div class="ap-cust"><span style="--bg:' + a[0] + ";--fg:" + a[1] + '">' + initials + "</span>" + o.name + "</div></td>" +
                "<td>" + o.date + '</td><td class="text-end fw-semibold">' + money(o.total) + '</td><td><span class="ap-status ' + STATUS[o.status][1] + '">' + STATUS[o.status][0] + "</span></td></tr>";
        }).join("") : '<tr><td colspan="5" class="text-center ap-muted py-4">Không có đơn hàng phù hợp</td></tr>';
    }
    document.querySelectorAll(".ap-seg .btn").forEach(function (b) {
        b.addEventListener("click", function () {
            document.querySelectorAll(".ap-seg .btn").forEach(function (x) { x.classList.remove("active"); });
            b.classList.add("active"); filter = b.dataset.status; renderOrders();
        });
    });
    var search = document.getElementById("globalSearch");
    search.addEventListener("input", function () { keyword = search.value.trim().toLowerCase(); renderOrders(); });
    renderOrders();

    // ---------- 3. Sáng / tối ----------
    var html = document.documentElement, themeBtn = document.getElementById("themeBtn");
    function applyTheme(t) {
        html.setAttribute("data-bs-theme", t);
        themeBtn.innerHTML = t === "dark" ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon"></i>';
        localStorage.setItem("ap-theme", t);
        themeCharts();
    }
    applyTheme(localStorage.getItem("ap-theme") || "light");
    themeBtn.addEventListener("click", function () { applyTheme(html.getAttribute("data-bs-theme") === "dark" ? "light" : "dark"); });

    // ---------- 4. Xuất CSV ----------
    document.getElementById("exportBtn").addEventListener("click", function () {
        var csv = "﻿Mã đơn,Khách hàng,Ngày,Tổng,Trạng thái\n" + ORDERS.map(function (o) {
            return [o.code, o.name, o.date, o.total, STATUS[o.status][0]].join(",");
        }).join("\n");
        var a = document.createElement("a");
        a.href = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
        a.download = "don-hang.csv";
        a.click();
        notify("Đã xuất " + ORDERS.length + " đơn hàng ra file CSV");
    });

    // ---------- 5. Phím tắt ----------
    document.addEventListener("keydown", function (e) {
        if (e.key === "/" && document.activeElement !== search) { e.preventDefault(); search.focus(); }
    });
});
