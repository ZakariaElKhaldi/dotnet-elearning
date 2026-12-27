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
    if (form.method === "dialog" || event.defaultPrevented) return;
    if (form.dataset.confirm && !form.dataset.approved) {
        event.preventDefault();
        confirmation.querySelector("h2").textContent = form.dataset.confirm;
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
