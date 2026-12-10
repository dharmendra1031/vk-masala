import html,http.cookiejar,os,re,urllib.error,urllib.parse,urllib.request
base="http://127.0.0.1:5082"
def client():
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get(c,path):
    with c.open(base+path) as res: return res.read().decode()
def token(page):
    return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
def post(c,path,fields):
    with c.open(base+path,data=urllib.parse.urlencode(fields).encode()) as res: return res.read().decode()
def login(c,user,pwd):
    return post(c,"/admin/login",{"Username":user,"Password":pwd,"__RequestVerificationToken":token(get(c,"/admin/login"))})
def denied(c,path,fields,code):
    try:
        post(c,path,fields)
        raise AssertionError("Expected HTTP "+str(code))
    except urllib.error.HTTPError as e:
        assert e.code==code,(e.code,code)
c=client()
assert "Admin login" in get(c,"/admin/users")
assert "Admin navigation" in login(c,os.environ["VK_BOOTSTRAP_USERNAME"],os.environ["VK_BOOTSTRAP_PASSWORD"])
page=get(c,"/admin/users")
assert "User management" in page and "Super Admin" in page
admin_id=re.search(r'/admin/users/(\d+)/edit',page).group(1)
denied(c,f"/admin/users/{admin_id}/status",{"active":"false","__RequestVerificationToken":token(page)},403)
denied(c,"/admin/users/save",{"Id":0,"Username":"test_employee","DisplayName":"Test Employee","Password":"EmployeeTest!2026"},400)
fields={"Id":0,"Username":"test_employee","DisplayName":"Test Employee","Password":"EmployeeTest!2026","ConfirmPassword":"EmployeeTest!2026","__RequestVerificationToken":token(get(c,"/admin/users/create"))}
assert "Passwords do not match." in post(c,"/admin/users/save",{**fields,"ConfirmPassword":"DifferentPassword!2026"})
assert "User created. Assign roles and activate the account from Actions." in post(c,"/admin/users/save",fields)
page=get(c,"/admin/users?search=test_employee")
assert "Test Employee" in page and "Not assigned" in page and "Inactive" in page
uid=re.search(r'/admin/users/(\d+)/edit',page).group(1)
assert "Username already exists." in post(c,"/admin/users/save",{**fields,"Username":"TEST_EMPLOYEE"})
assert "User details updated successfully." in post(c,"/admin/users/save",{"Id":uid,"Username":"tampered","DisplayName":"Updated Employee","__RequestVerificationToken":token(get(c,f"/admin/users/{uid}/edit"))})
page=get(c,"/admin/users?search=test_employee")
assert "Updated Employee" in page and "tampered" not in page
assert 'data-user-total="1"' in get(c,"/admin/users?search=test_employee&status=inactive&pageSize=10")
assert 'data-user-total="0"' in get(c,"/admin/users?search=test_employee&status=active")
assert 'data-user-total="0"' in get(c,"/admin/users?search=test_employee&roleId=1")
assert 'data-user-total="1"' in get(c,"/admin/users?search=test_employee&pageNumber=99&pageSize=10")
for path in ["/admin/users?pageSize=999","/admin/users?pageNumber=0","/admin/users?roleId=999999"]:
    try:
        get(c,path)
        raise AssertionError("Invalid filter accepted")
    except urllib.error.HTTPError as e: assert e.code==400
assert "User activated successfully." in post(c,f"/admin/users/{uid}/status",{"active":"true","__RequestVerificationToken":token(page)})
assert "Invalid credentials" in login(client(),"test_employee","EmployeeTest!2026")
denied(c,f"/admin/users/{uid}/reset",{"password":"NewEmployee!2026","confirmPassword":"WrongPassword!2026","__RequestVerificationToken":token(get(c,f"/admin/users/{uid}/reset"))},400)
try:
    post(c,f"/admin/users/{uid}/reset",{"password":"short","confirmPassword":"short","__RequestVerificationToken":token(get(c,f"/admin/users/{uid}/reset"))})
    raise AssertionError("Short reset password accepted")
except urllib.error.HTTPError as e:
    assert e.code==400
    body=e.read().decode()
    assert "Password must be 12" in body and 'name="password"' in body
assert "Password reset successfully. Existing session revoked." in post(c,f"/admin/users/{uid}/reset",{"password":"NewEmployee!2026","confirmPassword":"NewEmployee!2026","__RequestVerificationToken":token(get(c,f"/admin/users/{uid}/reset"))})
assert "User deactivated successfully." in post(c,f"/admin/users/{uid}/status",{"active":"false","__RequestVerificationToken":token(get(c,"/admin/users"))})
assert "Inactive" in get(c,"/admin/users?search=test_employee")
print("F005 user creation, duplicate guard, edit, status, reset, role isolation and self-deactivation guard passed.")
