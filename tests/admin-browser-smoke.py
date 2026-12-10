"""Real Chromium keyboard and layout acceptance using temporary CI records."""
import os, pathlib, base64, re, json, statistics
from playwright.sync_api import sync_playwright, expect
base="http://127.0.0.1:5082"
screens=pathlib.Path("artifacts/admin-ui")
screens.mkdir(parents=True,exist_ok=True)
with sync_playwright() as pw:
    browser=pw.chromium.launch()
    context=browser.new_context(viewport={"width":1440,"height":900})
    page=context.new_page()
    errors=[]
    page.on("pageerror",lambda error:errors.append(str(error)))
    def go(path):
        response=page.goto(base+path)
        assert response is not None and response.ok,(path,response.status if response else None)
    def check_width():
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 2"),page.url
    go("/admin/login")
    expect(page.locator("#Username")).to_be_focused()
    page.screenshot(path=str(screens/"login-desktop.png"),full_page=True)
    page.locator("#Username").fill(os.environ["VK_BOOTSTRAP_USERNAME"])
    page.locator("#Username").press("Enter")
    expect(page.locator("#Password")).to_be_focused()
    page.locator("#Password").fill(os.environ["VK_BOOTSTRAP_PASSWORD"])
    toggle=page.locator('[data-password-toggle="Password"]')
    toggle.click()
    expect(page.locator("#Password")).to_have_attribute("type","text")
    toggle.click()
    expect(page.locator("#Password")).to_have_attribute("type","password")
    page.locator("#Password").press("Enter")
    expect(page.locator("#admin-shell")).to_be_visible()
    page.locator("#profile-menu summary").click()
    page.get_by_role("link",name="My profile").click()
    expect(page.get_by_role("heading",name="My profile")).to_be_visible()
    expect(page.locator("#currentPassword")).to_be_focused()
    check_width()
    go("/admin/users/create")
    expect(page.locator("#DisplayName")).to_be_focused()
    page.locator("#DisplayName").press("Enter")
    expect(page.locator("#DisplayName")).to_be_focused()
    page.locator("#DisplayName").fill("Browser test only")
    page.locator("#DisplayName").press("Enter")
    expect(page.locator("#Username")).to_be_focused()
    page.locator("#Username").fill("browser_example")
    page.locator("#Username").press("Enter")
    expect(page.locator("#Password")).to_be_focused()
    page.locator("#Password").fill("ExamplePassword123!")
    page.locator("#Password").press("Enter")
    expect(page.locator("#ConfirmPassword")).to_be_focused()
    page.locator("#ConfirmPassword").fill("DifferentPassword123!")
    expect(page.locator("[data-password-mismatch]")).to_be_visible()
    page.locator("#ConfirmPassword").press("Enter")
    expect(page.locator("#ConfirmPassword")).to_be_focused()
    page.locator("#ConfirmPassword").fill("ExamplePassword123!")
    expect(page.locator("[data-password-mismatch]")).to_be_hidden()
    page.locator("#ConfirmPassword").press("Enter")
    expect(page.get_by_role("button",name="Save user")).to_be_focused()
    # No user is created; leave via the existing Cancel link.
    page.get_by_role("link",name="Cancel").click()
    expect(page.locator("#search")).to_be_focused()
    page.locator("#search").fill("test_employee")
    page.locator("#search").press("Enter")
    expect(page.locator("[data-user-total]")).to_have_attribute("data-user-total","1")
    row=page.locator(".action-buttons").first
    expect(row.locator(".action-button")).to_have_count(4)
    assert row.locator(".action-button").first.bounding_box()["height"]>=32
    for selector,size in [("body","15px"),("h1","26px"),("#search","15px"),("label[for='search']","14px"),(".user-table th","14px"),(".user-table td","15px"),(".action-button","14px"),(".activity-status","13px"),(".footer","13px"),(".nav-heading","12px")]:
        expect(page.locator(selector).first).to_have_css("font-size",size)
    for button in row.locator(".action-button").all():
        expect(button).to_have_css("color","rgb(255, 255, 255)")
    expect(row.locator(".action-edit")).to_have_css("background-color","rgb(29, 78, 216)")
    expect(row.locator(".action-permission")).to_have_css("background-color","rgb(109, 40, 217)")
    expect(row.locator(".action-reset")).to_have_css("background-color","rgb(146, 64, 14)")

    assert page.locator(".row-actions").count()==0
    page.screenshot(path=str(screens/"actions-desktop.png"))
    assert page.locator("nav[aria-label='User list pagination']").count()==0
    expect(page.get_by_role("columnheader",name="Last login (IST)")).to_be_visible()
    edit_url=row.get_by_role("link",name="Edit").get_attribute("href")
    assign_url=row.get_by_role("link",name="Assign roles").get_attribute("href")
    reset_url=row.get_by_role("link",name="Reset password").get_attribute("href")
    filtered_url=page.url
    for target in [edit_url,assign_url,reset_url]:
        go(target)
        page.get_by_role("link",name="Cancel").click()
        expect(page).to_have_url(filtered_url)
        expect(page.locator("#search")).to_have_value("test_employee")
    go(edit_url)
    page.get_by_role("button",name="Save user").click()
    expect(page).to_have_url(filtered_url)
    expect(page.get_by_role("status").filter(has_text="User details updated successfully.")).to_be_visible()
    # A forged cross-origin return URL must fall back to the fixed list.
    go(edit_url.split("?")[0]+"?returnUrl=https%3A%2F%2Fexample.invalid%2F")
    expect(page.get_by_role("link",name="Cancel")).to_have_attribute("href","/admin/users")
    page.get_by_role("button",name="Save user").click()
    expect(page).to_have_url(base+"/admin/users")
    page.goto(filtered_url)
    status=row.locator("button[type=submit]")
    status.click()
    expect(page.locator("dialog[open]")).to_be_visible()
    page.keyboard.press("Escape")
    expect(status).to_be_focused()
    row.get_by_role("link",name="Reset password").focus()
    row.get_by_role("link",name="Reset password").press("Enter")
    expect(page.locator("#password")).to_be_focused()
    page.locator("#password").fill("ExamplePassword123!")
    page.locator("#password").press("Enter")
    expect(page.locator("#confirmPassword")).to_be_focused()
    page.locator("#confirmPassword").fill("ExamplePassword123!")
    page.locator("#confirmPassword").press("Enter")
    page.get_by_role("button",name="Reset password").press("Enter")
    expect(page.locator("dialog[open]")).to_be_visible()
    page.screenshot(path=str(screens/"confirmation-desktop.png"))
    page.keyboard.press("Escape")
    expect(page.locator("dialog[open]")).to_have_count(0)
    expect(page.get_by_role("button",name="Reset password")).to_be_focused()
    go("/admin/settings")
    expect(page.locator("#CompanyName")).to_be_focused()
    page.locator("#CompanyName").press("Enter")
    expect(page.locator("#GstNumber")).to_be_focused()
    page.locator("#Address").fill("Line 1")
    page.locator("#Address").press("Enter")
    assert page.locator("#Address").input_value().endswith("\n")
    # Native upload stays accessible, keeps the existing validation and previews locally.
    upload=page.locator("#logoFile")
    expect(upload).to_have_attribute("aria-describedby",re.compile(r"(?:^|\s)logo-help(?:\s|$)"))
    expect(upload).to_have_attribute("aria-describedby",re.compile(r"(?:^|\s)validation-logoFile(?:\s|$)"))
    upload.set_input_files({"name":"preview.png","mimeType":"image/png","buffer":base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jP1sAAAAASUVORK5CYII=")})
    expect(page.locator("#logo-preview")).to_be_visible()
    expect(page.locator("#logo-preview")).to_have_attribute("src",re.compile("^blob:"))
    upload.set_input_files({"name":"oversize.png","mimeType":"image/png","buffer":b"0"*1048577})
    assert not upload.evaluate("el=>el.validity.valid")
    upload.set_input_files([])
    assert upload.evaluate("el=>el.validity.valid")
    go("/admin/permissions")
    permission_url=page.get_by_role("link",name="Configure permissions").first.get_attribute("href")
    go(permission_url)
    edit_permission=page.locator('[data-permission="settings.edit"]')
    view_permission=page.locator('[data-permission="settings.view"]')
    page.locator("[data-clear-all]").click()
    edit_permission.check()
    expect(view_permission).to_be_checked()
    expect(edit_permission.locator("xpath=ancestor::td")).to_have_css("background-color","rgb(239, 246, 255)")
    view_permission.uncheck()
    expect(edit_permission).not_to_be_checked()
    # Leave without saving: permission changes are only local to this browser page.
    go("/admin/permissions?search=Admin")
    filtered_permissions=page.url
    page.get_by_role("link",name="Configure permissions").first.click()
    page.get_by_role("link",name="Cancel").click()
    expect(page).to_have_url(filtered_permissions)
    routes=["preview","settings","users","users/create","roles","permissions","audit","profile",
            edit_url.split("?")[0].removeprefix("/admin/"),assign_url.split("?")[0].removeprefix("/admin/"),
            reset_url.split("?")[0].removeprefix("/admin/"),permission_url.split("?")[0].removeprefix("/admin/")]
    for width,height in [(1440,900),(768,1024),(390,844)]:
        page.set_viewport_size({"width":width,"height":height})
        for route in routes:
            go("/admin/"+route)
            check_width()
            if route=="settings":
                columns=page.locator(".settings-panel .form-grid").first.evaluate("el=>getComputedStyle(el).gridTemplateColumns.split(' ').length")
                assert columns=={1440:4,768:2,390:1}[width],(width,columns)
            if width<=900:
                expect(page.locator("#admin-sidebar")).to_be_hidden()
            # Table overflow belongs to its own scroll region; labels and status must not split into individual letters.
            for wrap in page.locator(".user-table-wrap").all():
                assert wrap.evaluate("el=>el.scrollWidth>=el.clientWidth")
                if wrap.evaluate("el=>el.scrollWidth>el.clientWidth+2"):
                    expect(wrap.locator("xpath=following-sibling::*[1]")).to_be_visible()
                    assert wrap.evaluate("el=>getComputedStyle(el).overflowX in {auto:1,scroll:1}")
                    wrap.evaluate("el=>el.scrollLeft=el.scrollWidth")
                    assert wrap.evaluate("el=>el.scrollLeft>0")
                    wrap.evaluate("el=>el.scrollLeft=0")
                assert wrap.evaluate("el=>Array.from(el.querySelectorAll('td')).every(td=>getComputedStyle(td).overflowWrap!=='anywhere')")
            page.screenshot(path=str(screens/(route.replace("/","-")+"-"+str(width)+".png")),full_page=True)
    # Direct actions stay visible, clickable and contained by the scrolling table.
    for width,height in [(1440,900),(768,1024),(390,844)]:
        page.set_viewport_size({"width":width,"height":height})
        for route,selector in [("users?search=test_employee",".action-buttons .action-button"),("roles",".row-rename-form .action-button")]:
            go("/admin/"+route)
            action=page.locator(selector).first
            action.scroll_into_view_if_needed()
            expect(action).to_be_visible()
            assert action.bounding_box()["height"]>=(44 if width<=900 else 32)
            assert action.evaluate("el=>{const r=el.getBoundingClientRect();const hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);return !!hit&&el.contains(hit);}")
            check_width()
            page.screenshot(path=str(screens/(route.split("?")[0]+"-actions-"+str(width)+".png")))
    # Warm, authenticated loopback navigation baseline; no writes, screenshots or artificial delays during measurement.
    page.set_viewport_size({"width":1440,"height":900})
    perf_routes=routes+["users?search=test_employee"]
    samples={route:[] for route in perf_routes}
    for route in perf_routes:
        go("/admin/"+route)
    for _ in range(5):
        for route in perf_routes:
            go("/admin/"+route)
            expect(page.locator("#admin-shell")).to_be_visible()
            assert page.url==base+"/admin/"+route,(route,page.url)
            timing=page.evaluate("""() => {
                const n=performance.getEntriesByType("navigation")[0];
                return {ttfb_ms:n.responseStart, dom_ready_ms:n.domContentLoadedEventEnd,
                        load_ms:n.loadEventEnd};
            }""")
            assert 0<timing["ttfb_ms"]<=timing["dom_ready_ms"]<=timing["load_ms"],(route,timing)
            samples[route].append({k:round(v,2) for k,v in timing.items()})
    report={"environment":"GitHub Actions Chromium and SQL Server, local HTTP, warm authenticated session, small CI fixture",
            "viewport":"1440x900","samples_per_route":5,"routes":{}}
    for route,values in samples.items():
        summary={key:{"median":round(statistics.median(v[key] for v in values),2),
                      "max":max(v[key] for v in values)} for key in values[0]}
        report["routes"][route]={"summary":summary,"samples":values}
        print("PERF /admin/"+route+" "+json.dumps(summary,separators=(",",":")),flush=True)
    (screens/"performance.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    # A second login revokes the first session by design. Run touch tests after the desktop timings.
    mobile=browser.new_context(viewport={"width":390,"height":844},is_mobile=True,has_touch=True)
    mobile_page=mobile.new_page()
    mobile_page.goto(base+"/admin/login")
    expect(mobile_page.locator("#Username")).not_to_be_focused()
    mobile_page.locator("#Username").fill(os.environ["VK_BOOTSTRAP_USERNAME"])
    mobile_page.locator("#Password").fill(os.environ["VK_BOOTSTRAP_PASSWORD"])
    mobile_page.locator("button[type=submit]").tap()
    expect(mobile_page.locator("#admin-shell")).to_be_visible()
    mobile_page.goto(base+"/admin/users?search=test_employee")
    edit=mobile_page.locator(".action-buttons").first.get_by_role("link",name="Edit")
    edit.scroll_into_view_if_needed()
    assert edit.bounding_box()["height"]>=44
    edit.tap()
    expect(mobile_page.locator("#DisplayName")).to_be_visible()
    assert not errors,errors
    browser.close()
print("Chromium keyboard, native controls, password feedback, confirmation, desktop/tablet/mobile layout passed.")
