document.querySelector("#print")?.addEventListener("click", () => window.print());
for (const form of document.querySelectorAll("[data-confirm]")) {
    form.addEventListener("submit", event => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
}

const video = document.querySelector("video[data-seconds]");
if (video) {
    const form = document.querySelector("#bookmark");
    function resume() {
        if (Number(video.dataset.seconds) < video.duration) video.currentTime = Number(video.dataset.seconds);
    }
    if (video.readyState) resume();
    else video.addEventListener("loadedmetadata", resume, { once: true });

    function savePosition() {
        const data = new FormData(form);
        data.set("seconds", Math.floor(video.currentTime));
        navigator.sendBeacon(form.action, data);
    }
    video.addEventListener("pause", savePosition);
    window.addEventListener("pagehide", savePosition);
}

const questions = document.querySelector("#questions");
if (questions) {
    function updateFields() {
        const groups = [...questions.children];
        document.querySelector('[data-edit="new"]').disabled = groups.length >= 30;
        groups.forEach((group, index) => {
            group.querySelector("legend").textContent = "Question " + (index + 1);
            const prefix = "Questions[" + index + "].";
            group.querySelector("label input").name = prefix + "Text";
            const choices = group.querySelectorAll(".choice");
            choices.forEach((choice, i) => {
                const [radio, text] = choice.querySelectorAll("input");
                radio.name = prefix + "CorrectAnswerIndex";
                radio.value = i;
                radio.setAttribute("aria-label", "Correct answer " + (i + 1));
                text.name = prefix + "Answers[" + i + "]";
                text.setAttribute("aria-label", "Answer " + (i + 1));
            });
            group.querySelector('[data-edit="trim"]').disabled = choices.length <= 2;
            group.querySelector('[data-edit="add"]').disabled = choices.length >= 4;
            group.querySelector('[data-edit="remove"]').disabled = groups.length <= 1;
        });
    }

    function emptyCopy(source) {
        const copy = source.cloneNode(true);
        for (const input of copy.querySelectorAll("input")) {
            input.checked = false;
            input.value = "";
        }
        return copy;
    }

    updateFields();
    document.querySelector("#quiz").addEventListener("click", event => {
        const action = event.target.dataset.edit;
        if (!action) return;
        const group = event.target.closest("fieldset");
        const options = group?.querySelector(".options");
        if (action === "new") {
            const copy = emptyCopy(questions.firstElementChild);
            questions.append(copy);
            copy.querySelector("input").focus();
        }
        if (action === "remove") group.remove();
        if (action === "add") options.append(emptyCopy(options.firstElementChild));
        if (action === "trim") options.lastElementChild.remove();
        updateFields();
    });
}
