import html,http.cookiejar,os,re,urllib.error,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
def client(): return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(c,p):
    with c.open(base+p) as r: return r.read().decode()
def token(p): return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',p).group(1))
def post(c,p,f):
    with c.open(base+p,data=urllib.parse.urlencode(f,doseq=True).encode()) as r: return r.read().decode()
def login(c,u,p):
    return post(c,"/admin/login",{"Username":u,"Password":p,"__RequestVerificationToken":token(get(c,"/admin/login"))})
user,password=os.environ["VK_BOOTSTRAP_USERNAME"],os.environ["VK_BOOTSTRAP_PASSWORD"]
a=client()
assert "Admin login" in get(a,"/admin/audit")
assert "Invalid credentials" in login(a,user,"audit-invalid-password")
assert "Admin navigation" in login(a,user,password)
assert "Admin login" in post(a,"/admin/logout",{"__RequestVerificationToken":token(get(a,"/admin/preview"))})
assert "Admin navigation" in login(a,user,password)
page=get(a,"/admin/audit")
for action in ["Bootstrap","Login","Logout","Update settings","Create user","Edit user","Activate user","Deactivate user","Reset password","Create role","Rename role","Assign roles","Update permissions"]:
    assert action in page,action
assert password not in page and "NewEmployee!2026" not in page and "audit-invalid-password" not in page
filtered=get(a,"/admin/audit?module=Authentication&outcome=Denied")
assert "Login" in filtered and "Denied" in filtered and "Update settings" not in filtered
ids=re.findall(r'data-audit-id="(\d+)"',page)
assert ids and list(map(int,ids))==sorted(map(int,ids),reverse=True)
assert "No audit entries found." in get(a,"/admin/audit?actorId=2147483647")
role_page=get(a,"/admin/roles")
rid=re.search(r'data-role-id="(\d+)"><td>Product Manager</td>',role_page).group(1)
uid=re.search(r'/admin/users/(\d+)/edit',get(a,"/admin/users?search=test_employee")).group(1)
t=token(role_page)
post(a,"/admin/roles/assign/"+uid,{"roleIds":[rid],"__RequestVerificationToken":t})
post(a,"/admin/users/"+uid+"/status",{"active":"true","__RequestVerificationToken":t})
s=client()
assert "Admin navigation" in login(s,"test_employee","NewEmployee!2026")
try:
    get(s,"/admin/audit")
    raise AssertionError("Staff can read audit log")
except urllib.error.HTTPError as e: assert e.code==403
post(a,"/admin/roles/assign/"+uid,{"__RequestVerificationToken":t})
post(a,"/admin/users/"+uid+"/status",{"active":"false","__RequestVerificationToken":t})
try:
    post(a,"/admin/audit",{"__RequestVerificationToken":t})
    raise AssertionError("Audit write endpoint exists")
except urllib.error.HTTPError as e: assert e.code==405
print("F008 audit coverage, filters, privacy and read-only authorization passed.")
