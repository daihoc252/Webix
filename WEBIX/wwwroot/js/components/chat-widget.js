// ============================================
// WEBIX — COMPONENTS/CHAT-WIDGET.JS
// Ô chat góc màn hình (Views/Shared/_ChatWidget.cshtml), 2 tab:
//
//   Trợ lý : trả lời tự động câu hỏi thường gặp + tìm template (gọi /Chat/Suggest)
//            → câu trả lời nằm ở mục 5 (BOT_RULES), sửa ở đó cho đúng chính sách shop
//   Admin  : chat trực tiếp với nhân viên qua SignalR (Hubs/ChatHub.cs), gửi được ảnh
//
// 1. Tiện ích + mã khách vãng lai
// 2. Vẽ tin nhắn, avatar nhân viên
// 3. Mở/đóng, phóng to, chuyển tab
// 4. Tab Admin: SignalR, gửi chữ + ảnh
// 5. Tab Trợ lý
// 6. Ô nhập dùng chung: Enter gửi, emoji, chọn ảnh
// ============================================

(function () {
    var root = document.querySelector("[data-chat]");
    if (!root) return;

    var KEY_GUEST = "wx-chat-guest";      // mã khách vãng lai
    var KEY_STARTED = "wx-chat-started";  // đã từng chat với Admin → tự kết nối khi vào trang
    var KEY_NAME = "wx-chat-name";
    var KEY_EMAIL = "wx-chat-email";
    var KEY_TAB = "wx-chat-tab";

    var q = function (sel) { return root.querySelector(sel); };
    var loggedIn = root.dataset.loggedIn === "true";
    var toggle = q("[data-chat-toggle]");
    var panel = q(".wx-chat-panel");
    var badge = q("[data-chat-badge]");
    var tabBadge = q("[data-chat-tab-badge]");
    var team = q("[data-chat-team]");
    var tagline = q("[data-chat-status]");
    var panes = { bot: q('[data-chat-pane="bot"]'), staff: q('[data-chat-pane="staff"]') };
    var botList = q("[data-bot-messages]");
    var botTyping = q("[data-bot-typing]");
    var staffList = q("[data-chat-messages]");
    var staffTyping = q("[data-chat-typing]");
    var intro = q("[data-chat-intro]");
    var nameInput = q("[data-chat-name]");
    var emailInput = q("[data-chat-email]");
    var errorBox = q("[data-chat-error]");
    var form = q("[data-chat-form]");
    var input = q("[data-chat-input]");
    var sendBtn = q("[data-chat-send]");
    var emojiBtn = q("[data-chat-emoji-btn]");
    var emojiBox = q("[data-chat-emoji]");
    var imageBtn = q("[data-chat-image-btn]");
    var fileInput = q("[data-chat-file]");
    var preview = q("[data-chat-preview]");
    var previewImg = q("[data-chat-preview-img]");

    var tab = localStorage.getItem(KEY_TAB) === "staff" ? "staff" : "bot";
    var connection = null;
    var connecting = null;
    var hasConversation = false;
    var needsName = !loggedIn;
    var staffOnline = [];
    var unread = 0;
    var typingTimer = null;
    var lastTypingSent = 0;
    var pendingFile = null;
    var botStarted = false;
    var botWaitingSearch = false;


    // ---------- 1. Tiện ích ----------
    function el(tag, className, text) {
        var e = document.createElement(tag);
        if (className) e.className = className;
        if (text != null) e.textContent = text;   // textContent: chống chèn mã HTML độc hại
        return e;
    }

    function formatTime(value) {
        return new Date(value).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" });
    }

    function formatPrice(v) { return Number(v).toLocaleString("vi-VN") + "đ"; }

    // Bỏ dấu tiếng Việt để so khớp từ khóa: "Thanh toán" → "thanh toan"
    function plain(s) {
        return (s || "").toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/g, "d");
    }

    function initial(name) {
        var words = (name || "?").trim().split(/\s+/);
        return words[words.length - 1].charAt(0).toUpperCase();   // tên người Việt: lấy chữ cuối
    }

    // Màu avatar cố định theo tên
    // Tông trầm hợp màu đen trắng của web
    var FACE_COLORS = ["#8BAF96", "#CF8585", "#8F9FBF", "#BFA58F", "#A38FBF", "#7FB3B3", "#B3B37F", "#A3A3A3"];
    function faceColor(name) {
        var h = 0;
        for (var i = 0; i < name.length; i++) h = (h * 31 + name.charCodeAt(i)) | 0;
        return FACE_COLORS[Math.abs(h) % FACE_COLORS.length];
    }

    // Tin chỉ gồm 1–3 emoji → hiện chữ to
    function isOnlyEmoji(text) {
        return /^(\p{Extended_Pictographic}|️|‍|\s){1,12}$/u.test(text) && text.trim().length <= 12;
    }

    function newGuestKey() {
        if (window.crypto && crypto.randomUUID) return crypto.randomUUID();
        return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, function (c) {
            var r = (crypto.getRandomValues(new Uint8Array(1))[0] & 15);
            return (c === "x" ? r : (r & 3 | 8)).toString(16);
        });
    }

    function guestKey() {
        var key = localStorage.getItem(KEY_GUEST);
        if (!key) {
            key = newGuestKey();
            localStorage.setItem(KEY_GUEST, key);
        }
        return key;
    }

    if (nameInput) nameInput.value = localStorage.getItem(KEY_NAME) || "";
    if (emailInput) emailInput.value = localStorage.getItem(KEY_EMAIL) || "";


    // ---------- 2. Vẽ tin nhắn ----------
    function logoFace() {
        var f = el("span", "wx-chat-face wx-chat-face-sm wx-chat-face-logo");
        f.appendChild(el("i", "bi bi-code-slash"));
        return f;
    }

    // Avatar nhân viên: có ảnh thì hiện ảnh, chưa có thì chữ cái đầu tên
    function staffFace(name, small, avatar) {
        var f = el("span", "wx-chat-face wx-chat-face-staff" + (small ? " wx-chat-face-sm" : ""));
        if (avatar) {
            var img = el("img");
            img.src = avatar;
            img.alt = "";
            f.appendChild(img);
        } else {
            f.textContent = initial(name);
            f.style.background = faceColor(name);
        }
        f.title = name;
        return f;
    }

    /**
     * Một tin nhắn. opts: { mine, content, imageUrl, who, time, id, face }
     * face: phần tử avatar cho tin của bên hỗ trợ.
     */
    function buildMessage(list, opts) {
        var li = el("li", "wx-chat-msg " + (opts.mine ? "from-me" : "from-staff"));
        if (opts.id) li.dataset.id = opts.id;

        // Cùng người gửi liên tiếp → ẩn avatar ở tin trước (giống Messenger)
        var sender = opts.mine ? "me" : (opts.who || "bot");
        li.dataset.sender = sender;
        var prev = list.lastElementChild;
        if (prev && prev.dataset.sender === sender && prev.classList.contains("wx-chat-msg")) prev.classList.add("is-cont");

        if (!opts.mine) li.appendChild(opts.face || logoFace());

        var bubble = el("div", "wx-chat-bubble");
        if (opts.who && !opts.mine) bubble.appendChild(el("span", "who", opts.who));

        if (opts.imageUrl) {
            var a = el("a", "wx-chat-img");
            a.href = opts.imageUrl;
            a.target = "_blank";
            a.rel = "noopener";
            var img = el("img");
            img.src = opts.imageUrl;
            img.alt = wxT("Ảnh đã gửi");
            img.loading = "lazy";
            img.addEventListener("load", function () { scrollToBottom(list.parentElement); });
            a.appendChild(img);
            bubble.appendChild(a);
        }

        if (opts.node) {
            bubble.appendChild(opts.node);
        } else if (opts.content) {
            var p = el("p", isOnlyEmoji(opts.content) ? "is-emoji" : null, opts.content);
            bubble.appendChild(p);
        }

        if (opts.time) bubble.appendChild(el("time", null, formatTime(opts.time)));
        li.appendChild(bubble);
        list.appendChild(li);
        scrollToBottom(list.parentElement);
        return li;
    }

    function addNote(list, text) {
        list.appendChild(el("li", "wx-chat-note", text));
        scrollToBottom(list.parentElement);
    }

    function scrollToBottom(body) { body.scrollTop = body.scrollHeight; }

    function showError(text) {
        errorBox.textContent = text || "";
        errorBox.hidden = !text;
    }

    // Header: logo + tối đa 3 nhân viên đang trực + "+n"
    function renderTeam() {
        team.querySelectorAll(".wx-chat-face-staff, .wx-chat-face-more").forEach(function (f) { f.remove(); });
        staffOnline.slice(0, 3).forEach(function (s) { team.appendChild(staffFace(s.name, false, s.avatar)); });
        if (staffOnline.length > 3) team.appendChild(el("span", "wx-chat-face wx-chat-face-more", "+" + (staffOnline.length - 3)));
        renderTagline();
    }

    function renderTagline() {
        if (tab === "bot") tagline.textContent = wxT("Hỏi nhanh, trợ lý trả lời ngay");
        else tagline.textContent = staffOnline.length
            ? wxT("Nhân viên đang trực tuyến")
            : wxT("Mọi tin nhắn sẽ được trả lời");
    }

    function setUnread(n) {
        unread = n;
        badge.textContent = n > 9 ? "9+" : n;
        badge.hidden = n === 0;
        tabBadge.hidden = n === 0 || tab === "staff";
    }


    // ---------- 3. Mở/đóng, phóng to, chuyển tab ----------
    function isOpen() { return !panel.hidden; }

    function open() {
        panel.hidden = false;
        root.classList.add("is-open");
        toggle.setAttribute("aria-expanded", "true");
        toggle.setAttribute("aria-label", wxT("Đóng chat hỗ trợ"));
        connect();                       // để hiện avatar nhân viên đang trực
        switchTab(tab);
    }

    function close() {
        panel.hidden = true;
        root.classList.remove("is-open");
        toggle.setAttribute("aria-expanded", "false");
        toggle.setAttribute("aria-label", wxT("Mở chat hỗ trợ"));
        closeEmoji();
    }

    toggle.addEventListener("click", function () { isOpen() ? close() : open(); });
    q("[data-chat-close]").addEventListener("click", close);

    q("[data-chat-expand]").addEventListener("click", function () {
        var expanded = root.classList.toggle("is-expanded");
        this.setAttribute("aria-label", expanded ? wxT("Thu nhỏ khung chat") : wxT("Phóng to khung chat"));
        this.querySelector("i").className = expanded ? "bi bi-arrows-angle-contract" : "bi bi-arrows-angle-expand";
    });

    document.addEventListener("keydown", function (e) {
        if (e.key !== "Escape" || !isOpen()) return;
        if (!emojiBox.hidden) { closeEmoji(); emojiBtn.focus(); return; }
        close();
        toggle.focus();
    });

    function switchTab(name) {
        tab = name;
        localStorage.setItem(KEY_TAB, name);
        root.querySelectorAll("[data-chat-tab]").forEach(function (b) {
            b.setAttribute("aria-selected", b.dataset.chatTab === name ? "true" : "false");
        });
        panes.bot.hidden = name !== "bot";
        panes.staff.hidden = name !== "staff";

        // Ô hỏi tên + gửi ảnh chỉ dành cho tab Admin
        if (intro) intro.hidden = name !== "staff" || !needsName;
        imageBtn.disabled = name !== "staff";
        if (name !== "staff") clearImage();
        input.placeholder = name === "bot" ? wxT("Hỏi trợ lý...") : wxT("Nhắn tin cho Admin...");
        showError("");
        renderTagline();

        if (name === "bot") startBot();
        if (name === "staff") {
            connect().then(markRead);
            tabBadge.hidden = true;
        }
        scrollToBottom(panes[name]);
        if (isOpen()) (intro && !intro.hidden && !nameInput.value ? nameInput : input).focus();
    }

    root.querySelectorAll("[data-chat-tab]").forEach(function (b) {
        b.addEventListener("click", function () { switchTab(b.dataset.chatTab); });
    });


    // ---------- 4. Tab Admin: SignalR ----------
    function connect() {
        if (connecting) return connecting;
        if (!window.signalR) return (connecting = Promise.reject(new Error("no signalR")));

        var url = root.dataset.hub + (loggedIn ? "" : "?guest=" + encodeURIComponent(guestKey()));
        connection = new signalR.HubConnectionBuilder().withUrl(url).withAutomaticReconnect().build();

        connection.on("ReceiveMessage", onStaffMessage);
        connection.on("StaffOnline", function (list) {
            staffOnline = list || [];
            renderTeam();
        });
        connection.on("Typing", function (conversationId, fromStaff) {
            if (!fromStaff) return;
            staffTyping.hidden = false;
            scrollToBottom(panes.staff);
            clearTimeout(typingTimer);
            typingTimer = setTimeout(function () { staffTyping.hidden = true; }, 3000);
        });
        connection.on("ConversationClosed", function (closed) {
            addNote(staffList, closed
                ? wxT("Nhân viên đã kết thúc cuộc trò chuyện. Bạn nhắn tiếp để mở lại.")
                : wxT("Cuộc trò chuyện đã được mở lại."));
        });
        connection.onreconnected(resume);

        connecting = connection.start().then(resume).catch(function (err) {
            connecting = null;
            throw err;
        });
        connecting.catch(function () { });    // tránh báo lỗi "unhandled" trên console
        return connecting;
    }

    function resume() {
        return connection.invoke("Resume").then(function (s) {
            hasConversation = s.hasConversation;
            needsName = s.needsName;
            staffOnline = s.staff || [];
            renderTeam();

            staffList.querySelectorAll(".wx-chat-msg:not(.wx-chat-welcome), .wx-chat-note").forEach(function (e) { e.remove(); });
            s.messages.forEach(renderStaffMessage);
            if (s.isClosed) addNote(staffList, wxT("Cuộc trò chuyện trước đã kết thúc. Bạn nhắn tiếp để mở lại."));

            if (intro) intro.hidden = tab !== "staff" || !needsName;
            var viewing = isOpen() && tab === "staff";
            setUnread(viewing ? 0 : s.unread);
            if (viewing) markRead();
        });
    }

    function renderStaffMessage(m) {
        if (staffList.querySelector('[data-id="' + m.id + '"]')) return;   // đã có (tab khác gửi)
        var who = m.fromStaff ? (m.staffName || wxT("Nhân viên")) : null;
        buildMessage(staffList, {
            id: m.id,
            mine: !m.fromStaff,
            who: who,
            face: who ? staffFace(who, true, m.staffAvatar) : null,
            content: m.content,
            imageUrl: m.imageUrl,
            time: m.createdAt
        });
    }

    function onStaffMessage(m) {
        staffTyping.hidden = true;
        renderStaffMessage(m);
        if (!m.fromStaff) return;
        if (isOpen() && tab === "staff") markRead();
        else setUnread(unread + 1);
    }

    function markRead() {
        if (hasConversation && connection) connection.invoke("MarkReadByCustomer").catch(function () { });
        setUnread(0);
    }

    function uploadImage(file) {
        var data = new FormData();
        data.append("file", file);
        return fetch("/Chat/Upload", { method: "POST", body: data }).then(function (res) {
            return res.json().catch(function () { return {}; }).then(function (json) {
                if (!res.ok) throw new Error(json.error || wxT("Không tải được ảnh lên."));
                return json.url;
            });
        });
    }

    function sendToStaff(text) {
        var name = nameInput ? nameInput.value.trim() : null;
        var email = emailInput ? emailInput.value.trim() : null;
        if (intro && !intro.hidden && !name) {
            showError(wxT("Vui lòng nhập tên để bắt đầu chat."));
            nameInput.focus();
            return;
        }

        showError("");
        sendBtn.disabled = true;
        var file = pendingFile;
        if (file) form.classList.add("is-uploading");

        connect()
            .then(function () { return file ? uploadImage(file) : null; })
            .then(function (imageUrl) { return connection.invoke("SendFromCustomer", text, name, email, imageUrl); })
            .then(function () {
                input.value = "";
                autoGrow();
                clearImage();
                hasConversation = true;
                needsName = false;
                if (intro) intro.hidden = true;
                localStorage.setItem(KEY_STARTED, "1");
                if (name) localStorage.setItem(KEY_NAME, name);
                if (email) localStorage.setItem(KEY_EMAIL, email);
            })
            .catch(function (err) {
                // Lỗi từ server (HubException) có dạng "...HubException: nội dung"
                var msg = (err && err.message) || "";
                showError(msg.indexOf("HubException:") >= 0 ? msg.split("HubException:")[1].trim()
                    : msg && msg.indexOf("ảnh") >= 0 ? msg
                    : wxT("Gửi không được, vui lòng thử lại."));
            })
            .finally(function () {
                sendBtn.disabled = false;
                form.classList.remove("is-uploading");
                input.focus();
            });
    }


    // ---------- 5. Tab Trợ lý ----------
    // Mỗi luật: từ khóa (không dấu) → câu trả lời. Sửa nội dung ở đây cho đúng chính sách shop.
    var MAIN_CHIPS = [wxT("Tìm template"), wxT("Giá & thanh toán"), wxT("Nhận file sau khi mua"), wxT("Cách cài đặt"), wxT("Chat với Admin")];

    var BOT_RULES = [
        {
            keys: ["chat voi admin", "admin", "nhan vien", "tu van vien", "nguoi that", "gap nguoi", "staff", "human", "agent", "support"],
            action: function () {
                botSay(wxT("Mình chuyển bạn sang chat với Admin nhé 👇"));
                setTimeout(function () { switchTab("staff"); }, 700);
            }
        },
        {
            keys: ["tim template", "tim mau", "goi y", "find a template", "find template", "suggest", "recommend"],
            action: function () {
                botWaitingSearch = true;
                botSay(wxT("Bạn cần template cho lĩnh vực gì? Ví dụ: bán hàng, portfolio, trang quản trị, nhà hàng, Bootstrap, React..."));
            }
        },
        {
            keys: ["gia", "bao nhieu", "bao tien", "re nhat", "price", "prices", "pricing", "cost", "how much", "cheapest"],
            action: function () {
                botSay(wxT("Mỗi template có giá riêng, ghi rõ trên trang sản phẩm. Mua 1 lần là dùng mãi, không mất phí gia hạn. Đây là vài mẫu đang bán chạy:"));
                suggest("");
            }
        },
        {
            keys: ["thanh toan", "chuyen khoan", "momo", "ngan hang", "tra tien", "payment", "pay", "bank transfer", "bank"],
            action: function () {
                botSay(wxT("WEBIX nhận thanh toán bằng chuyển khoản ngân hàng hoặc ví MoMo. Khi nhân viên xác nhận đã nhận tiền, đơn hàng chuyển sang \"Đã thanh toán\" và bạn sẽ nhận được file template."));
            }
        },
        {
            keys: ["nhan file", "tai ve", "download", "link tai", "sau khi mua", "nhan duoc", "giao hang", "get files", "get the files", "after purchase", "delivery", "receive"],
            action: function () {
                botSay(wxT("Template là sản phẩm số nên không cần giao hàng. Sau khi thanh toán được xác nhận, link tải được gửi cho bạn và đơn chuyển sang \"Hoàn tất\". Chờ lâu quá thì nhắn Admin kèm mã đơn nhé."), [wxT("Chat với Admin")]);
            }
        },
        {
            keys: ["cai dat", "huong dan", "setup", "install", "su dung", "chay template", "deploy", "len host", "how to install", "guide", "hosting"],
            action: function () {
                botSay(wxT("Cách dùng tùy loại template:\n• HTML/CSS, Bootstrap: giải nén rồi mở file index.html là chạy, sửa trực tiếp file HTML/CSS.\n• React: cài Node.js, chạy \"npm install\" rồi \"npm run dev\".\nMỗi template đều có file hướng dẫn đi kèm. Cần người hỗ trợ cài thì nhắn Admin nhé."), [wxT("Chat với Admin")]);
            }
        },
        {
            keys: ["hoan tien", "doi tra", "tra lai", "refund", "bi loi", "khong chay", "broken", "error", "bug", "not working"],
            action: function () {
                botSay(wxT("Nếu template bị lỗi hoặc không đúng mô tả, bạn nhắn Admin kèm mã đơn hàng, WEBIX sẽ kiểm tra và hỗ trợ sửa lỗi hoặc xem xét hoàn tiền."), [wxT("Chat với Admin")]);
            }
        },
        {
            keys: ["lam rieng", "thiet ke rieng", "tuy chinh", "chinh sua", "theo yeu cau", "custom", "customize", "custom website"],
            action: function () {
                var node = el("p");
                node.appendChild(document.createTextNode(wxT("WEBIX có nhận chỉnh sửa template hoặc làm website theo yêu cầu. Bạn gửi yêu cầu chi tiết ở ")));
                var a = el("a", null, wxT("trang Liên hệ"));
                a.href = "/Home/Contact?topic=Custom";
                node.appendChild(a);
                node.appendChild(document.createTextNode(wxT(" hoặc chat trực tiếp với Admin.")));
                botSay(node, [wxT("Chat với Admin")]);
            }
        },
        {
            keys: ["lien he", "email", "so dien thoai", "sdt", "hotline", "dia chi", "contact", "phone", "address"],
            action: function () {
                var node = el("p");
                node.appendChild(document.createTextNode(wxT("Thông tin liên hệ đầy đủ có ở ")));
                var a = el("a", null, wxT("trang Liên hệ"));
                a.href = "/Home/Contact";
                node.appendChild(a);
                node.appendChild(document.createTextNode(wxT(". Muốn trả lời nhanh thì chat với Admin ngay tại đây.")));
                botSay(node, [wxT("Chat với Admin")]);
            }
        },
        {
            keys: ["cam on", "thank", "tuyet voi", "ok", "thanks", "thank you", "great"],
            action: function () { botSay(wxT("Không có gì 😊 Cần gì cứ hỏi mình nhé!")); }
        },
        {
            keys: ["xin chao", "chao", "hello", "hi", "alo", "hey"],
            action: function () { botSay(wxT("Chào bạn 👋 Mình có thể giúp gì?"), MAIN_CHIPS); }
        }
    ];

    function startBot() {
        if (botStarted) return;
        botStarted = true;
        botSay(wxT("Cần hỗ trợ? Nhắn ngay cho WEBIX 👋\nMình là trợ lý tự động, trả lời ngay các câu hỏi thường gặp. Cần người thật thì chọn tab Admin nhé."), MAIN_CHIPS, true);
    }

    // Trợ lý nói: content là chữ hoặc phần tử <p>; chips là các nút gợi ý
    function botSay(content, chips, instant) {
        var show = function () {
            botTyping.hidden = true;
            buildMessage(botList, typeof content === "string" ? { content: content } : { node: content });
            if (chips && chips.length) {
                var wrap = el("li", "wx-chat-chips");
                chips.forEach(function (c) {
                    var b = el("button", null, wxT(c));
                    b.type = "button";
                    wrap.appendChild(b);
                });
                botList.appendChild(wrap);
            }
            scrollToBottom(panes.bot);
        };

        if (instant) return show();
        botTyping.hidden = false;           // giả lập "đang gõ" cho tự nhiên
        scrollToBottom(panes.bot);
        setTimeout(show, 550);
    }

    function botCards(items) {
        var wrap = el("li", "wx-chat-cards");
        items.forEach(function (p) {
            var a = el("a", "wx-chat-card");
            a.href = p.url;
            if (p.image) {
                var img = el("img");
                img.src = p.image;
                img.alt = "";
                img.loading = "lazy";
                a.appendChild(img);
            } else {
                var ph = el("span", "ph");
                ph.appendChild(el("i", "bi bi-image"));
                a.appendChild(ph);
            }
            var text = el("div");
            text.appendChild(el("strong", null, p.name));
            text.appendChild(el("span", null, formatPrice(p.price)));
            a.appendChild(text);
            wrap.appendChild(a);
        });
        botList.appendChild(wrap);
        scrollToBottom(panes.bot);
    }

    // Tìm template theo từ khóa
    function suggest(keyword, fallback) {
        return fetch("/Chat/Suggest?q=" + encodeURIComponent(keyword))
            .then(function (r) { return r.json(); })
            .then(function (items) {
                if (items.length) {
                    setTimeout(function () {
                        if (keyword) botSay(wxT("Mình tìm thấy mấy template này, bấm vào để xem chi tiết:"));
                        setTimeout(function () { botCards(items); }, keyword ? 600 : 650);
                    }, 0);
                    return true;
                }
                if (fallback) fallback();
                return false;
            })
            .catch(function () { if (fallback) fallback(); });
    }

    function botAnswer(text) {
        var t = plain(text);

        // Đang chờ khách nói lĩnh vực cần tìm
        if (botWaitingSearch) {
            botWaitingSearch = false;
            suggest(text, function () {
                botSay(wxT("Chưa có template nào khớp “{0}” 😅. Bạn thử từ khóa khác, hoặc nhắn Admin để được tư vấn mẫu phù hợp.").replace("{0}", text), ["Tìm template", "Chat với Admin"]);
            });
            return;
        }

        // So khớp nguyên từ để "hi" không khớp nhầm với "thiet ke"
        var padded = " " + t.replace(/[^a-z0-9]+/g, " ") + " ";
        for (var i = 0; i < BOT_RULES.length; i++) {
            if (BOT_RULES[i].keys.some(function (k) { return padded.indexOf(" " + k + " ") >= 0; })) {
                BOT_RULES[i].action();
                return;
            }
        }

        // Không khớp câu hỏi nào → thử tìm template theo câu khách gõ
        suggest(text, function () {
            botSay(wxT("Mình chưa hiểu ý bạn lắm 😅. Bạn chọn một chủ đề bên dưới hoặc chat với Admin nhé."), MAIN_CHIPS);
        });
    }

    function sendToBot(text) {
        buildMessage(botList, { mine: true, content: text });
        input.value = "";
        autoGrow();
        botAnswer(text);
    }

    // Bấm nút gợi ý = gửi câu đó
    botList.addEventListener("click", function (e) {
        var b = e.target.closest(".wx-chat-chips button");
        if (!b) return;
        b.parentElement.remove();
        sendToBot(b.textContent);
    });


    // ---------- 6. Ô nhập dùng chung ----------
    function send() {
        var text = input.value.trim();
        closeEmoji();
        if (tab === "bot") {
            if (text) sendToBot(text);
        } else if (text || pendingFile) {
            sendToStaff(text);
        }
    }

    form.addEventListener("submit", function (e) { e.preventDefault(); send(); });

    input.addEventListener("keydown", function (e) {
        if (e.key === "Enter" && !e.shiftKey && !e.isComposing) {
            e.preventDefault();
            send();
        }
    });

    function autoGrow() {
        input.style.height = "auto";
        input.style.height = Math.min(input.scrollHeight, 120) + "px";
    }

    // Báo "đang gõ" cho nhân viên (tối đa 2 giây/lần)
    input.addEventListener("input", function () {
        autoGrow();
        var now = Date.now();
        if (tab === "staff" && hasConversation && connection && now - lastTypingSent > 2000) {
            lastTypingSent = now;
            connection.invoke("CustomerTyping").catch(function () { });
        }
    });

    // Emoji
    var EMOJIS = ("😀 😁 😂 🤣 😊 😍 🥰 😘 😎 🤩 🤔 🤗 😅 😉 🙂 🙃 " +
        "😢 😭 😡 😱 😴 🥺 😬 🙄 👍 👎 👌 🙏 👏 🙌 💪 👋 " +
        "❤️ 💙 💯 🔥 ✨ 🎉 🎁 ⭐ ✅ ❌ ❓ ❗ 💡 📌 💻 📱").split(" ");

    EMOJIS.forEach(function (e) {
        var b = el("button", null, e);
        b.type = "button";
        b.setAttribute("aria-label", e);
        emojiBox.appendChild(b);
    });

    function closeEmoji() {
        emojiBox.hidden = true;
        emojiBtn.setAttribute("aria-expanded", "false");
    }

    emojiBtn.addEventListener("click", function () {
        var willOpen = emojiBox.hidden;
        emojiBox.hidden = !willOpen;
        emojiBtn.setAttribute("aria-expanded", willOpen ? "true" : "false");
    });

    // Chèn emoji vào vị trí con trỏ
    emojiBox.addEventListener("click", function (e) {
        var b = e.target.closest("button");
        if (!b) return;
        var start = input.selectionStart ?? input.value.length;
        var end = input.selectionEnd ?? input.value.length;
        input.value = input.value.slice(0, start) + b.textContent + input.value.slice(end);
        input.selectionStart = input.selectionEnd = start + b.textContent.length;
        input.focus();
        autoGrow();
    });

    document.addEventListener("click", function (e) {
        if (!emojiBox.hidden && !emojiBox.contains(e.target) && !emojiBtn.contains(e.target)) closeEmoji();
    });

    // Ảnh: chọn → xem trước → bấm Gửi mới tải lên
    imageBtn.addEventListener("click", function () { fileInput.click(); });

    fileInput.addEventListener("change", function () {
        var file = fileInput.files[0];
        fileInput.value = "";
        if (!file) return;
        if (!/^image\/(jpeg|png|gif|webp)$/.test(file.type)) { showError(wxT("Chỉ gửi được ảnh JPG, PNG, GIF hoặc WEBP.")); return; }
        if (file.size > 3 * 1024 * 1024) { showError(wxT("Ảnh tối đa 3 MB.")); return; }

        showError("");
        clearImage();
        pendingFile = file;
        previewImg.src = URL.createObjectURL(file);
        preview.hidden = false;
        input.focus();
    });

    function clearImage() {
        if (previewImg.src) URL.revokeObjectURL(previewImg.src);
        previewImg.removeAttribute("src");
        preview.hidden = true;
        pendingFile = null;
    }

    q("[data-chat-preview-remove]").addEventListener("click", clearImage);

    // Dán ảnh (Ctrl + V) khi đang chat với Admin
    input.addEventListener("paste", function (e) {
        if (tab !== "staff" || !e.clipboardData) return;
        var item = Array.from(e.clipboardData.items).find(function (i) { return i.type.indexOf("image/") === 0; });
        if (!item) return;
        e.preventDefault();
        var dt = new DataTransfer();
        dt.items.add(item.getAsFile());
        fileInput.files = dt.files;
        fileInput.dispatchEvent(new Event("change"));
    });


    // Đã từng chat với Admin → kết nối ngay để nhận tin trả lời và hiện số chưa đọc
    if (localStorage.getItem(KEY_STARTED) === "1") connect();
})();
