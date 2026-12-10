(() => {
    "use strict";
    const shell = document.getElementById("admin-shell");
    const sidebar = document.getElementById("admin-sidebar");
    const toggle = document.getElementById("nav-toggle");
    const profile = document.getElementById("profile-menu");
    if (!shell || !sidebar || !toggle) return;
    const mobile = window.matchMedia("(max-width: 900px)");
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
        if (event.key !== "Escape" || document.querySelector("dialog[open]")) return;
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

/* Common form feedback; preserve normal MVC form submission. */
(() => {
    "use strict";
    const busy = new Map();
    const approved = new WeakSet();
    let pending = null;
    const dialog = document.createElement("dialog");
    dialog.className = "confirm-dialog";
    dialog.setAttribute("aria-labelledby", "confirm-title");
    dialog.setAttribute("aria-describedby", "confirm-message");
    dialog.innerHTML = '<h2 id="confirm-title">Confirm action</h2><p id="confirm-message"></p><div class="form-actions"><button type="button" class="secondary-button" data-cancel>Cancel</button><button type="button" class="primary-button" data-confirm>Confirm</button></div>';
    document.body.append(dialog);
    const cancel = dialog.querySelector("[data-cancel]");
    cancel.addEventListener("click", () => dialog.close("cancel"));
    dialog.querySelector("[data-confirm]").addEventListener("click", () => dialog.close("confirm"));
    dialog.addEventListener("close", () => {
        const item = pending;
        pending = null;
        if (!item) return;
        if (dialog.returnValue !== "confirm") { item.focus?.focus(); return; }
        approved.add(item.form);
        try {
            if (item.submitter) item.form.requestSubmit(item.submitter);
            else item.form.requestSubmit();
        } finally { approved.delete(item.form); }
    });
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || form.method.toLowerCase() !== "post" || event.defaultPrevented) return;
        if (busy.has(form) || pending) { event.preventDefault(); return; }
        const message = form.dataset.confirm;
        if (message && !approved.has(form)) {
            if (typeof dialog.showModal === "function") {
                event.preventDefault();
                pending = {form, submitter: event.submitter, focus: document.activeElement};
                dialog.returnValue = "";
                dialog.querySelector("#confirm-message").textContent = message;
                dialog.showModal();
                cancel.focus();
                return;
            }
            if (!window.confirm(message)) { event.preventDefault(); return; }
        }
        const buttons = Array.from(form.querySelectorAll('button[type="submit"],input[type="submit"],button:not([type])'));
        const state = buttons.map(button => ({button, aria: button.getAttribute("aria-disabled")}));
        form.setAttribute("aria-busy", "true");
        buttons.forEach(button => button.setAttribute("aria-disabled", "true"));
        const status = document.createElement("span");
        status.className = "submit-status";
        status.setAttribute("role", "status");
        status.textContent = "Processing…";
        if (event.submitter) event.submitter.insertAdjacentElement("afterend", status);
        else form.append(status);
        busy.set(form,{state,status});
    });
    window.addEventListener("pageshow", () => {
        for (const [form,data] of busy) {
            form.removeAttribute("aria-busy");
            for (const {button,aria} of data.state) {
                if (aria === null) button.removeAttribute("aria-disabled");
                else button.setAttribute("aria-disabled",aria);
            }
            data.status.remove();
        }
        busy.clear();
    });
    document.querySelectorAll(".form-success").forEach(message => {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "feedback-dismiss";
        button.setAttribute("aria-label","Dismiss notification");
        button.textContent = "×";
        button.addEventListener("click", () => {
            message.hidden = true;
            document.querySelector("main")?.focus();
        });
        message.append(button);
    });
    document.querySelectorAll("[data-valmsg-for]").forEach(message => {
        const field = Array.from(message.closest("form")?.elements ?? []).find(el => el.name === message.dataset.valmsgFor);
        if (!field) return;
        if (!message.id) message.id = "validation-" + field.id;
        const described = (field.getAttribute("aria-describedby") || "").split(/\s+/).filter(Boolean);
        if (!described.includes(message.id)) field.setAttribute("aria-describedby",[...described,message.id].join(" "));
        if (message.classList.contains("field-validation-error")) field.setAttribute("aria-invalid","true");
    });
})();

