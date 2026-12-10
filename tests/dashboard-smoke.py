import html,http.cookiejar,os,re,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
c=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(p):
    with c.open(base+p) as r:return r.read().decode()
def token(p):return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',p).group(1))
p=get("/admin/login")
assert 'data-password-toggle="Password"' in p and 'type="password"' in p
with c.open(base+"/admin/login",data=urllib.parse.urlencode({"Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":os.environ["VK_BOOTSTRAP_PASSWORD"],"__RequestVerificationToken":token(p)}).encode()) as r:p=r.read().decode()
for key,value in [("total-users",1),("active-users",1),("inactive-users",0),("total-roles",11)]:
    assert re.search(r'data-kpi="'+key+r'">'+str(value)+r'</strong>',p),(key,p[:1000])
assert "Recent activities" in p and "Login" in p and 'href="/admin/users/create"' in p
print("Dashboard real initial database counts, recent audit activity and login markup passed.")
