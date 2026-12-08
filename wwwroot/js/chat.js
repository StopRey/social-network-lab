// Group chat page: connects to ChatHub (SignalR), shows messages in real time,
// sends public and private messages, and uploads files through /Chat/SendFile.
(() => {
    const data = JSON.parse(document.getElementById("chat-data").textContent);
    const groupId = data.groupId;
    const me = data.me;

    const list = document.getElementById("chat-messages");
    const empty = document.getElementById("chat-empty");
    const status = document.getElementById("chat-status");
    const typing = document.getElementById("chat-typing");
    const form = document.getElementById("chat-form");
    const text = document.getElementById("chat-text");
    const recipient = document.getElementById("chat-recipient");
    const send = document.getElementById("chat-send");
    const fileInput = document.getElementById("chat-file");
    const fileChip = document.getElementById("chat-file-chip");
    const fileName = document.getElementById("chat-file-name");
    const errorBox = document.getElementById("chat-error");
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;

    const shown = new Set();
    let connected = false;
    let busy = false;

    // ---------- rendering (text is always inserted with textContent: no HTML injection) ----------

    const el = (tag, className, content) => {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (content !== undefined) node.textContent = content;
        return node;
    };

    const formatSize = (bytes) =>
        bytes < 1024 ? `${bytes} B` : bytes < 1048576 ? `${(bytes / 1024).toFixed(0)} KB` : `${(bytes / 1048576).toFixed(1)} MB`;

    const formatTime = (iso) => {
        const date = new Date(iso);
        const today = new Date().toDateString() === date.toDateString();
        const time = date.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
        return today ? time : `${date.toLocaleDateString()} ${time}`;
    };

    const render = (m) => {
        if (m.groupId !== groupId || shown.has(m.id)) return;
        shown.add(m.id);
        empty.hidden = true;

        const mine = m.senderId === me.id;
        const item = el("article", `chat-msg${mine ? " mine" : ""}${m.isPrivate ? " private" : ""}`);

        const head = el("header");
        head.append(el("strong", "", mine ? "You" : m.senderName));
        if (m.isPrivate) {
            const label = mine ? `private → ${m.recipientName}` : "private message to you";
            head.append(el("span", "chat-badge", label));
        }
        head.append(el("time", "", formatTime(m.sentAt)));
        item.append(head);

        if (m.text) item.append(el("p", "chat-text", m.text));

        if (m.attachment) {
            const a = m.attachment;
            if (a.isImage) {
                const link = el("a", "chat-image");
                link.href = a.url;
                link.target = "_blank";
                const img = el("img");
                img.src = a.url;
                img.alt = a.name;
                img.addEventListener("load", () => scrollDown(false));
                link.append(img);
                item.append(link);
            } else {
                const link = el("a", "chat-file");
                link.href = `${a.url}?download=true`;
                link.append(el("span", "chat-file-icon", "📄"), el("span", "", a.name), el("small", "", formatSize(a.size)));
                item.append(link);
            }
        }

        const nearBottom = list.scrollHeight - list.scrollTop - list.clientHeight < 120;
        list.append(item);
        scrollDown(!mine && !nearBottom);
    };

    const scrollDown = (onlyIfNear) => {
        if (!onlyIfNear) list.scrollTop = list.scrollHeight;
    };

    const showError = (message) => {
        errorBox.textContent = message || "";
    };

    const setStatus = (text, ok) => {
        status.textContent = text;
        status.className = ok ? "status-online" : "status-offline";
        connected = ok;
        updateSend();
    };

    const updateSend = () => {
        send.disabled = !connected || busy || (!text.value.trim() && !fileInput.files.length);
    };

    // ---------- presence and typing ----------

    const setOnline = (ids) => {
        document.querySelectorAll("#chat-member-list li").forEach((li) => {
            const online = ids.includes(Number(li.dataset.memberId));
            const dot = li.querySelector(".online-dot");
            dot.classList.toggle("on", online);
            dot.title = online ? "Online in this chat" : "Offline";
        });
    };

    let typingTimer = null;
    const showTyping = (id, name) => {
        typing.textContent = `${name} is typing…`;
        clearTimeout(typingTimer);
        typingTimer = setTimeout(() => (typing.textContent = ""), 2500);
    };

    let lastTyping = 0;
    const notifyTyping = () => {
        const now = Date.now();
        if (connected && now - lastTyping > 2000) {
            lastTyping = now;
            connection.invoke("Typing", groupId).catch(() => {});
        }
    };

    // ---------- SignalR connection ----------

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/chat")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveMessage", render);
    connection.on("PresenceChanged", setOnline);
    connection.on("UserTyping", showTyping);
    connection.on("AccessRevoked", async () => {
        setStatus("You were removed from this group", false);
        form.querySelectorAll("textarea, select, button, input").forEach((c) => (c.disabled = true));
        showError("You are no longer a member of this group, so you cannot use its chat.");
        await connection.stop();
    });

    connection.onreconnecting(() => setStatus("Reconnecting…", false));
    connection.onreconnected(async () => {
        await connection.invoke("JoinGroup", groupId);
        setStatus("Connected", true);
    });
    connection.onclose(() => {
        if (!status.textContent.startsWith("You were removed")) setStatus("Disconnected", false);
    });

    const start = async () => {
        try {
            await connection.start();
            await connection.invoke("JoinGroup", groupId);
            setStatus("Connected", true);
        } catch (err) {
            setStatus("Could not connect", false);
            showError(err?.message?.replace(/^.*HubException: /, "") || "Could not connect to the chat.");
        }
    };

    // ---------- sending ----------

    const sendMessage = async () => {
        const body = text.value.trim();
        const to = recipient.value ? Number(recipient.value) : null;
        const file = fileInput.files[0];
        if (!body && !file) return;

        busy = true;
        updateSend();
        showError("");
        try {
            if (file) {
                if (file.size > data.maxFileSize) {
                    throw new Error(`The file is too large (max ${formatSize(data.maxFileSize)}).`);
                }
                const fd = new FormData();
                fd.append("__RequestVerificationToken", token);
                fd.append("groupId", groupId);
                fd.append("text", body);
                if (to) fd.append("recipientId", to);
                fd.append("file", file);
                const response = await fetch("/Chat/SendFile", { method: "POST", body: fd });
                const result = await response.json().catch(() => ({}));
                if (!response.ok) throw new Error(result.error || "Could not send the file.");
                render(result);
                clearFile();
            } else {
                await connection.invoke("SendMessage", groupId, body, to);
            }
            text.value = "";
            autoGrow();
        } catch (err) {
            showError((err.message || "Could not send the message.").replace(/^.*HubException: /, ""));
        } finally {
            busy = false;
            updateSend();
            text.focus();
        }
    };

    const clearFile = () => {
        fileInput.value = "";
        fileChip.hidden = true;
        updateSend();
    };

    const autoGrow = () => {
        text.style.height = "auto";
        text.style.height = `${Math.min(text.scrollHeight, 160)}px`;
    };

    form.addEventListener("submit", (e) => {
        e.preventDefault();
        sendMessage();
    });
    text.addEventListener("keydown", (e) => {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            if (!send.disabled) sendMessage();
        }
    });
    text.addEventListener("input", () => {
        autoGrow();
        updateSend();
        notifyTyping();
    });
    fileInput.addEventListener("change", () => {
        const file = fileInput.files[0];
        fileChip.hidden = !file;
        if (file) fileName.textContent = `${file.name} · ${formatSize(file.size)}`;
        updateSend();
    });
    document.getElementById("chat-file-clear").addEventListener("click", clearFile);
    const markPrivate = () => form.classList.toggle("is-private", recipient.value !== "");
    recipient.addEventListener("change", markPrivate);
    document.querySelectorAll("[data-private-to]").forEach((button) =>
        button.addEventListener("click", () => {
            recipient.value = button.dataset.privateTo;
            markPrivate();
            text.focus();
        })
    );

    data.history.forEach(render);
    scrollDown(false);
    start();
})();