/* Password visibility is local to the current input; nothing is stored. */
document.querySelectorAll("[data-password-toggle]").forEach(button => {
    const input=document.getElementById(button.dataset.passwordToggle);
    if (!(input instanceof HTMLInputElement)) return;
    button.hidden=false;
    button.addEventListener("click",()=>{
        const visible=input.type==="password";
        input.type=visible?"text":"password";
        button.textContent=visible?"Hide":"Show";
        button.setAttribute("aria-pressed",String(visible));
    });
});

/* Shared logo fallback and local upload preview. */
document.querySelectorAll(".brand-logo").forEach(image=>{
    const fallback=()=>{
        image.hidden=true;
        const mark=image.closest(".brand-mark");
        mark?.classList.remove("brand-image");
        const initials=mark?.querySelector(".brand-initials");
        if(initials) initials.hidden=false;
    };
    image.addEventListener("error",fallback);
    if(image.complete&&!image.naturalWidth) fallback();
});
(() => {
    const file=document.getElementById("logoFile");
    const preview=document.getElementById("logo-preview");
    if(!file||!preview) return;
    const empty=document.getElementById("logo-empty");
    const saved=preview.getAttribute("src");
    let objectUrl=null;
    const release=()=>{if(objectUrl){URL.revokeObjectURL(objectUrl);objectUrl=null;}};
    file.addEventListener("change",()=>{
        release();
        file.setCustomValidity("");
        const selected=file.files?.[0];
        if(selected && selected.size>1048576) file.setCustomValidity("Logo must be 1 MB or smaller.");
        else if(selected && selected.type && !["image/png","image/jpeg","image/webp"].includes(selected.type))
            file.setCustomValidity("Choose a PNG, JPEG or WebP image.");
        if(selected&&file.validity.valid){
            objectUrl=URL.createObjectURL(selected);
            preview.src=objectUrl; preview.hidden=false;
            if(empty)empty.hidden=true;
        } else {
            if(saved)preview.src=saved; else preview.removeAttribute("src");
            preview.hidden=!saved;
            if(empty)empty.hidden=!!saved;
        }
    });
    window.addEventListener("pagehide",release);
})();

/* Common selection tools. Filtering never disables or unchecks hidden roles. */
document.querySelectorAll("[data-selection-tools]").forEach(toolbar=>{
    const form=toolbar.closest("form");
    if(!form)return;
    const boxes=Array.from(form.querySelectorAll('input[type="checkbox"][name="permissionIds"],input[type="checkbox"][name="roleIds"]'));
    const count=toolbar.querySelector("[data-selection-count]");
    const update=()=>{if(count)count.textContent=boxes.filter(b=>b.checked).length+" of "+boxes.length+" selected";};
    toolbar.hidden=false;
    form.addEventListener("change",event=>{
        const target=event.target;
        if(!boxes.includes(target))return;
        // Mirror existing settings.edit prerequisite; server still validates it.
        const view=boxes.find(b=>b.dataset.permission==="settings.view");
        const edit=boxes.find(b=>b.dataset.permission==="settings.edit");
        if(target===edit&&edit.checked&&view)view.checked=true;
        if(target===view&&!view.checked&&edit)edit.checked=false;
        update();
    });
    toolbar.querySelector("[data-select-all]")?.addEventListener("click",()=>{boxes.forEach(b=>{if(!b.disabled)b.checked=true;});update();});
    toolbar.querySelector("[data-clear-all]")?.addEventListener("click",()=>{boxes.forEach(b=>{if(!b.disabled)b.checked=false;});update();});
    const search=toolbar.querySelector("[data-role-search]");
    const options=Array.from(form.querySelectorAll("[data-role-option]"));
    search?.addEventListener("input",()=>{
        const term=search.value.trim().toLowerCase();
        options.forEach(option=>option.hidden=!option.textContent.toLowerCase().includes(term));
        const empty=form.querySelector("[data-role-empty]");
        if(empty)empty.hidden=options.some(option=>!option.hidden);
    });
    // An Enter key in the local search must not submit the role assignment.
    search?.addEventListener("keydown",event=>{if(event.key==="Enter")event.preventDefault();});
    window.addEventListener("pageshow",update);
    update();
});

