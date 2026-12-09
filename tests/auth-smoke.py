import html, http.cookiejar, os, re, urllib.error, urllib.parse, urllib.request
base="http://127.0.0.1:5082"
def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(c,path):
    with c.open(base+path) as response:
        return response.read().decode()
def token(page):
    return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
def post(c,path,fields):
    with c.open(base+path,data=urllib.parse.urlencode(fields).encode()) as response:
        return response.read().decode()
def login(c,password):
    return post(c,"/admin/login",{"Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":password,
        "__RequestVerificationToken":token(get(c,"/admin/login"))})
password=os.environ["VK_BOOTSTRAP_PASSWORD"]
c=client()
assert "Admin login" in get(c,"/admin/settings")
try:
    post(c,"/admin/login",{"Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":password})
    raise AssertionError("Login CSRF bypass")
except urllib.error.HTTPError as e:
    assert e.code==400
assert "Invalid credentials" in login(c,"incorrect")
assert 'aria-label="Admin navigation"' in login(c,password)
assert "Settings" in get(c,"/admin/settings")
assert "id=\"main-content\"" in get(c,"/admin/preview")
assert "Admin login" in get(client(),"/admin/preview")
try:
    post(c,"/admin/logout",{})
    raise AssertionError("Logout CSRF bypass")
except urllib.error.HTTPError as e:
    assert e.code==400
assert "Admin login" in post(c,"/admin/logout",{"__RequestVerificationToken":token(get(c,"/admin/preview"))})
assert "Admin login" in get(c,"/admin/settings")
a,b=client(),client()
assert 'aria-label="Admin navigation"' in login(a,password)
assert 'aria-label="Admin navigation"' in login(b,password)
assert "Admin login" in get(a,"/admin/settings")
assert "Settings" in get(b,"/admin/settings")
# Lockout tested last so the account remains available for the settings regression suite before this script.
c=client()
for _ in range(5):
    assert "Invalid credentials" in login(c,"incorrect")
assert "Invalid credentials" in login(c,password)
print("F004 login, CSRF, logout, session replacement and lockout passed.")
