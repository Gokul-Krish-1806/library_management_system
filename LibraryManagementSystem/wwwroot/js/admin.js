document.addEventListener("DOMContentLoaded", () => {
    const body = document.body;
    const sidebar = document.getElementById("adminSidebar");
    const mobileMenuBtn = document.getElementById("mobileMenuBtn");
    const pageHeading = document.getElementById("pageHeading");
    const globalSearch = document.getElementById("globalSearch");
    const requestStatusFilter = document.getElementById("requestStatusFilter");
    const finesNav = document.querySelector("[data-fines-nav]");
    const finesNavToggle = document.querySelector("[data-fines-nav-toggle]");
    const finesToggle = document.querySelector("[data-fines-toggle]");
    const finesSubmenu = document.querySelector("[data-fines-submenu]");
    const reportsNav = document.querySelector("[data-reports-nav]");
    const reportsNavToggle = document.querySelector("[data-reports-nav-toggle]");
    let activeFineFilter = body.dataset.fineFilter || "history";

    const issueStudentSearch = document.getElementById("issueStudentSearch");
    const issueStatusFilter = document.getElementById("issueStatusFilter");
    const clearIssueSearch = document.getElementById("clearIssueSearch");
    const activeIssuesTable = document.getElementById("activeIssuesTable");
    const noActiveIssuesMatch = document.getElementById("noActiveIssuesMatch");
    const finesFilterSearch = document.getElementById("finesFilterSearch");
    const finesStatusFilter = document.getElementById("finesStatusFilter");

    const tabTitles = {
        dashboard: "Admin Dashboard",
        requests: "Book Requests",
        books: "Book Management",
        fines: "Fines",
        students: "Student Management"
    };

    function activateTab(tabName, syncUrl = true) {
        const normalized = (tabName || "dashboard").toLowerCase() === "access"
            ? "dashboard"
            : (tabName || "dashboard").toLowerCase();
        const validTab = tabTitles[normalized] ? normalized : "dashboard";

        document.querySelectorAll(".nav-btn[data-tab]").forEach((btn) => {
            btn.classList.toggle("is-active", btn.dataset.tab === validTab);
        });

        document.querySelectorAll(".panel[data-panel]").forEach((panel) => {
            panel.classList.toggle("is-visible", panel.dataset.panel === validTab);
        });

        if (pageHeading) {
            pageHeading.textContent = tabTitles[validTab];
        }

        if (syncUrl) {
            const url = new URL(window.location.href);
            url.searchParams.set("tab", validTab);
            window.history.replaceState({}, "", url);
        }

        if (sidebar) {
            sidebar.classList.remove("is-open");
        }

        applySearchFilter();
    }

    window.activateAdminTab = (tabName) => activateTab(tabName);

    document.querySelectorAll(".nav-btn[data-tab]").forEach((btn) => {
        btn.addEventListener("click", () => activateTab(btn.dataset.tab));
    });

    document.querySelectorAll("[data-jump-tab]").forEach((btn) => {
        btn.addEventListener("click", () => activateTab(btn.dataset.jumpTab));
    });

    if (mobileMenuBtn && sidebar) {
        mobileMenuBtn.addEventListener("click", () => {
            sidebar.classList.toggle("is-open");
        });
    }

    function filterActiveIssuesTable() {
        if (!activeIssuesTable) return;

        const query = (issueStudentSearch?.value || "").trim().toLowerCase();
        const status = (issueStatusFilter?.value || "").trim().toLowerCase();
        const rows = activeIssuesTable.querySelectorAll("tbody tr");
        let visibleCount = 0;

        rows.forEach((row) => {
            const bookText = (row.cells[0]?.textContent || "").toLowerCase();
            const studentText = (row.cells[1]?.textContent || "").toLowerCase();
            const statusText = (row.cells[4]?.textContent || "").trim().toLowerCase();

            const matchesQuery = !query || bookText.includes(query) || studentText.includes(query);
            const matchesStatus = !status || statusText === status;
            const show = matchesQuery && matchesStatus;

            row.style.display = show ? "" : "none";
            if (show) visibleCount++;
        });

        if (noActiveIssuesMatch) {
            noActiveIssuesMatch.style.display = visibleCount === 0 ? "block" : "none";
        }
    }

    function applySearchFilter() {
        const query = (globalSearch?.value || "").trim().toLowerCase();
        const requestStatus = (requestStatusFilter?.value || "").trim().toLowerCase();
        document.querySelectorAll(".panel.is-visible .searchable-table tbody tr").forEach((row) => {
            if (row.closest("#activeIssuesTable")) return;
            const isRequestRow = row.closest("#bookRequestsTable");
            const statusText = row.cells[6]?.textContent.trim().toLowerCase() || "";
            const isFineRow = row.closest("#finesTable");
            const fineStatus = row.dataset.fineStatus || "";
            const matchesQuery = !query || row.textContent.toLowerCase().includes(query);
            const matchesStatus = !isRequestRow || !requestStatus || statusText === requestStatus;
            const matchesFineFilter = !isFineRow || activeFineFilter === "history" || fineStatus === activeFineFilter;
            row.style.display = matchesQuery && matchesStatus && matchesFineFilter ? "" : "none";
        });

        const fineQuery = (finesFilterSearch?.value || "").trim().toLowerCase();
        const fineStatus = (finesStatusFilter?.value || "").trim().toLowerCase();
        document.querySelectorAll("#finesTable tbody tr").forEach((row) => {
            const rowText = row.textContent.toLowerCase();
            const matchesGlobalQuery = !query || rowText.includes(query);
            const matchesQuery = !fineQuery || rowText.includes(fineQuery);
            const matchesStatus = !fineStatus || row.dataset.fineStatus === fineStatus;
            row.style.display = matchesGlobalQuery && matchesQuery && matchesStatus ? "" : "none";
        });

        if (globalSearch && issueStudentSearch && document.activeElement === globalSearch) {
            issueStudentSearch.value = globalSearch.value;
        }
        filterActiveIssuesTable();
    }

    if (globalSearch) {
        globalSearch.addEventListener("input", applySearchFilter);
    }

    requestStatusFilter?.addEventListener("change", applySearchFilter);
    finesFilterSearch?.addEventListener("input", applySearchFilter);
    finesStatusFilter?.addEventListener("change", applySearchFilter);

    finesNavToggle?.addEventListener("click", () => {
        const isOpen = finesNav?.classList.toggle("is-open") ?? false;
        finesNavToggle.setAttribute("aria-expanded", String(isOpen));
    });

    finesNav?.querySelectorAll(".nav-dropdown-menu a").forEach((link) => {
        link.addEventListener("click", () => {
            finesNav.classList.remove("is-open");
            finesNavToggle?.setAttribute("aria-expanded", "false");
        });
    });

    reportsNavToggle?.addEventListener("click", () => {
        const isOpen = reportsNav?.classList.toggle("is-open") ?? false;
        reportsNavToggle.setAttribute("aria-expanded", String(isOpen));
    });

    reportsNav?.querySelectorAll(".nav-dropdown-menu a").forEach((link) => {
        link.addEventListener("click", () => {
            reportsNav.classList.remove("is-open");
            reportsNavToggle?.setAttribute("aria-expanded", "false");
        });
    });

    finesToggle?.addEventListener("click", () => {
        const isExpanded = finesToggle.getAttribute("aria-expanded") === "true";
        finesToggle.setAttribute("aria-expanded", String(!isExpanded));
        if (finesSubmenu) finesSubmenu.hidden = isExpanded;
        const icon = finesToggle.querySelector(".admin-submenu-icon");
        if (icon) icon.textContent = isExpanded ? "+" : "−";
    });

    document.querySelectorAll("[data-fine-filter]").forEach((button) => {
        button.addEventListener("click", () => {
            activeFineFilter = button.dataset.fineFilter || "history";
            document.querySelectorAll("[data-fine-filter]").forEach((item) => {
                item.classList.toggle("is-active", item === button);
            });
            applySearchFilter();
        });
    });

    issueStudentSearch?.addEventListener("input", filterActiveIssuesTable);
    issueStatusFilter?.addEventListener("change", filterActiveIssuesTable);
    clearIssueSearch?.addEventListener("click", () => {
        if (issueStudentSearch) issueStudentSearch.value = "";
        if (issueStatusFilter) issueStatusFilter.value = "";
        filterActiveIssuesTable();
        issueStudentSearch?.focus();
    });

    document.querySelectorAll("form[data-confirm]").forEach((form) => {
        if (form.hasAttribute("data-http-method")) return;
        form.addEventListener("submit", (e) => {
            const message = form.getAttribute("data-confirm") || "Are you sure?";
            if (!window.confirm(message)) {
                e.preventDefault();
            }
        });
    });

    document.querySelectorAll("form[data-http-method]").forEach((form) => {
        form.addEventListener("submit", async (e) => {
            e.preventDefault();

            const confirmMessage = form.getAttribute("data-confirm");
            if (confirmMessage && !window.confirm(confirmMessage)) {
                return;
            }

            const formData = new FormData(form);
            const tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
            const headers = tokenInput ? { RequestVerificationToken: tokenInput.value } : {};

            try {
                const response = await fetch(form.action, {
                    method: form.dataset.httpMethod,
                    body: formData,
                    headers,
                    credentials: "same-origin",
                    redirect: "follow"
                });

                const contentType = response.headers.get("content-type") || "";
                const payload = contentType.includes("application/json")
                    ? await response.json()
                    : { message: await response.text() };

                if (response.ok) {
                    const targetUrl = payload.redirectUrl || response.url || window.location.href;
                    window.location.assign(targetUrl);
                    return;
                }

                console.error(`Request failed with status ${response.status}:`, payload);
                window.alert(payload.message || `Request failed (${response.status}).`);
            } catch (err) {
                console.error("Request error:", err);
                window.alert("A network error occurred while processing the request.");
            }
        });
    });

    const editModal = document.getElementById("editBookModal");
    const closeEditModal = document.getElementById("closeEditModal");
    const cancelEditModal = document.getElementById("cancelEditModal");

    function setModalOpen(open) {
        if (!editModal) return;
        editModal.classList.toggle("is-open", open);
        editModal.setAttribute("aria-hidden", String(!open));
    }

    document.querySelectorAll(".edit-book-btn").forEach((btn) => {
        btn.addEventListener("click", () => {
            document.getElementById("editBookId").value = btn.dataset.id || "";
            document.getElementById("editBookTitle").value = btn.dataset.title || "";
            document.getElementById("editBookAuthor").value = btn.dataset.author || "";
            document.getElementById("editBookCategory").value = btn.dataset.category || "";
            document.getElementById("editBookQuantity").value = btn.dataset.quantity || "0";
            setModalOpen(true);
        });
    });

    closeEditModal?.addEventListener("click", () => setModalOpen(false));
    cancelEditModal?.addEventListener("click", () => setModalOpen(false));
    editModal?.addEventListener("click", (e) => {
        if (e.target === editModal) setModalOpen(false);
    });

    document.getElementById("downloadFinesExcel")?.addEventListener("click", () => {
        const table = document.getElementById("finesTable");
        if (!table) return;

        const rows = [...table.querySelectorAll("tr")]
            .filter((row) => row.style.display !== "none")
            .map((row) => [...row.children].map((cell) => cell.textContent.trim()));
        const worksheet = rows.map((row) =>
            `<tr>${row.map((value) => `<td>${value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;")}</td>`).join("")}</tr>`
        ).join("");
        const workbook = `<table>${worksheet}</table>`;
        const blob = new Blob(["\ufeff", workbook], { type: "application/vnd.ms-excel" });
        const link = document.createElement("a");
        link.href = URL.createObjectURL(blob);
        link.download = "book-nest-fines.xls";
        link.click();
        URL.revokeObjectURL(link.href);
    });

    document.getElementById("downloadRequestsExcel")?.addEventListener("click", () => {
        const table = document.getElementById("bookRequestsTable");
        if (!table) return;

        const rows = [...table.querySelectorAll("tr")]
            .filter((row) => row.style.display !== "none")
            .map((row) => [...row.children].map((cell) => cell.textContent.trim()));
        const worksheet = rows.map((row) =>
            `<tr>${row.map((value) => `<td>${value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;")}</td>`).join("")}</tr>`
        ).join("");
        const blob = new Blob(["\ufeff", `<table>${worksheet}</table>`], { type: "application/vnd.ms-excel" });
        const link = document.createElement("a");
        link.href = URL.createObjectURL(blob);
        link.download = "book-nest-requests.xls";
        link.click();
        URL.revokeObjectURL(link.href);
    });

    document.getElementById("printReportBtn")?.addEventListener("click", () => {
        body.classList.add("print-fines-only");
        window.addEventListener("afterprint", () => body.classList.remove("print-fines-only"), { once: true });
        window.print();
    });

    document.getElementById("printRequestsBtn")?.addEventListener("click", () => {
        body.classList.add("print-requests-only");
        window.addEventListener("afterprint", () => body.classList.remove("print-requests-only"), { once: true });
        window.print();
    });

    const initialTab =
        body.dataset.activeTab ||
        new URLSearchParams(window.location.search).get("tab") ||
        "dashboard";

    if (tabTitles[initialTab]) {
        activateTab(initialTab, false);

        if (initialTab === "fines" && finesToggle && finesSubmenu) {
            finesToggle.setAttribute("aria-expanded", "true");
            finesSubmenu.hidden = false;
            const icon = finesToggle.querySelector(".admin-submenu-icon");
            if (icon) icon.textContent = "−";
        }
    }
});