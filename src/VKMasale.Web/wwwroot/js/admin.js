(() => {
    "use strict";
    const shell = document.getElementById("admin-shell");
    const sidebar = document.getElementById("admin-sidebar");
    const toggle = document.getElementById("nav-toggle");
    const profile = document.getElementById("profile-menu");
    if (!shell || !sidebar || !toggle) return;
    const mobile = window.matchMedia("(max-width: 760px)");
    const key = "vkmasale.sidebar.collapsed";
    let collapsed = false;
    let mobileOpen = false;
    try { collapsed = localStorage.getItem(key) === "true"; } catch { /* optional preference */ }
    function render() {
        const small = mobile.matches;
        shell.classList.toggle("sidebar-collapsed", !small && collapsed);
        sidebar.hidden = small && !mobileOpen;
        toggle.setAttribute("aria-expanded", String(small ? mobileOpen : !collapsed));
        toggle.setAttribute("aria-label", small ? (mobileOpen ? "Close navigation" : "Open navigation") : (collapsed ? "Expand navigation" : "Collapse navigation"));
    }
    toggle.addEventListener("click", () => {
        if (mobile.matches) mobileOpen = !mobileOpen;
        else {
            collapsed = !collapsed;
            try { localStorage.setItem(key, String(collapsed)); } catch { /* optional preference */ }
        }
        render();
    });
    mobile.addEventListener("change", () => {
        if (mobile.matches && sidebar.contains(document.activeElement)) toggle.focus();
        mobileOpen = false;
        render();
    });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape") return;
        if (profile?.open) {
            profile.open = false;
            profile.querySelector("summary")?.focus();
        } else if (mobile.matches && mobileOpen) {
            mobileOpen = false;
            render();
            toggle.focus();
        }
    });
    document.addEventListener("click", event => {
        if (profile?.open && !profile.contains(event.target)) profile.open = false;
    });
    toggle.hidden = false;
    render();
})();
