"""
WEBIX — Kiểm tra bản dịch tiếng Anh (Resources/en.json).

    python tools/i18n_check.py           # liệt kê chữ cần dịch còn thiếu trong en.json + chữ tiếng Việt chưa bọc @T[...]
    python tools/i18n_check.py --keys    # in danh sách khóa còn thiếu dạng JSON (để chép vào en.json)

Nguồn khóa:
  - Views (trừ Areas/Admin) : @T["..."] / T["...", ...]
  - Controllers, Services   : _t["..."] / T["..."]
  - ViewModel               : ErrorMessage = "..." / Display(Name = "...")
  - JavaScript              : wxT("...")  → so với wwwroot/js/i18n/en.js
"""
import json
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "WEBIX")
VI = re.compile(r"[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐ]")
CS_STR = r'"((?:[^"\\]|\\.)*)"'
KEY_VIEW = re.compile(r'\bT(?:\[|\.Html\()\s*' + CS_STR)
KEY_CS = re.compile(r'\b_?[tT]\[\s*' + CS_STR)
KEY_VM = re.compile(r'(?:ErrorMessage|Name)\s*=\s*' + CS_STR)
KEY_JS = re.compile(r'\bwxT\(\s*"((?:[^"\\]|\\.)*)"')

# Trang có bản tiếng Anh riêng (*.en.cshtml) → không cần bọc T[...] trong bản tiếng Việt
WHOLE_PAGE = {"Terms.cshtml", "Privacy.cshtml"}


def unescape(s):
    return s.encode("utf-8").decode("unicode_escape").encode("latin-1").decode("utf-8") if "\\" in s else s


def files(folder, ext, skip_admin=True):
    for dirpath, _, names in os.walk(os.path.join(ROOT, folder)):
        if skip_admin and os.sep + "Areas" + os.sep in dirpath + os.sep:
            continue
        for n in names:
            if n.endswith(ext):
                yield os.path.join(dirpath, n)


def strip_comments(text):
    text = re.sub(r"@\*.*?\*@", lambda m: "\n" * m.group(0).count("\n"), text, flags=re.S)
    text = re.sub(r"<!--.*?-->", lambda m: "\n" * m.group(0).count("\n"), text, flags=re.S)
    return text


def main():
    keys = {}
    leftovers = []

    for path in files("Views", ".cshtml"):
        name = os.path.basename(path)
        text = strip_comments(open(path, encoding="utf-8-sig").read())
        for k in KEY_VIEW.findall(text):
            keys.setdefault(unescape(k), name)
        if name in WHOLE_PAGE or name.endswith(".en.cshtml"):
            continue
        for i, line in enumerate(text.splitlines(), 1):
            code = re.sub(r"(^\s*|\s)//\s.*$", "", line)   # bỏ chú thích // trong khối @{ }
            rest = re.sub(r"\s+đ\b", "", KEY_VIEW.sub("", code))   # "đ" = ký hiệu tiền, không dịch
            if VI.search(rest):
                leftovers.append(f"{os.path.relpath(path, ROOT)}:{i}: {line.strip()[:110]}")

    for folder in ("Controllers", "Services", "Helpers"):
        for path in files(folder, ".cs"):
            text = open(path, encoding="utf-8-sig").read()
            for k in KEY_CS.findall(text):
                keys.setdefault(unescape(k), os.path.basename(path))

    # Tên hiển thị trả về từ helper (view gọi T[OrderStatus.DisplayName(...)] ...)
    for rel in ("Helpers/OrderStatus.cs", "Helpers/ContactTopic.cs", "Helpers/License.cs", "Security/AppRoles.cs"):
        for k in re.findall(r'=>\s*' + CS_STR, open(os.path.join(ROOT, rel), encoding="utf-8-sig").read()):
            if VI.search(k):
                keys.setdefault(unescape(k), os.path.basename(rel))

    for path in files("ViewModel", ".cs"):
        if os.sep + "Admin" + os.sep in path:
            continue
        for k in KEY_VM.findall(open(path, encoding="utf-8-sig").read()):
            if VI.search(k):
                keys.setdefault(unescape(k), os.path.basename(path))

    en = json.load(open(os.path.join(ROOT, "Resources", "en.json"), encoding="utf-8"))
    missing = {k: v for k, v in keys.items() if k not in en}
    unused = [k for k in en if k not in keys]

    js_keys = {}
    for path in files(os.path.join("wwwroot", "js"), ".js"):
        if os.sep + "i18n" + os.sep in path or os.sep + "admin" + os.sep in path:
            continue
        for k in KEY_JS.findall(open(path, encoding="utf-8").read()):
            js_keys.setdefault(unescape(k), os.path.basename(path))
    js_path = os.path.join(ROOT, "wwwroot", "js", "i18n", "en.js")
    js_text = open(js_path, encoding="utf-8").read()
    js_en = json.loads(js_text[js_text.index("{"): js_text.rindex("}") + 1])
    js_missing = {k: v for k, v in js_keys.items() if k not in js_en}

    if "--keys" in sys.argv:
        print(json.dumps({k: "" for k in missing}, ensure_ascii=False, indent=2))
        print(json.dumps({k: "" for k in js_missing}, ensure_ascii=False, indent=2))
        return

    print(f"Khóa C#/Razor: {len(keys)}  · đã dịch: {len(keys) - len(missing)}  · thiếu: {len(missing)}  · thừa: {len(unused)}")
    print(f"Khóa JavaScript: {len(js_keys)}  · thiếu: {len(js_missing)}")
    for k, f in list(missing.items()) + list(js_missing.items()):
        print(f"  THIẾU [{f}] {k}")
    for k in unused:
        print(f"  THỪA  {k}")
    print(f"Dòng tiếng Việt chưa bọc T[...]: {len(leftovers)}")
    for l in leftovers:
        print("  " + l)
    sys.exit(1 if missing or js_missing or leftovers else 0)


if __name__ == "__main__":
    main()
