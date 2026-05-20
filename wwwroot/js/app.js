const STORAGE_KEY = "messenger_me";

const state = {
  me: null,
  partner: null,
  conversationId: null,
  hub: null,
  pollTimer: null,
};

const $ = (id) => document.getElementById(id);

function initials(name) {
  return (name || "?").trim().charAt(0).toUpperCase() || "?";
}

function shortId(id) {
  if (!id) return "";
  return id.length > 12 ? `${id.slice(0, 8)}…` : id;
}

function showToast(msg, isError = false) {
  const el = $("toast");
  el.textContent = msg;
  el.classList.toggle("error", isError);
  el.classList.remove("hidden");
  clearTimeout(showToast._t);
  showToast._t = setTimeout(() => el.classList.add("hidden"), 3500);
}

async function api(path, options = {}) {
  const res = await fetch(path, {
    headers: { "Content-Type": "application/json", ...options.headers },
    ...options,
  });
  const text = await res.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { error: text };
    }
  }
  if (!res.ok) {
    const err = data?.error || data?.title || res.statusText;
    throw new Error(err);
  }
  return data;
}

function setConnectionStatus(connected) {
  const badge = $("connectionBadge");
  badge.classList.toggle("connected", connected);
  $("connectionText").textContent = connected ? "live" : "offline";
}

async function connectSignalR() {
  if (!state.me?.id || typeof signalR === "undefined") return;

  if (state.hub) {
    try {
      await state.hub.stop();
    } catch { /* ignore */ }
  }

  state.hub = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/status")
    .withAutomaticReconnect()
    .build();

  state.hub.on("statusUpdate", ({ messageId, status }) => {
    updateMessageStatusInDom(messageId, status);
  });

  state.hub.onreconnected(() => state.hub.invoke("Subscribe", state.me.id).catch(() => {}));
  state.hub.onclose(() => setConnectionStatus(false));

  try {
    await state.hub.start();
    await state.hub.invoke("Subscribe", state.me.id);
    setConnectionStatus(true);
  } catch (e) {
    console.warn("SignalR:", e);
    setConnectionStatus(false);
  }
}

function updateMessageStatusInDom(messageId, status) {
  const el = document.querySelector(`[data-message-id="${messageId}"]`);
  if (!el) return;
  const badge = el.querySelector(".status-badge");
  if (badge) {
    badge.className = `status-badge ${status}`;
    badge.textContent = status;
  }
  const actions = el.querySelector(".msg-actions");
  if (actions) actions.innerHTML = renderActions(messageId, status, el.dataset.senderId);
}

function renderActions(messageId, status, senderId) {
  if (!state.me || !state.partner) return "";
  const isIncoming = senderId !== state.me.id;
  if (isIncoming && status === "delivered") {
    return `<button type="button" class="btn ghost small btn-read" data-id="${messageId}">Позначити прочитаним</button>`;
  }
  return "";
}

function statusBadge(status) {
  return `<span class="status-badge ${status}">${status}</span>`;
}

function formatTime(iso) {
  try {
    return new Date(iso).toLocaleString("uk-UA", {
      hour: "2-digit",
      minute: "2-digit",
      day: "2-digit",
      month: "2-digit",
    });
  } catch {
    return "";
  }
}

function renderMessage(m) {
  const outgoing = m.senderId === state.me?.id;
  const cls = outgoing ? "outgoing" : "incoming";
  return `
    <div class="msg ${cls}" data-message-id="${m.id}" data-sender-id="${m.senderId}">
      <div class="msg-text">${escapeHtml(m.text)}</div>
      <div class="msg-meta">
        <time>${formatTime(m.createdAt)}</time>
        ${statusBadge(m.status)}
      </div>
      <div class="msg-actions">${renderActions(m.id, m.status, m.senderId)}</div>
    </div>`;
}

function escapeHtml(s) {
  const d = document.createElement("div");
  d.textContent = s;
  return d.innerHTML;
}

function showMePanel() {
  $("registerForm").classList.add("hidden");
  $("mePanel").classList.remove("hidden");
  $("meName").textContent = state.me.name;
  $("meId").textContent = shortId(state.me.id);
  $("meAvatar").textContent = initials(state.me.name);
}

function showRegisterPanel() {
  $("registerForm").classList.remove("hidden");
  $("mePanel").classList.add("hidden");
  state.me = null;
  localStorage.removeItem(STORAGE_KEY);
}

