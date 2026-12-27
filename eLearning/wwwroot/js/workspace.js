const theme = document.querySelector("#theme");
function displayTheme(dark) {
    document.documentElement.dataset.theme = dark ? "dark" : "light";
    theme.setAttribute("aria-pressed", String(dark));
    theme.title = dark ? "Use light mode" : "Use dark mode";
}
displayTheme(document.documentElement.dataset.theme === "dark");
theme.onclick = () => {
    displayTheme(theme.getAttribute("aria-pressed") !== "true");
    try { localStorage.setItem("elearning-theme", document.documentElement.dataset.theme); } catch {}
};

const message = document.querySelector(".notice");
if (message) {
    message.querySelector("button").onclick = () => message.remove();
    setTimeout(() => { if (!message.matches(":focus-within,:hover")) message.remove(); }, 10000);
}

const confirmation = document.querySelector("#confirm");
document.addEventListener("submit", event => {
    const form = event.target;
    if (form.method === "get" || form.method === "dialog" || event.defaultPrevented) return;
    const prompt = event.submitter?.dataset.confirm || form.dataset.confirm;
    if (prompt && !form.dataset.approved) {
        event.preventDefault();
        confirmation.querySelector("h2").textContent = prompt;
        confirmation.returnValue = "";
        confirmation.onclose = () => {
            if (confirmation.returnValue !== "yes") return;
            form.dataset.approved = "true";
            form.requestSubmit(event.submitter);
            delete form.dataset.approved;
        };
        confirmation.showModal();
        return;
    }
    if (form.dataset.sending) return event.preventDefault();
    form.dataset.sending = "true";
    document.body.classList.add("busy");
    setTimeout(clearBusy, 10000);
});
function clearBusy() {
    document.body.classList.remove("busy");
    document.querySelectorAll("[data-sending]").forEach(form => delete form.dataset.sending);
}
window.addEventListener("pageshow", clearBusy);

for (const form of document.querySelectorAll(".track")) {
    fetch(form.action, { method: "POST", body: new FormData(form), keepalive: true }).catch(() => {});
}
for (const form of document.querySelectorAll(".save")) {
    form.addEventListener("submit", async event => {
        event.preventDefault();
        const button = event.submitter;
        const body = new FormData(form, button);
        button.disabled = true;
        try {
            const response = await fetch(form.action, { method: "POST", body, headers: {"X-Requested-With":"fetch"} });
            const { saved } = await response.json();
            button.setAttribute("aria-pressed", saved);
            button.value = String(!saved);
            button.title = saved ? "Remove from saved" : "Save course";
            if (!saved && new URLSearchParams(location.search).get("tab") === "saved") location.reload();
        } catch {
            button.disabled = false;
            const hidden = document.createElement("input");
            hidden.type = "hidden";
            hidden.name = "save";
            hidden.value = button.value;
            form.append(hidden);
            form.submit();
        } finally { button.disabled = false; }
    });
}
const filters = document.querySelector(".filters");
try {
    const filterKey = "courses-filter-" + document.body.dataset.user;
    if (filters) {
        if (location.search) sessionStorage.setItem(filterKey, location.search);
        else sessionStorage.removeItem(filterKey);
    }
    if (sessionStorage.getItem(filterKey)) {
        for (const a of document.querySelectorAll('a[href="/Courses"]:not([data-clear])')) {
            a.search = sessionStorage.getItem(filterKey);
        }
    }
} catch { /* URLs still carry the filters. */ }
