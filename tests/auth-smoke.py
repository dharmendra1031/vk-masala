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
# Self-service profile and password change, restoring the original CI password before lockout checks.
assert "Admin login" in get(client(),"/admin/profile")
profile=get(b,"/admin/profile")
assert "My profile" in profile and os.environ["VK_BOOTSTRAP_USERNAME"] in profile
changed="TemporaryProfile!2026"
if changed==password: changed="TemporaryProfile!2027"
fields={"currentPassword":password,"newPassword":changed,"confirmPassword":changed}
try:
    post(b,"/admin/profile/password",fields)
    raise AssertionError("Password change CSRF bypass")
except urllib.error.HTTPError as e: assert e.code==400
def change(c,old,new,confirm):
    return post(c,"/admin/profile/password",{"currentPassword":old,"newPassword":new,"confirmPassword":confirm,
        "__RequestVerificationToken":token(get(c,"/admin/profile"))})
assert "Current password is incorrect" in change(b,"wrong-password",changed,changed)
assert "Passwords do not match" in change(b,password,changed,"different")
assert "Choose a different password" in change(b,password,password,password)
assert "Password changed successfully" in change(b,password,changed,changed)
assert "Admin login" in get(b,"/admin/profile")
assert "Invalid credentials" in login(client(),password)
assert "Admin navigation" in login(b,changed)
assert "Password changed successfully" in change(b,changed,password,password)
assert "Admin navigation" in login(b,password)
# Lockout tested last so the account remains available for the settings regression suite before this script.
c=client()
for _ in range(5):
    assert "Invalid credentials" in login(c,"incorrect")
assert "Invalid credentials" in login(c,password)
print("F004 login, CSRF, logout, session replacement and lockout passed.")
