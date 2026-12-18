document.addEventListener("DOMContentLoaded", function () {
    // Active sidebar navigation highlight
    const currentPath = window.location.pathname.toLowerCase();
    const sidebarLinks = document.querySelectorAll(".sidebar-link");

    sidebarLinks.forEach(function (link) {
        link.classList.remove("active");
        const href = (link.getAttribute("href") || "").toLowerCase();
        if (href === "/" && (currentPath === "/" || currentPath === "/home" || currentPath === "/home/index")) {
            link.classList.add("active");
        } else if (href !== "/" && href !== "" && currentPath.startsWith(href)) {
            link.classList.add("active");
        }
    });

    // Responsive sidebar drawer toggle
    const toggleBtn = document.getElementById("sidebarToggleBtn");
    const closeBtn = document.getElementById("sidebarCloseBtn");
    const sidebar = document.getElementById("appSidebar");
    const backdrop = document.getElementById("sidebarBackdrop");

    function toggleSidebar(forceOpen) {
        if (!sidebar || !backdrop) return;
        const shouldOpen = typeof forceOpen === "boolean" ? forceOpen : !sidebar.classList.contains("open");
        sidebar.classList.toggle("open", shouldOpen);
        backdrop.classList.toggle("open", shouldOpen);
    }

    if (toggleBtn) {
        toggleBtn.addEventListener("click", function () { toggleSidebar(); });
    }
    if (closeBtn) {
        closeBtn.addEventListener("click", function () { toggleSidebar(false); });
    }
    if (backdrop) {
        backdrop.addEventListener("click", function () { toggleSidebar(false); });
    }

    // Reusable Delete Confirmation Modal
    let pendingDeleteForm = null;
    const deleteModalEl = document.getElementById("deleteConfirmModal");
    const deleteModalBody = document.getElementById("deleteConfirmModalBody");
    const deleteConfirmBtn = document.getElementById("deleteConfirmSubmitBtn");

    if (deleteModalEl && deleteConfirmBtn) {
        const bsModal = new bootstrap.Modal(deleteModalEl);

        document.addEventListener("submit", function (e) {
            const form = e.target;
            if (form && form.classList && form.classList.contains("js-delete-form")) {
                if (form.dataset.confirmed === "true") return;
                e.preventDefault();
                pendingDeleteForm = form;
                const message = form.dataset.confirmMessage || "Are you sure you want to delete this record?";
                if (deleteModalBody) {
                    deleteModalBody.textContent = message;
                }
                bsModal.show();
            }
        });

        deleteConfirmBtn.addEventListener("click", function () {
            if (pendingDeleteForm) {
                pendingDeleteForm.dataset.confirmed = "true";
                pendingDeleteForm.submit();
            }
        });
    }
});
