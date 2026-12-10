import re, urllib.request

with urllib.request.urlopen("http://127.0.0.1:5082/css/admin.css") as response:
    css=response.read().decode()
tokens=dict(re.findall(r'(--[a-z-]+):\s*([^;]+);',css))
for key,value in {"--nav":"#172b4d","--accent":"#2563eb","--brand":"#b45309","--control-height":"40px","--sidebar-width":"240px"}.items():
    assert tokens[key].strip()==value,(key,tokens.get(key))
def luminance(color):
    rgb=[int(color[i:i+2],16)/255 for i in (1,3,5)]
    return sum(w*(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4) for w,v in zip((.2126,.7152,.0722),rgb))
def contrast(a,b):
    x,y=sorted([luminance(a),luminance(b)])
    return (y+.05)/(x+.05)
for foreground,background in [("--text","--surface"),("--muted","--background"),("--accent","--surface"),("--surface","--nav-active"),("--surface","--brand"),("--danger","--surface"),("--success","--surface"),("--warning","--surface")]:
    ratio=contrast(tokens[foreground],tokens[background])
    assert ratio>=4.5,(foreground,background,ratio)
assert contrast(tokens["--control-border"],tokens["--surface"])>=3
for foreground,background in [("#334155","#f1f5f9"),("#334155","#ffffff"),("#e2e8f0",tokens["--nav"]),("#dbe4f0",tokens["--nav"]),("#0f172a",tokens["--background"])]:
    assert contrast(foreground,background)>=4.5,(foreground,background)
for selector in ["action-button","action-edit","action-permission","action-reset","action-activate","action-destructive"]:
    rule=re.search(r"\."+selector+r"\s*\{([^}]+)\}",css).group(1)
    background=re.search(r"\bbackground:\s*(#[0-9a-f]{6})\s*;",rule).group(1)
    assert contrast("#ffffff",background)>=4.5,(selector,background)

for marker in [":focus-visible",".input-validation-error",".form-errors.validation-summary-valid",".user-table-wrap",".primary-button",".logout-button",".admin-shell","@media (max-width: 760px)"]:
    assert marker in css,marker
print("Admin design tokens, served CSS and selected contrast pairs passed.")
