// Staybnb site-wide behaviour.
(function () {
    // Mobile sidebar toggle for the Host/Admin dashboard layout.
    var toggle = document.getElementById("sbSidebarToggle");
    var sidebar = document.getElementById("sbSidebar");
    if (toggle && sidebar) {
        toggle.addEventListener("click", function () {
            sidebar.classList.toggle("open");
        });
    }

    // Confirm destructive/irreversible actions: <form data-confirm="Are you sure?">
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            if (!window.confirm(form.getAttribute("data-confirm"))) {
                e.preventDefault();
            }
        });
    });
})();
