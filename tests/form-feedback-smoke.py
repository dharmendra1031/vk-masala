import html,http.cookiejar,os,re,urllib.error,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
c=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(path,accept="text/html"):
    with c.open(urllib.request.Request(base+path,headers={"Accept":accept})) as r: return r.read().decode()
def token(p): return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',p).group(1))
def post(path,fields):
    req=urllib.request.Request(base+path,data=urllib.parse.urlencode(fields).encode(),headers={"Accept":"text/html"})
    with c.open(req) as r: return r.read().decode()
p=get("/admin/login")
assert "/js/admin.js" in p and 'data-valmsg-for="Username"' in p
assert "Admin navigation" in post("/admin/login",{"Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":os.environ["VK_BOOTSTRAP_PASSWORD"],"__RequestVerificationToken":token(p)})
for path,marker in [("/admin/settings",'data-valmsg-for="CompanyName"'),("/admin/users/create",'data-valmsg-for="DisplayName"')]:
    assert marker in get(path)
p=get("/admin/permissions")
role=re.search(r'href="/admin/permissions/(\d+)"',p).group(1)
assert "data-confirm=" in get("/admin/permissions/"+role)
for accept in ["text/html","application/json"]:
    try:
        get("/admin/denied",accept)
        raise AssertionError("Expected HTTP 403")
    except urllib.error.HTTPError as e:
        assert e.code==403
        body=e.read().decode()
        if accept=="text/html": assert "Unable to continue" in body and "error-panel" in body
        else: assert "error-panel" not in body
try:
    get("/admin/users?pageSize=999")
    raise AssertionError("Invalid filters accepted")
except urllib.error.HTTPError as e:
    assert e.code==400
    assert 'href="/admin/users">Return to users</a>' in e.read().decode()
js=get("/js/admin.js")
for marker in ["requestSubmit","showModal","aria-busy","pageshow","data-valmsg-for","busy"]:
    assert marker in js
print("Common form feedback markup, served script, field validation and HTML error status passed.")
