const menu = document.querySelector("#menu");
const links = document.querySelector("#links");

function showMenu(open) {
    menu.setAttribute("aria-expanded", String(open));
    links.classList.toggle("open", open);
}

menu.addEventListener("click", () => {
    showMenu(menu.getAttribute("aria-expanded") !== "true");
    if (links.classList.contains("open")) links.querySelector("a").focus();
});
document.addEventListener("click", event => {
    if (!menu.contains(event.target)) showMenu(false);
});
document.addEventListener("keydown", event => {
    if (event.key === "Escape" && links.classList.contains("open")) {
        showMenu(false);
        menu.focus();
    }
});

for (const trigger of document.querySelectorAll("[data-lesson]")) {
    trigger.addEventListener("click", event => {
        event.preventDefault();
        trigger.closest("dialog")?.close();
        const dialog = document.getElementById(trigger.dataset.lesson);
        dialog.querySelectorAll(".result, [role=status] p").forEach(el => el.hidden = true);
        dialog.querySelectorAll("fieldset button").forEach(button => {
            button.disabled = false;
            button.className = "";
        });
        dialog.showModal();
        dialog.scrollTop = 0;
    });
}

for (const dialog of document.querySelectorAll("dialog")) {
    const quiz = dialog.querySelector("fieldset");
    const options = quiz.querySelectorAll("button");
    options.forEach((button, index) => {
        button.addEventListener("click", () => {
            const correct = index === Number(quiz.dataset.answer);
            button.className = correct ? "right" : "wrong";
            dialog.querySelector(".retry").hidden = correct;
            dialog.querySelector(".success").hidden = !correct;
            dialog.querySelector(".result").hidden = !correct;
            if (correct) {
                options.forEach(option => option.disabled = true);
                dialog.querySelector(".result button").focus();
            } else {
                dialog.querySelector(".retry").scrollIntoView({ block: "nearest" });
            }
        });
    });
}
