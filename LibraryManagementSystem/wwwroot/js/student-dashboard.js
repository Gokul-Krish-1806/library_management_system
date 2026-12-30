document.addEventListener("DOMContentLoaded", function () {
    const sidebar = document.getElementById("sidebar");
    const menuToggle = document.getElementById("menuToggle");
    const overlay = document.getElementById("sidebarOverlay");
    const heading = document.getElementById("studentHeading");
    const catalogSearchInput = document.getElementById("catalogBookSearch");
    const noBooksMessage = document.getElementById("noBooksMessage");
    const notificationBtn = document.getElementById("notificationBtn");
    const bookRequestsToggle = document.querySelector("[data-book-requests-toggle]");
    const bookRequestsSubmenu = document.querySelector("[data-book-requests-submenu]");

    const studentMenu = document.getElementById("studentMenu");
    const studentMenuBtn = document.getElementById("studentMenuBtn");

    const sectionTitles = {
        dashboard: "Student Dashboard",
        library: "Book Status",
        browse: "Browse Books",
        account: "Account",
        requests: "Request Status"
    };

    document.querySelectorAll("img[data-fallback]").forEach(function (img) {
        img.addEventListener("error", function () {
            const fallback = img.dataset.fallback;
            if (fallback && img.src !== fallback) {
                img.src = fallback;
            }
        }, { once: true });
    });

    function closeMobileSidebar() {
        sidebar?.classList.remove("show");
        overlay?.classList.remove("show");
        menuToggle?.setAttribute("aria-expanded", "false");
    }

    function closeStudentMenu() {
        studentMenu?.classList.remove("is-open");
        studentMenuBtn?.setAttribute("aria-expanded", "false");
    }

    menuToggle?.addEventListener("click", function () {
        const isOpen = sidebar?.classList.toggle("show") ?? false;
        overlay?.classList.toggle("show", isOpen);
        menuToggle.setAttribute("aria-expanded", String(isOpen));
    });

    overlay?.addEventListener("click", closeMobileSidebar);

    studentMenuBtn?.addEventListener("click", function (e) {
        e.stopPropagation();
        const isOpen = studentMenu?.classList.toggle("is-open") ?? false;
        studentMenuBtn.setAttribute("aria-expanded", String(isOpen));
    });

    document.addEventListener("click", function (e) {
        if (studentMenu && !studentMenu.contains(e.target)) {
            closeStudentMenu();
        }
    });

    function activateSection(sectionKey, updateHash = true) {
        const key = sectionTitles[sectionKey] ? sectionKey : "dashboard";

        document.querySelectorAll("[data-section-panel]").forEach(function (panel) {
            panel.classList.toggle("is-active", panel.dataset.sectionPanel === key);
        });

        document.querySelectorAll(".sidebar-menu .menu-item[data-section], .top-navbar .nav-item[data-section]").forEach(function (item) {
            item.classList.toggle("active", item.dataset.section === key);
        });

        if (heading) {
            heading.textContent = sectionTitles[key];
        }

        if (updateHash) {
            history.replaceState(null, "", "#" + key);
        }

        if (window.innerWidth <= 768) {
            closeMobileSidebar();
        }

        applyFilter();
    }

    document.querySelectorAll("[data-section]").forEach(function (trigger) {
        trigger.addEventListener("click", function (e) {
            e.preventDefault();
            activateSection(trigger.dataset.section, true);
        });
    });

    window.addEventListener("hashchange", function () {
        const hash = (window.location.hash || "#dashboard").replace("#", "");
        activateSection(hash, false);
    });

    function applyFilter() {
        const searchValue = (catalogSearchInput?.value || "").toLowerCase().trim();
        let visibleCount = 0;

        const activePanel = document.querySelector("[data-section-panel].is-active");
        const targets = activePanel
            ? activePanel.querySelectorAll(".searchable-row, .searchable-card")
            : document.querySelectorAll(".searchable-row, .searchable-card");

        targets.forEach(function (item) {
            const matches = !searchValue || item.textContent.toLowerCase().includes(searchValue);
            item.style.display = matches ? "" : "none";
            if (matches) visibleCount++;
        });

        if (noBooksMessage) {
            noBooksMessage.hidden = targets.length === 0 || visibleCount !== 0;
        }
    }

    catalogSearchInput?.addEventListener("input", applyFilter);

    bookRequestsToggle?.addEventListener("click", function () {
        const isExpanded = bookRequestsToggle.getAttribute("aria-expanded") === "true";
        bookRequestsToggle.setAttribute("aria-expanded", String(!isExpanded));
        if (bookRequestsSubmenu) {
            bookRequestsSubmenu.hidden = isExpanded;
        }

        const icon = bookRequestsToggle.querySelector(".book-status-toggle-icon");
        if (icon) icon.textContent = isExpanded ? "+" : "−";
    });

    document.querySelectorAll("[data-request-accordion]").forEach(function (accordion) {
        const toggle = accordion.querySelector("[data-request-toggle]");
        toggle?.addEventListener("click", function () {
            const expanded = accordion.classList.toggle("is-expanded");
            toggle.setAttribute("aria-expanded", String(expanded));
            const icon = toggle.querySelector(".request-accordion-icon");
            if (icon) icon.textContent = expanded ? "−" : "+";
        });
    });

    notificationBtn?.addEventListener("click", function () {
        alert("Direct borrowing is active. Check admin-assigned due dates in your dashboard.");
    });

    const hashSection = window.location.hash.replace("#", "");
    const querySection = new URLSearchParams(window.location.search).get("tab");
    const legacyRoutes = {
        dashboard: "Index",
        account: "Account",
        browse: "BorrowBooks",
        library: "RequestStatus"
    };

    if (hashSection && legacyRoutes[hashSection]) {
        window.location.replace(`/Student/${legacyRoutes[hashSection]}`);
        return;
    }

    const pageSection = document.querySelector("[data-section-panel]")?.dataset.sectionPanel;
    const initialSection = hashSection || querySection || pageSection || "dashboard";
    activateSection(initialSection, Boolean(querySection && !hashSection));

    const bookStatusMenu = document.querySelector(".nav-status-menu");
    const bookStatusToggle = bookStatusMenu?.querySelector(":scope > .nav-item");

    bookStatusToggle?.addEventListener("click", function (e) {
        e.preventDefault();
        bookStatusMenu.classList.toggle("is-open");
    });

    document.addEventListener("click", function (e) {
        if (bookStatusMenu && !bookStatusMenu.contains(e.target)) {
            bookStatusMenu.classList.remove("is-open");
        }
    });
});