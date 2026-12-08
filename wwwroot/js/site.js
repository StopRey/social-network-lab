// Autosave: a form with data-autosave-url sends what the user types to the server,
// which keeps it in the session (not in the database) until "Save to database" is pressed.
document.querySelectorAll("form[data-autosave-url]").forEach((form) => {
    const status = form.querySelector("[data-autosave-status]");
    let timer = null;
    let submitting = false;

    const show = (text) => {
        if (status) {
            status.textContent = text;
        }
    };

    const save = async () => {
        if (submitting) {
            return;
        }

        const data = new FormData(form);
        data.delete("command");

        try {
            const response = await fetch(form.dataset.autosaveUrl, { method: "POST", body: data });
            if (!response.ok) {
                throw new Error(response.statusText);
            }
            const result = await response.json();
            show(`Draft saved in session at ${result.savedAt}`);
        } catch {
            show("Could not save the draft");
        }
    };

    const schedule = () => {
        show("Typing…");
        clearTimeout(timer);
        timer = setTimeout(save, 700);
    };

    form.addEventListener("input", schedule);
    form.addEventListener("change", schedule);
    form.addEventListener("submit", (event) => {
        submitting = true;
        clearTimeout(timer);
        // If client-side validation blocked the submit, keep autosaving.
        setTimeout(() => {
            if (event.defaultPrevented) {
                submitting = false;
            }
        }, 0);
    });
});
