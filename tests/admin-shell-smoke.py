import html,http.cookiejar,os,re,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
c=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(path):
    with c.open(base+path) as r: return r.read().decode()
login=get("/admin/login")
token=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',login).group(1))
with c.open(base+"/admin/login",data=urllib.parse.urlencode({"Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":os.environ["VK_BOOTSTRAP_PASSWORD"],"__RequestVerificationToken":token}).encode()) as r:
    page=r.read().decode()
for path in ["/admin/preview","/admin/settings","/admin/users","/admin/roles","/admin/permissions","/admin/audit"]:
    page=get(path)
    for marker in ['id="admin-shell"','id="nav-toggle"','aria-controls="admin-sidebar"','aria-label="Admin navigation"','aria-label="Breadcrumb"','id="profile-menu"','action="/admin/logout"','id="main-content"','/js/admin.js','class="nav-icon"']:
        assert marker in page,(path,marker)
    assert re.search(r'class="nav-active" href="'+re.escape(path)+r'"[^>]*aria-current="page"',page),path
assert 'href="/admin/preview"' in get("/admin/users/create")
script=get("/js/admin.js")
for marker in ["localStorage","matchMedia","aria-expanded","Escape","sidebar-collapsed"]:
    assert marker in script,marker
print("Common admin shell markup, active links, profile, breadcrumbs and served navigation script passed.")