/* Fast, opt-in keyboard data entry. Preserve native textarea, select, checkbox and file input behavior. */
(() => {
    const usable=el=>el instanceof HTMLElement && !el.matches(":disabled,[readonly],[type=hidden]") &&
        !el.closest("[hidden]") && el.getClientRects().length>0;
    const fields=form=>Array.from(form.elements).filter(el=>usable(el)&&
        el.matches("input:not([type=button]):not([type=submit]):not([type=reset]):not([type=image]),select,textarea"));
    const submit=form=>Array.from(form.elements).find(el=>usable(el)&&el.matches('button[type=submit],input[type=submit]'));
    document.querySelectorAll("[data-match-password]").forEach(confirm=>{
        const first=document.getElementById(confirm.dataset.matchPassword);
        if(!first)return;
        const message=confirm.closest(".form-grid")?.querySelector("[data-password-mismatch]");
        const validate=()=>{
            const mismatch=confirm.value.length>0&&confirm.value!==first.value;
            confirm.setCustomValidity(mismatch?"Passwords do not match.":"");
            if(message)message.hidden=!mismatch;
        };
        first.addEventListener("input",validate);
        confirm.addEventListener("input",validate);
        window.addEventListener("pageshow",validate);
        validate();
    });
    document.addEventListener("keydown",event=>{
        if(event.key!=="Enter"||event.defaultPrevented||event.isComposing||event.ctrlKey||event.altKey||event.metaKey||event.shiftKey||document.querySelector("dialog[open]"))return;
        const target=event.target;
        const form=target.form;
        if(!form?.dataset.entryFlow)return;
        if(event.repeat && target.matches('button[type=submit],input[type=submit]')){event.preventDefault();return;}
        if(!target.matches('input:is([type=text],[type=password],[type=email],[type=tel],[type=number],[type=search],:not([type]))')||!usable(target))return;
        event.preventDefault();
        if(event.repeat||form.hasAttribute("aria-busy")||!target.reportValidity())return;
        const all=fields(form);
        const next=all[all.indexOf(target)+1];
        if(next){next.focus();return;}
        const save=submit(form);
        if(!save)return;
        if(form.dataset.entryFlow==="submit")form.requestSubmit(save);
        else save.focus();
    });
    // Only initial desktop navigation; never force a mobile soft keyboard or steal restored focus.
    const nav=performance.getEntriesByType("navigation")[0];
    if(nav?.type!=="back_forward" && window.matchMedia("(hover: hover) and (pointer: fine)").matches &&
        (document.activeElement===document.body||document.activeElement===document.documentElement)){
        const invalid=Array.from(document.querySelectorAll("[aria-invalid=true],.input-validation-error")).find(usable);
        const error=Array.from(document.querySelectorAll(".form-errors:not(.validation-summary-valid)")).find(el=>el.textContent.trim()&&usable(el));
        const first=Array.from(document.querySelectorAll("[data-entry-focus]")).find(usable);
        if(invalid)invalid.focus();
        else if(error){error.tabIndex=-1;error.focus();}
        else first?.focus({preventScroll:true});
    }
})();
/* Shared row action disclosure: keep the native keyboard order, but put the panel above scrolling tables. */
(() => {
    const menus=Array.from(document.querySelectorAll(".row-actions"));
    const position=details=>{
        const panel=details.querySelector(".row-action-list");
        const summary=details.querySelector("summary");
        if(!panel||!summary||!details.open)return;
        const anchor=summary.getBoundingClientRect();
        const wrap=details.closest(".user-table-wrap")?.getBoundingClientRect();
        if(anchor.bottom<0||anchor.top>innerHeight||anchor.right<0||anchor.left>innerWidth||
            (wrap&&(anchor.right<=wrap.left||anchor.left>=wrap.right))){details.open=false;return;}
        const gap=6, edge=8;
        const width=panel.offsetWidth;
        const below=innerHeight-anchor.bottom-gap-edge, above=anchor.top-gap-edge;
        const up=panel.scrollHeight>below&&above>below;
        panel.style.maxHeight=Math.max(0,up?above:below)+"px";
        const height=panel.offsetHeight;
        panel.style.left=Math.max(edge,Math.min(anchor.right-width,innerWidth-width-edge))+"px";
        panel.style.top=Math.max(edge,up?anchor.top-gap-height:anchor.bottom+gap)+"px";
    };
    menus.forEach(details=>{
        const panel=details.querySelector(".row-action-list");
        if(!panel)return;
        details.classList.add("floating-actions");
        const topLayer=typeof panel.showPopover==="function";
        if(topLayer)panel.setAttribute("popover","manual");
        const sync=()=>{
            if(details.open){
                menus.forEach(other=>{if(other!==details)other.open=false;});
                if(topLayer&&!panel.matches(":popover-open"))panel.showPopover();
                position(details);
            }else if(topLayer&&panel.matches(":popover-open"))panel.hidePopover();
        };
        details.addEventListener("toggle",sync);
        sync();
    });
    document.addEventListener("click",event=>{
        if(document.querySelector("dialog[open]")||event.target.closest("dialog"))return;
        menus.forEach(details=>{if(details.open&&!details.contains(event.target))details.open=false;});
    });
    document.addEventListener("keydown",event=>{
        if(event.key!=="Escape"||document.querySelector("dialog[open]"))return;
        const details=document.activeElement?.closest(".row-actions[open]")||menus.find(menu=>menu.open);
        if(details){details.open=false;details.querySelector("summary")?.focus();event.preventDefault();}
    });
    document.addEventListener("focusin",event=>{
        if(document.querySelector("dialog[open]")||event.target.closest("dialog"))return;
        menus.forEach(details=>{if(details.open&&!details.contains(event.target))details.open=false;});
    });
    const reposition=()=>menus.filter(details=>details.open).forEach(position);
    window.addEventListener("resize",reposition);
    window.addEventListener("scroll",event=>{if(!event.target.closest?.(".row-action-list"))reposition();},true);
    window.addEventListener("pageshow",reposition);
})();

/* Indicate when a data table needs horizontal scrolling, including after sidebar resize. */
document.querySelectorAll(".user-table-wrap").forEach((wrap,index)=>{
    const table=wrap.querySelector("table");
    if(!table)return;
    const hint=document.createElement("p");
    hint.className="table-scroll-hint";
    hint.id="table-scroll-hint-"+index;
    hint.textContent="Scroll horizontally to see more columns and actions.";
    hint.hidden=true;
    wrap.after(hint);
    const update=()=>{
        const overflow=wrap.scrollWidth>wrap.clientWidth+2;
        hint.hidden=!overflow;
        const ids=(wrap.getAttribute("aria-describedby")||"").split(/\s+/).filter(id=>id&&id!==hint.id);
        if(overflow)ids.push(hint.id);
        if(ids.length)wrap.setAttribute("aria-describedby",ids.join(" "));
        else wrap.removeAttribute("aria-describedby");
    };
    if(!wrap.hasAttribute("tabindex"))wrap.tabIndex=0;
    if(typeof ResizeObserver==="function"){
        const observer=new ResizeObserver(update);
        observer.observe(wrap);
        observer.observe(table);
    }else window.addEventListener("resize",update);
    update();
});
