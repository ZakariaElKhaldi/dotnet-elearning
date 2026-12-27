try {
    if (localStorage.getItem("elearning-theme") === "dark")
        document.documentElement.dataset.theme = "dark";
} catch { /* The default theme also works without storage. */ }