async function loadUsers() {
  const users = await api("/users");
  const list = $("contactsList");
  list.innerHTML = "";

  if (!state.me) {
    list.innerHTML = `<li class="contact-item" style="cursor:default;color:var(--muted)">Спочатку увійдіть</li>`;
    return;
  }

  const others = users.filter((u) => u.id !== state.me.id);
  if (others.length === 0) {
    list.innerHTML = `<li class="contact-item" style="cursor:default;color:var(--muted)">Немає інших користувачів</li>`;
    return;
  }

  for (const u of others) {
    const li = document.createElement("li");
    li.className = "contact-item" + (state.partner?.id === u.id ? " active" : "");
    li.innerHTML = `
      <span class="avatar">${initials(u.name)}</span>
      <div><strong>${escapeHtml(u.name)}</strong></div>`;
    li.addEventListener("click", () => selectPartner(u));
    list.appendChild(li);
  }
}

async function selectPartner(user) {
  state.partner = user;
  state.conversationId = null;

  $("emptyState").classList.add("hidden");
  $("chatView").classList.remove("hidden");
  $("partnerName").textContent = user.name;
  $("partnerAvatar").textContent = initials(user.name);
  $("conversationMeta").textContent = "Завантаження…";

  await loadUsers();

  try {
    const conv = await api(
      `/conversations/direct?userA=${encodeURIComponent(state.me.id)}&userB=${encodeURIComponent(user.id)}`
    );
    state.conversationId = conv.id;
    $("conversationMeta").textContent = `Розмова · ${shortId(conv.id)}`;
    await loadMessages();
  } catch {
    $("conversationMeta").textContent = "Нова розмова — надішліть перше повідомлення";
    $("messages").innerHTML = "";
  }

  startPolling();
}

async function loadMessages() {
  if (!state.conversationId) return;
  const messages = await api(`/conversations/${state.conversationId}/messages`);
  const box = $("messages");
  box.innerHTML = messages.map(renderMessage).join("");
  box.scrollTop = box.scrollHeight;
  bindReadButtons();
}

function bindReadButtons() {
  document.querySelectorAll(".btn-read").forEach((btn) => {
    btn.onclick = async () => {
      const id = btn.dataset.id;
      try {
        await api(`/messages/${id}/ack/read`, {
          method: "POST",
          body: JSON.stringify({ userId: state.me.id }),
        });
        updateMessageStatusInDom(id, "read");
        showToast("Прочитано ✓");
      } catch (e) {
        showToast(e.message, true);
      }
    };
  });
}

async function sendMessage(text) {
  const body = {
    senderId: state.me.id,
    receiverId: state.partner.id,
    text,
  };
  if (state.conversationId) body.conversationId = state.conversationId;

  const res = await api("/messages", { method: "POST", body: JSON.stringify(body) });
  state.conversationId = res.conversationId;
  $("conversationMeta").textContent = `Розмова · ${shortId(res.conversationId)}`;
  await loadMessages();
  return res;
}

function startPolling() {
  stopPolling();
  state.pollTimer = setInterval(async () => {
    if (state.conversationId) {
      try {
        await loadMessages();
      } catch { /* ignore */ }
    }
  }, 2000);
}

function stopPolling() {
  if (state.pollTimer) clearInterval(state.pollTimer);
  state.pollTimer = null;
}

$("registerForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  const name = $("userName").value.trim();
  if (!name) return;
  try {
    const user = await api("/users", { method: "POST", body: JSON.stringify({ name }) });
    state.me = user;
    localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
    showMePanel();
    await connectSignalR();
    await loadUsers();
    showToast(`Вітаємо, ${user.name}!`);
  } catch (err) {
    showToast(err.message, true);
  }
});

$("btnSwitchUser").addEventListener("click", () => {
  stopPolling();
  state.partner = null;
  state.conversationId = null;
  $("chatView").classList.add("hidden");
  $("emptyState").classList.remove("hidden");
  showRegisterPanel();
  loadUsers();
});

$("btnRefreshUsers").addEventListener("click", () => loadUsers().catch((e) => showToast(e.message, true)));

$("btnRefreshChat").addEventListener("click", () =>
  loadMessages().catch((e) => showToast(e.message, true))
);

$("sendForm").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!state.me || !state.partner) return;
  const input = $("messageText");
  const text = input.value.trim();
  if (!text) return;
  const btn = e.target.querySelector('button[type="submit"]');
  btn.disabled = true;
  try {
    await sendMessage(text);
    input.value = "";
  } catch (err) {
    showToast(err.message, true);
  } finally {
    btn.disabled = false;
    input.focus();
  }
});

async function init() {
  const saved = localStorage.getItem(STORAGE_KEY);
  if (saved) {
    try {
      state.me = JSON.parse(saved);
      const check = await api(`/users/${state.me.id}`);
      state.me = check;
      localStorage.setItem(STORAGE_KEY, JSON.stringify(check));
      showMePanel();
      await connectSignalR();
    } catch {
      showRegisterPanel();
    }
  }
  await loadUsers();
}

init().catch((e) => showToast(e.message, true));
