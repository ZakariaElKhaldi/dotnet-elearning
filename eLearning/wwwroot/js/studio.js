for (const grip of document.querySelectorAll(".move [draggable]")) {
    const row = grip.closest("[data-group]");
    const peers = [...row.parentElement.children].filter(x => x.dataset.group === row.dataset.group);
    grip.ondragstart = event => {
        event.dataTransfer.setData("text/plain", row.dataset.item);
        row.classList.add("moving");
    };
    grip.ondragend = () => row.classList.remove("moving");
    row.addEventListener("dragover", event => {
        if (peers.some(x => x !== row && x.matches(".moving"))) event.preventDefault();
    });
    row.addEventListener("drop", event => {
        const source = peers.find(x => x !== row && x.matches(".moving"));
        if (!source) return;
        event.preventDefault();
        const form = source.querySelector(".move");
        const field = document.createElement("input");
        field.type = "hidden";
        field.name = "position";
        field.value = peers.indexOf(row) + 1;
        form.append(field);
        form.requestSubmit();
    });
}

for (const control of document.querySelectorAll("[data-format]")) {
    control.onclick = () => {
        const text = document.querySelector("#Content");
        const mark = control.dataset.format;
        const inline = mark.startsWith("*");
        const start = inline ? text.selectionStart : text.value.slice(0, text.selectionStart).lastIndexOf("\n") + 1;
        const selected = text.value.slice(start, text.selectionEnd);
        text.setRangeText(mark + selected + (inline ? mark : ""), start, text.selectionEnd);
        text.focus();
        text.setSelectionRange(start + mark.length, start + mark.length + selected.length);
        text.dispatchEvent(new Event("input", { bubbles: true }));
    };
}

function enableRecovery(editor, key) {
    const status = document.createElement("output");
    const restore = document.createElement("button");
    restore.type = "button";
    restore.textContent = "Restore draft";
    restore.hidden = true;
    editor.querySelector("h1").after(restore, status);
    const fields = () => [...editor.elements].filter(x => x.name && !["file","hidden","password"].includes(x.type));
    let warn = false;
    let sending = false;
    let restoring = false;
    try {
        const saved = JSON.parse(sessionStorage.getItem(key));
        if (saved && !editor.querySelector(".validation-summary-errors")) {
            restore.hidden = false;
            restore.onclick = () => {
                restoring = true;
                const groups = document.querySelector("#questions");
                if (groups) {
                    const diff = saved.sizes.length - groups.children.length;
                    for (let i = 0; i < Math.abs(diff); i++) {
                        (diff > 0 ? editor.querySelector('[data-edit="new"]') :
                            groups.lastElementChild.querySelector('[data-edit="remove"]')).click();
                    }
                    saved.sizes.forEach((size, index) => {
                        const group = groups.children[index];
                        const delta = size - group.querySelectorAll(".choice").length;
                        for (let i = 0; i < Math.abs(delta); i++)
                            group.querySelector(delta > 0 ? '[data-edit="add"]' : '[data-edit="trim"]').click();
                    });
                }
                for (const field of fields()) {
                    if (!Object.hasOwn(saved.values, field.name)) continue;
                    const value = saved.values[field.name];
                    if (field.type === "radio") field.checked = field.value === value;
                    else if (field.type === "checkbox") field.checked = value;
                    else field.value = value;
                }
                restoring = false;
                restore.hidden = true;
                status.textContent = saved.files ? "Draft restored. Reattach files." : "Draft restored.";
            };
        }
    } catch { /* Editing still works without storage. */ }

    function save() {
        if (restoring) return;
        restore.hidden = true;
        const sizes = [...editor.querySelectorAll("#questions fieldset")].map(x => x.querySelectorAll(".choice").length);
        const files = !!editor.querySelector('input[type=file]:valid') && [...editor.querySelectorAll('[type=file]')].some(x => x.files.length);
        const values = {};
        for (const x of fields()) {
            if (x.type === "radio" && !x.checked) values[x.name] ??= null;
            else values[x.name] = x.type === "checkbox" ? x.checked : x.value;
        }
        try {
            sessionStorage.setItem(key, JSON.stringify({ sizes, values, files }));
            status.textContent = files ? "Text saved in this tab. Files pending." : "Draft saved in this tab";
            warn = files;
        } catch {
            status.textContent = "Unsaved changes";
            warn = true;
        }
    }
    editor.addEventListener("input", save);
    editor.addEventListener("click", e => { if (e.target.dataset.edit) save(); });
    editor.addEventListener("submit", () => {
        sending = true;
        try { sessionStorage.setItem("pending-editor", key); } catch {}
    });
    window.addEventListener("beforeunload", event => {
        if (warn && !sending) { event.preventDefault(); event.returnValue = true; }
    });
}
const editor = document.querySelector("[data-draft]");
const prefix = "studio:" + document.body.dataset.user + ":";
if (editor) enableRecovery(editor, prefix + location.pathname + location.search);
try {
    const key = sessionStorage.getItem("pending-editor");
    if (key?.startsWith(prefix) && location.pathname.startsWith("/Studio/Build/")) sessionStorage.removeItem(key);
    sessionStorage.removeItem("pending-editor");
} catch {}
