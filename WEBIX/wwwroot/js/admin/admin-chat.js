// ============================================
// WEBIX — ADMIN/ADMIN-CHAT.JS
// Trang /Admin/Chat: nhân viên trả lời khách realtime qua SignalR (Hubs/ChatHub.cs).
//
// 1. Danh sách hội thoại: lọc Đang mở / Đã đóng, tìm kiếm, số tin chưa đọc
// 2. Khung chat: mở hội thoại, gửi trả lời, "khách đang gõ"
// 3. Nhận sự kiện từ server: tin mới, hội thoại thay đổi
// ============================================

document.addEventListener("DOMContentLoaded", function () {
    var app = document.querySelector("[data-chatapp]");
    if (!app || !window.signalR) return;

    var $ = function (sel) { return app.querySelector(sel); };
    var listEl = $("[data-conv-list]");
    var emptyEl = $("[data-conv-empty]");
    var searchEl = $("[data-conv-search]");
    var placeholder = $("[data-room-placeholder]");
    var room = $("[data-room-main]");
    var roomName = $("[data-room-name]");
    var roomMeta = $("[data-room-meta]");
    var roomAvatar = $("[data-room-avatar]");
    var roomProfile = $("[data-room-profile]");
    var roomClose = $("[data-room-close]");
    var roomBody = $("[data-room-body]");
    var roomList = $("[data-room-messages]");
    var roomTyping = $("[data-room-typing]");
    var form = $("[data-room-form]");
    var input = $("[data-room-input]");
    var sendBtn = $("[data-room-send]");
    var imageBtn = $("[data-room-image]");
    var fileInput = $("[data-room-file]");
    var preview = $("[data-room-preview]");
    var previewImg = $("[data-room-preview-img]");
    var errorBox = $("[data-room-error]");
    var pendingFile = null;
    var connStatus = document.querySelector("[data-conn-status]");
    var sideBadge = document.querySelector("[data-chat-side-badge]");
    var canViewCustomers = app.dataset.canViewCustomers === "true";

    var conversations = new Map();
    JSON.parse(document.getElementById("chatData").textContent).forEach(function (c) {
        conversations.set(c.id, c);
    });

    var activeId = null;
    var filter = "Open";
    var typingTimer = null;
    var lastTypingSent = 0;
    var baseTitle = document.title;


    // ---------- Tiện ích ----------
    function formatTime(value) {
        var d = new Date(value);
        var today = new Date();
        return d.toDateString() === today.toDateString()
            ? d.toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })
            : d.toLocaleDateString("vi-VN", { day: "2-digit", month: "2-digit" });
    }

    function initial(name) { return (name || "?").trim().charAt(0).toUpperCase(); }

    // Avatar khách: có ảnh (khách có tài khoản) thì hiện ảnh, không thì chữ cái đầu
    function fillAvatar(target, c) {
        target.textContent = "";
        target.classList.toggle("has-img", !!c.avatar);
        if (c.avatar) {
            var img = el("img");
            img.src = c.avatar;
            img.alt = "";
            target.appendChild(img);
        } else {
            target.textContent = initial(c.name);
        }
        return target;
    }

    function el(tag, className, text) {
        var e = document.createElement(tag);
        if (className) e.className = className;
        if (text != null) e.textContent = text;     // textContent: an toàn với nội dung khách nhập
        return e;
    }


    // ---------- 1. Danh sách hội thoại ----------
    function renderList() {
        var q = searchEl.value.trim().toLowerCase();
        var items = Array.from(conversations.values())
            .filter(function (c) { return !filter || c.status === filter; })
            .filter(function (c) { return !q || (c.name + " " + (c.email || "")).toLowerCase().includes(q); })
            .sort(function (a, b) { return new Date(b.lastAt) - new Date(a.lastAt); });

        listEl.innerHTML = "";
        items.forEach(function (c) {
            var li = el("li");
            var btn = el("button", "wx-conv" + (c.id === activeId ? " active" : "") + (c.unread ? " has-unread" : ""));
            btn.type = "button";
            btn.dataset.id = c.id;

            btn.appendChild(fillAvatar(el("span", "wx-avatar"), c));

            var text = el("span", "wx-conv-text");
            var top = el("span", "wx-conv-top");
            top.appendChild(el("strong", null, c.name));
            top.appendChild(el("time", null, formatTime(c.lastAt)));
            text.appendChild(top);

            var previewText = (c.lastFromStaff ? "Bạn: " : "") + (c.lastMessage || "");
            text.appendChild(el("small", null, previewText));
            btn.appendChild(text);

            if (c.unread) btn.appendChild(el("em", "wx-conv-unread", c.unread));

            li.appendChild(btn);
            listEl.appendChild(li);
        });

        emptyEl.hidden = items.length > 0;
        updateUnreadTotals();
    }

    // Số hội thoại có tin chưa đọc → huy hiệu ở sidebar + tiêu đề tab trình duyệt
    function updateUnreadTotals() {
        var n = Array.from(conversations.values()).filter(function (c) { return c.unread > 0; }).length;
        document.title = n ? "(" + n + ") " + baseTitle : baseTitle;
        if (sideBadge) {
            sideBadge.textContent = n;
            sideBadge.hidden = n === 0;
        }
    }

    listEl.addEventListener("click", function (e) {
        var btn = e.target.closest(".wx-conv");
        if (btn) openConversation(parseInt(btn.dataset.id, 10));
    });

    searchEl.addEventListener("input", renderList);

    app.querySelectorAll("[data-conv-filter]").forEach(function (tab) {
        tab.addEventListener("click", function () {
            filter = tab.dataset.convFilter;
            app.querySelectorAll("[data-conv-filter]").forEach(function (t) {
                t.classList.toggle("active", t === tab);
                t.setAttribute("aria-selected", t === tab ? "true" : "false");
            });
            renderList();
        });
    });


    // ---------- 2. Khung chat ----------
    function renderHeader() {
        var c = conversations.get(activeId);
        if (!c) return;

        roomName.textContent = c.name;
        fillAvatar(roomAvatar, c);

        var meta = [c.email || "Không để lại email", c.isGuest ? "Khách vãng lai" : "Có tài khoản"];
        if (c.staffName) meta.push("Phụ trách: " + c.staffName);
        roomMeta.textContent = meta.join(" · ");

        roomProfile.hidden = c.isGuest || !canViewCustomers;
        if (!c.isGuest) roomProfile.href = "/Admin/Customers/Details/" + c.userId;

        var closed = c.status === "Closed";
        roomClose.innerHTML = closed
            ? '<i class="bi bi-arrow-counterclockwise"></i> <span>Mở lại</span>'
            : '<i class="bi bi-check2-circle"></i> <span>Kết thúc</span>';
        room.classList.toggle("is-closed", closed);
    }

    function renderMessage(m) {
        var li = el("li", "wx-room-msg " + (m.fromStaff ? "from-staff" : "from-customer"));
        li.dataset.id = m.id;
        if (m.imageUrl) {
            var a = el("a", "wx-room-img");
            a.href = m.imageUrl;
            a.target = "_blank";
            a.rel = "noopener";
            var img = el("img");
            img.src = m.imageUrl;
            img.alt = "Ảnh trong tin nhắn";
            img.addEventListener("load", scrollToBottom);
            a.appendChild(img);
            li.appendChild(a);
        }
        if (m.content) li.appendChild(el("p", null, m.content));
        var meta = (m.fromStaff && m.staffName ? m.staffName + " · " : "") +
            new Date(m.createdAt).toLocaleString("vi-VN", { hour: "2-digit", minute: "2-digit", day: "2-digit", month: "2-digit" });
        li.appendChild(el("time", null, meta));
        return li;
    }

    function scrollToBottom() { roomBody.scrollTop = roomBody.scrollHeight; }

    function openConversation(id) {
        activeId = id;
        placeholder.hidden = true;
        room.hidden = false;
        app.classList.add("room-open");          // màn hình nhỏ: ẩn danh sách, hiện khung chat
        roomTyping.hidden = true;
        roomList.innerHTML = "";
        clearImage();
        showError("");
        renderHeader();
        renderList();
        history.replaceState(null, "", "?id=" + id);

        connection.invoke("OpenConversation", id).then(function (messages) {
            if (activeId !== id) return;
            roomList.innerHTML = "";
            messages.forEach(function (m) { roomList.appendChild(renderMessage(m)); });
            scrollToBottom();
            input.focus();
        });
    }

    $("[data-room-back]").addEventListener("click", function () {
        app.classList.remove("room-open");
    });

    roomClose.addEventListener("click", function () {
        var c = conversations.get(activeId);
        if (c) connection.invoke("SetClosed", activeId, c.status !== "Closed");
    });

    function showError(text) {
        errorBox.textContent = text || "";
        errorBox.hidden = !text;
    }

    function uploadImage(file) {
        var data = new FormData();
        data.append("file", file);
        return fetch("/Chat/Upload", { method: "POST", body: data }).then(function (res) {
            return res.json().catch(function () { return {}; }).then(function (json) {
                if (!res.ok) throw new Error(json.error || "Không tải được ảnh lên.");
                return json.url;
            });
        });
    }

    function send() {
        var text = input.value.trim();
        var file = pendingFile;
        if ((!text && !file) || !activeId) return;
        sendBtn.disabled = true;
        showError("");

        (file ? uploadImage(file) : Promise.resolve(null)).then(function (imageUrl) {
            return connection.invoke("SendFromStaff", activeId, text, imageUrl);
        }).then(function () {
            input.value = "";
            autoGrow();
            clearImage();
        }).catch(function (err) {
            var msg = (err && err.message) || "";
            showError(msg.indexOf("HubException:") >= 0 ? msg.split("HubException:")[1].trim()
                : msg.indexOf("ảnh") >= 0 ? msg : "Gửi không được, kiểm tra kết nối rồi thử lại.");
        }).finally(function () {
            sendBtn.disabled = false;
            input.focus();
        });
    }

    // Ảnh: chọn hoặc dán (Ctrl + V) → xem trước → Gửi
    function pickImage(file) {
        if (!file) return;
        if (!/^image\/(jpeg|png|gif|webp)$/.test(file.type)) { showError("Chỉ gửi được ảnh JPG, PNG, GIF hoặc WEBP."); return; }
        if (file.size > 3 * 1024 * 1024) { showError("Ảnh tối đa 3 MB."); return; }
        showError("");
        clearImage();
        pendingFile = file;
        previewImg.src = URL.createObjectURL(file);
        preview.hidden = false;
        input.focus();
    }

    function clearImage() {
        if (previewImg.src) URL.revokeObjectURL(previewImg.src);
        previewImg.removeAttribute("src");
        preview.hidden = true;
        pendingFile = null;
    }

    imageBtn.addEventListener("click", function () { fileInput.click(); });
    fileInput.addEventListener("change", function () {
        pickImage(fileInput.files[0]);
        fileInput.value = "";
    });
    $("[data-room-preview-remove]").addEventListener("click", clearImage);
    input.addEventListener("paste", function (e) {
        var item = e.clipboardData && Array.from(e.clipboardData.items).find(function (i) { return i.type.indexOf("image/") === 0; });
        if (!item) return;
        e.preventDefault();
        pickImage(item.getAsFile());
    });

    form.addEventListener("submit", function (e) { e.preventDefault(); send(); });
    input.addEventListener("keydown", function (e) {
        if (e.key === "Enter" && !e.shiftKey && !e.isComposing) { e.preventDefault(); send(); }
    });

    function autoGrow() {
        input.style.height = "auto";
        input.style.height = Math.min(input.scrollHeight, 140) + "px";
    }

    input.addEventListener("input", function () {
        autoGrow();
        var now = Date.now();
        if (activeId && now - lastTypingSent > 2000) {
            lastTypingSent = now;
            connection.invoke("StaffTyping", activeId).catch(function () { });
        }
    });


    // ---------- 3. SignalR ----------
    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/chat")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveMessage", function (m) {
        if (m.conversationId !== activeId) return;
        if (roomList.querySelector('[data-id="' + m.id + '"]')) return;
        roomTyping.hidden = true;
        roomList.appendChild(renderMessage(m));
        scrollToBottom();
        // Đang mở đúng hội thoại và đang nhìn trang → coi như đã đọc
        if (!m.fromStaff && !document.hidden) connection.invoke("MarkRead", activeId).catch(function () { });
    });

    connection.on("ConversationUpdated", function (summary) {
        conversations.set(summary.id, summary);
        renderList();
        if (summary.id === activeId) renderHeader();
    });

    connection.on("Typing", function (conversationId, fromStaff) {
        if (fromStaff || conversationId !== activeId) return;
        roomTyping.hidden = false;
        scrollToBottom();
        clearTimeout(typingTimer);
        typingTimer = setTimeout(function () { roomTyping.hidden = true; }, 3000);
    });

    // Quay lại tab → đánh dấu đã đọc hội thoại đang mở
    document.addEventListener("visibilitychange", function () {
        if (!document.hidden && activeId) connection.invoke("MarkRead", activeId).catch(function () { });
    });

    function setConn(text, ok) {
        connStatus.lastChild.textContent = " " + text;
        connStatus.classList.toggle("ok", ok);
    }

    connection.onreconnecting(function () { setConn("Đang kết nối lại...", false); });
    connection.onreconnected(function () {
        setConn("Đang trực tuyến", true);
        if (activeId) openConversation(activeId);
    });
    connection.onclose(function () { setConn("Mất kết nối, tải lại trang", false); });

    renderList();
    connection.start().then(function () {
        setConn("Đang trực tuyến", true);
        var openId = parseInt(app.dataset.openId, 10);
        if (openId && conversations.has(openId)) {
            filter = "";
            app.querySelector('[data-conv-filter=""]').click();
            openConversation(openId);
        }
    }).catch(function () {
        setConn("Không kết nối được", false);
    });
});
