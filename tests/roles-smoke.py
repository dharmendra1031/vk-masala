import html,http.cookiejar,os,re,urllib.error,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
def client(): return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(c,p):
    with c.open(base+p) as r: return r.read().decode()
def token(p): return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',p).group(1))
def post(c,p,fields):
    with c.open(base+p,data=urllib.parse.urlencode(fields,doseq=True).encode()) as r: return r.read().decode()
def denied(fn,code):
    try: fn()
    except urllib.error.HTTPError as e: assert e.code==code,(e.code,code)
    else: raise AssertionError("Expected "+str(code))
def login(c,user,pwd): return post(c,"/admin/login",{"Username":user,"Password":pwd,"__RequestVerificationToken":token(get(c,"/admin/login"))})
a=client()
assert "Admin navigation" in login(a,os.environ["VK_BOOTSTRAP_USERNAME"],os.environ["VK_BOOTSTRAP_PASSWORD"])
page=get(a,"/admin/roles")
def roleid(page,name):
    return re.search(r'data-role-id="(\d+)"><td>'+re.escape(name)+r'</td>',page).group(1)
for name in ["Super Admin","Admin","Product Manager","Order Manager","Warehouse Manager","Delivery Manager","Finance Manager","Support Executive","Dealer","Customer","Marketing Partner"]: assert roleid(page,name)
internal=get(a,"/admin/roles?type=internal")
external_list=get(a,"/admin/roles?type=external")
assert 'data-role-total="8"' in internal and 'data-role-total="3"' in external_list
assert "Product Manager</td>" in internal and "Customer</td>" not in internal
assert "Customer</td>" in external_list and "Product Manager</td>" not in external_list
assert 'data-role-total="1"' in get(a,"/admin/roles?search=Product")
assert 'data-role-total="0"' in get(a,"/admin/roles?search=NoSuchRole")
product=roleid(page,"Product Manager")
customer=roleid(page,"Customer")
admin=roleid(page,"Super Admin")
t=token(page)
denied(lambda:post(a,"/admin/roles/save",{"id":0,"name":"Test Role"}),400)
assert "Role created successfully." in post(a,"/admin/roles/save",{"id":0,"name":"Test Role","__RequestVerificationToken":t})
page=get(a,"/admin/roles")
custom=roleid(page,"Test Role")
try:
    post(a,"/admin/roles/save",{"id":0,"name":"test role","__RequestVerificationToken":t})
    raise AssertionError("Duplicate role accepted")
except urllib.error.HTTPError as e:
    assert e.code==409
    body=e.read().decode()
    assert "Role name already exists." in body and 'id="new-role-error"' in body
denied(lambda:post(a,"/admin/roles/save",{"id":admin,"name":"Changed","__RequestVerificationToken":t}),403)
assert "Role renamed successfully." in post(a,"/admin/roles/save",{"id":custom,"name":"Renamed Role","__RequestVerificationToken":t})
assert roleid(get(a,"/admin/roles"),"Renamed Role")==custom
page=get(a,"/admin/users?search=test_employee")
uid=re.search(r'/admin/users/(\d+)/edit',page).group(1)
own=re.search(r'/admin/users/(\d+)/edit',get(a,"/admin/users?search="+os.environ["VK_BOOTSTRAP_USERNAME"])).group(1)
assignment=get(a,"/admin/roles/assign/"+uid)
assert "data-role-search" in assignment and "data-selection-count" in assignment
assert 'name="roleIds" value="'+customer+'"' not in assignment
def assign(user,roles):
    return post(a,"/admin/roles/assign/"+user,{"roleIds":roles,"__RequestVerificationToken":t})
denied(lambda:assign(own,[]),403)
denied(lambda:assign(uid,[customer]),400)
denied(lambda:assign(uid,[999999]),400)
assert "User roles updated successfully." in assign(uid,[product,custom])
assert "Product Manager" in get(a,"/admin/users?search=test_employee")
assert "User activated successfully." in post(a,"/admin/users/"+uid+"/status",{"active":"true","__RequestVerificationToken":t})
staff=client()
assert "Admin navigation" in login(staff,"test_employee","NewEmployee!2026")
denied(lambda:get(staff,"/admin/settings"),403)
denied(lambda:get(staff,"/admin/users"),403)
denied(lambda:get(staff,"/admin/roles"),403)
assert "User roles updated successfully." in assign(uid,[])
assert "Admin login" in get(staff,"/admin/preview")
assert "Invalid credentials" in login(client(),"test_employee","NewEmployee!2026")
assert "User deactivated successfully." in post(a,"/admin/users/"+uid+"/status",{"active":"false","__RequestVerificationToken":t})
print("F006 system roles, custom role CRUD scope, duplicate guard, internal assignment, external role rejection, access isolation and session revocation passed.")
