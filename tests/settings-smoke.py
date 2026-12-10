import os, html, http.cookiejar, re, urllib.error, urllib.parse, urllib.request, base64
url = "http://127.0.0.1:5082/admin/settings"
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def get():
    with opener.open(url) as response:
        return response.read().decode()
def token(page):
    return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
def post(fields, image=None):
    if image is None:
        req=urllib.request.Request(url, data=urllib.parse.urlencode(fields).encode())
    else:
        boundary="vkTestBoundary"
        body=b""
        for k,v in fields.items():
            body+=f'--{boundary}\r\nContent-Disposition: form-data; name="{k}"\r\n\r\n{v}\r\n'.encode()
        body+=f'--{boundary}\r\nContent-Disposition: form-data; name="logoFile"; filename="logo.png"\r\nContent-Type: image/png\r\n\r\n'.encode()+image+f'\r\n--{boundary}--\r\n'.encode()
        req=urllib.request.Request(url,data=body,headers={"Content-Type":f"multipart/form-data; boundary={boundary}"})
    with opener.open(req) as response:
        return response.read().decode()
with opener.open("http://127.0.0.1:5082/admin/login") as response:
    login_page=response.read().decode()
with opener.open("http://127.0.0.1:5082/admin/login",data=urllib.parse.urlencode({
    "Username":os.environ["VK_BOOTSTRAP_USERNAME"],"Password":os.environ["VK_BOOTSTRAP_PASSWORD"],
    "__RequestVerificationToken":token(login_page)}).encode()) as response:
    assert 'aria-label="Admin navigation"' in response.read().decode()
page=get()
assert "VK Masale" in page and 'name="CompanyName"' in page
fields={"CompanyName":"VK Test Company","Address":"Test address","GstNumber":"","ContactNumber":"9876543210","Email":"test@example.invalid","DefaultLanguage":"hi","DateFormat":"dd/MM/yyyy","FinancialYearStartMonth":"4","__RequestVerificationToken":token(page)}
try:
    post({k:v for k,v in fields.items() if k!="__RequestVerificationToken"})
    raise AssertionError("CSRF protection failed")
except urllib.error.HTTPError as e:
    assert e.code==400
assert "Settings saved successfully." in post(fields)
page=get()
assert 'value="VK Test Company"' in page and re.search(r'<option[^>]*value="hi"[^>]*selected',page)
fields["__RequestVerificationToken"]=token(page)
assert "field is required" in post({**fields,"CompanyName":""}).lower()
assert "VK Test Company" in get()
assert "Upload a PNG, JPEG or WebP image." in post(fields,b"invalid image")
png=base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aY9sAAAAASUVORK5CYII=")
assert "Settings saved successfully." in post(fields,png)
page=get()
assert 'src="/branding/logo"' in page
def public_logo(expected,typ):
    with urllib.request.urlopen("http://127.0.0.1:5082/branding/logo") as r:
        assert r.headers.get_content_type()==typ and r.read()==expected
        assert r.headers["Cache-Control"]=="no-store"
        assert r.headers["X-Content-Type-Options"]=="nosniff"
public_logo(png,"image/png")
with urllib.request.urlopen("http://127.0.0.1:5082/admin/login") as r:
    p=r.read().decode()
    assert "VK Test Company" in p and 'src="/branding/logo"' in p
for path in ["preview","users","roles","permissions","audit"]:
    with opener.open("http://127.0.0.1:5082/admin/"+path) as r:
        p=r.read().decode()
        assert "VK Test Company" in p and 'src="/branding/logo"' in p
webp=base64.b64decode("UklGRiIAAABXRUJQVlA4IBYAAAAwAQCdASoBAAEADsD+JaQAA3AAAAAA")
assert "Settings saved successfully." in post(fields,webp)
public_logo(webp,"image/webp")
assert "Settings saved successfully." in post(fields,png)
public_logo(png,"image/png")
assert "Settings saved successfully." in post({**fields,"__RequestVerificationToken":token(page),"removeLogo":"true"})
assert 'src="/branding/logo"' not in get()
try:
    urllib.request.urlopen("http://127.0.0.1:5082/branding/logo")
    raise AssertionError("Removed logo still available")
except urllib.error.HTTPError as e:
    assert e.code==404
with urllib.request.urlopen("http://127.0.0.1:5082/admin/login") as r:
    p=r.read().decode()
    assert "VK Test Company" in p and "brand-initials" in p and 'src="/branding/logo"' not in p
print("F003 settings persistence, validation, CSRF and logo checks passed.")
