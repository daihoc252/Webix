// ============================================
// WEBIX — ADMIN/CHAT-NOTIFY.JS
// Chạy ở mọi trang admin (trừ /Admin/Chat) cho nhân viên tư vấn:
// 1. Kết nối SignalR → nhân viên được tính là "đang trực tuyến" với khách
// 2. Khách nhắn tin mới → cập nhật số trên menu "Chat trực tuyến" + hiện thông báo nhỏ
// ============================================

document.addEventListener("DOMContentLoaded", function () {
    var badge = document.querySelector("[data-chat-side-badge]");
    if (!badge || !window.signalR) return;

    // Các hội thoại đang có tin chưa đọc (server ghi sẵn vào data-unread-ids)
    var unreadIds = new Set((badge.dataset.unreadIds || "").split(",").filter(Boolean).map(Number));
    var toastTimer = null;

    function updateBadge() {
        badge.textContent = unreadIds.size;
        badge.hidden = unreadIds.size === 0;
    }

    function showToast(summary) {
        var old = document.querySelector(".wx-toast");
        if (old) old.remove();

        var toast = document.createElement("a");
        toast.className = "wx-toast";
        toast.href = "/Admin/Chat?id=" + summary.id;
        toast.setAttribute("role", "status");

        var icon = document.createElement("i");
        icon.className = "bi bi-chat-dots-fill";
        var text = document.createElement("div");
        var title = document.createElement("strong");
        title.textContent = summary.name + " nhắn tin";
        var body = document.createElement("span");
        body.textContent = summary.lastMessage || "";
        text.appendChild(title);
        text.appendChild(body);
        toast.appendChild(icon);
        toast.appendChild(text);
        document.body.appendChild(toast);

        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { toast.remove(); }, 6000);
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/chat")
        .withAutomaticReconnect()
        .build();

    connection.on("ConversationUpdated", function (summary) {
        if (summary.unread > 0) unreadIds.add(summary.id);
        else unreadIds.delete(summary.id);
        updateBadge();

        // Tin mới nhất là của khách → báo cho nhân viên
        if (summary.unread > 0 && !summary.lastFromStaff) showToast(summary);
    });

    connection.start().catch(function () { /* không kết nối được: bỏ qua, trang vẫn dùng bình thường */ });
});
