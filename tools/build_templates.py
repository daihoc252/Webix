"""
WEBIX — Đóng gói 8 template mẫu thành file .zip để khách tải sau khi mua.

  Nguồn : WEBIX/wwwroot/demos/<tên>/        (cũng chính là trang demo trên web: /demos/<tên>/index.html)
  Đích  : WEBIX/App_Data/templates/<tên>.zip (không nằm trong wwwroot → chỉ tải được qua link có chữ ký)

Chạy lại mỗi khi sửa template:
    python tools/build_templates.py            # đóng gói .zip
    python tools/build_templates.py --covers   # chụp lại ảnh bìa (cần Google Chrome + Pillow)
Lần đầu trên máy mới: chạy script này + database/14_template_mau.sql (gắn file, demo, ảnh vào sản phẩm).
"""
import os
import subprocess
import sys
import tempfile
import zipfile
from datetime import date

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEMOS = os.path.join(ROOT, "WEBIX", "wwwroot", "demos")
OUT = os.path.join(ROOT, "WEBIX", "App_Data", "templates")
COVERS = os.path.join(ROOT, "WEBIX", "wwwroot", "images", "templates")   # ảnh trên card + trang chi tiết

# tên thư mục → (tên sản phẩm, công nghệ, file cần sửa nhiều nhất)
TEMPLATES = {
    "startup-landing": ("Startup Landing", "HTML/CSS + Bootstrap 5", "Màu chủ đạo: biến --nb-primary đầu file css/style.css"),
    "app-promo":       ("App Promo", "HTML/CSS (không cần JavaScript)", "Màu chủ đạo: biến --ap-accent đầu file css/style.css"),
    "shopify-lite":    ("Shopify Lite", "Bootstrap 5 + jQuery", "Danh sách sản phẩm: mảng PRODUCTS đầu file js/main.js"),
    "fashion-store":   ("Fashion Store", "HTML/CSS + JavaScript thuần", "Danh sách sản phẩm: mảng ITEMS đầu file js/main.js"),
    "creative-folio":  ("Creative Folio", "HTML/CSS (không cần JavaScript)", "Dự án: các thẻ <a class=\"cf-card ...\"> trong index.html (class brand / web / pack để lọc)"),
    "dev-resume":      ("Dev Resume", "Bootstrap 5", "Nội dung CV nằm hết trong index.html; nút In / Lưu PDF dùng chức năng in của trình duyệt"),
    "minimal-blog":    ("Minimal Blog", "HTML/CSS", "Trang chủ: index.html, trang bài viết: post.html"),
    "admin-pro":       ("Admin Pro", "Bootstrap 5 + Chart.js", "Số liệu biểu đồ và bảng đơn hàng: đầu file js/main.js"),
}


def readme(slug, name, tech, tip):
    return f"""{name} — template từ WEBIX
=============================================

Công nghệ : {tech}
Phiên bản : {date.today():%d/%m/%Y}

CÁCH DÙNG
1. Giải nén, mở file index.html bằng trình duyệt là chạy (không cần cài đặt).
2. Sửa nội dung trực tiếp trong index.html.
3. {tip}
4. Đưa lên hosting: tải nguyên thư mục lên (GitHub Pages, Netlify, Vercel, hosting PHP/HTML thường đều được).

THƯ MỤC
  LICENSE.txt  giấy phép sử dụng
  index.html   trang chính
  css/         giao diện (style.css)
  js/          xử lý tương tác (nếu có)

LƯU Ý
- Font chữ (Google Fonts), Bootstrap, icon, Chart.js, jQuery được tải từ CDN → cần có mạng khi xem.
- Ảnh minh họa lấy từ picsum.photos chỉ để xem thử. Hãy thay bằng ảnh của bạn trước khi dùng thật.
- Tên thương hiệu, người, số liệu trong template là giả lập.

GIẤY PHÉP
Xem file LICENSE.txt đi kèm (quyền dùng theo loại giấy phép ghi trên đơn hàng của bạn).
"""


# Thư viện bên thứ ba: (chuỗi nhận biết trong file .html, tên, giấy phép, trang chủ)
THIRD_PARTY = [
    ("npm/bootstrap@", "Bootstrap 5", "MIT License", "https://getbootstrap.com"),
    ("npm/bootstrap-icons", "Bootstrap Icons", "MIT License", "https://icons.getbootstrap.com"),
    ("npm/jquery", "jQuery", "MIT License", "https://jquery.com"),
    ("npm/chart.js", "Chart.js", "MIT License", "https://www.chartjs.org"),
    ("fonts.googleapis.com", "Google Fonts", "SIL Open Font License 1.1", "https://fonts.google.com"),
]


def third_party(src):
    html = ""
    for folder, _, files in os.walk(src):
        for f in files:
            if f.endswith(".html"):
                html += open(os.path.join(folder, f), encoding="utf-8").read()
    lines = [f"  - {name}: {lic} ({url})" for key, name, lic, url in THIRD_PARTY if key in html]
    photos = "picsum.photos" in html
    return lines, photos


def license_text(name, src):
    libs, photos = third_party(src)
    libs_block = "\n".join(libs) if libs else "  (không dùng thư viện bên thứ ba)"
    libs_block_en = "\n".join(libs) if libs else "  (no third-party libraries)"
    photo_note = photo_note_en = ""
    if photos:
        photo_note = ("\n\nẢNH MINH HỌA\n"
                      "Ảnh trong bản demo được tải từ picsum.photos (nguồn ảnh Unsplash) chỉ để xem thử,\n"
                      "KHÔNG nằm trong giấy phép này. Hãy thay bằng ảnh bạn có quyền sử dụng trước khi đưa website lên mạng.")
        photo_note_en = ("\n\nSAMPLE PHOTOS\n"
                         "Photos in the demo are loaded from picsum.photos (Unsplash images) for preview only and are\n"
                         "NOT covered by this license. Replace them with images you have the right to use before going live.")
    year = f"{date.today():%Y}"
    return f"""{name} — LICENSE / GIẤY PHÉP
Phần 1: Tiếng Việt  ·  Part 2: English
Nếu hai bản có khác biệt, bản tiếng Việt được ưu tiên.
In case of any difference between the two versions, the Vietnamese version prevails.


#############################################################
#  PHẦN 1 — TIẾNG VIỆT                                      #
#############################################################

GIẤY PHÉP SỬ DỤNG TEMPLATE — {name}
Bản quyền (c) {year} WEBIX. Mọi quyền được bảo lưu.
=============================================================

Template này được bán trên WEBIX. Khi mua, bạn nhận QUYỀN SỬ DỤNG theo loại giấy phép
ghi trên đơn hàng (xem trong Tài khoản → Đơn hàng), không phải quyền sở hữu.
Bản quyền thiết kế và mã nguồn vẫn thuộc WEBIX.

1. LOẠI GIẤY PHÉP
   Cá nhân    : dùng cho 1 website của chính bạn (cá nhân, cửa hàng hoặc công ty của bạn).
   Thương mại : dùng để làm 1 website cho 1 khách hàng của bạn (freelancer, agency).
                Bạn được bàn giao website đã hoàn thiện cho khách hàng đó.

2. BẠN ĐƯỢC PHÉP
   - Chỉnh sửa giao diện, nội dung, màu sắc, mã nguồn theo nhu cầu.
   - Đưa website lên tên miền và hosting bất kỳ.
   - Mua thêm giấy phép nếu muốn dùng cho nhiều website.

3. BẠN KHÔNG ĐƯỢC
   - Bán lại, cho tặng hoặc chia sẻ file gốc của template, kể cả khi đã chỉnh sửa.
   - Đưa template lên chợ template, kho mã nguồn công khai hoặc trang chia sẻ file.
   - Dùng template làm sản phẩm để bán cho nhiều người (ví dụ: gói "website làm sẵn").
   - Dùng 1 giấy phép cho nhiều website.

4. CHẤM DỨT
   Giấy phép tự chấm dứt nếu bạn vi phạm các điều trên. WEBIX có thể khóa tài khoản vi phạm.

5. KHÔNG BẢO ĐẢM
   Template được cung cấp "nguyên trạng". WEBIX không chịu trách nhiệm cho thiệt hại phát sinh
   từ việc sử dụng template, trong phạm vi pháp luật cho phép.

6. THÀNH PHẦN BÊN THỨ BA
   Các thư viện sau được tải từ CDN và thuộc giấy phép riêng của tác giả (vẫn dùng tự do,
   kể cả thương mại). Giấy phép WEBIX ở trên không thay đổi các giấy phép này.
{libs_block}{photo_note}

Toàn văn điều khoản: trang Điều khoản dịch vụ của WEBIX, mục "Giấy phép sử dụng template".


#############################################################
#  PART 2 — ENGLISH                                         #
#############################################################

TEMPLATE LICENSE — {name}
Copyright (c) {year} WEBIX. All rights reserved.
=============================================================

This template is sold on WEBIX. When you buy it, you receive a RIGHT TO USE it under the
license type shown on your order (see Account → Orders), not ownership.
Copyright in the design and source code remains with WEBIX.

1. LICENSE TYPES
   Personal   : for 1 website of your own (yourself, your shop or your company).
   Commercial : for building 1 website for 1 of your clients (freelancer, agency).
                You may hand over the finished website to that client.

2. YOU MAY
   - Modify the layout, content, colors and source code as you need.
   - Publish the website on any domain and hosting.
   - Buy additional licenses to use the template on more websites.

3. YOU MAY NOT
   - Resell, give away or share the template's original files, even after modification.
   - Upload the template to template marketplaces, public code repositories or file-sharing sites.
   - Use the template as a product sold to many buyers (e.g. "ready-made website" packages).
   - Use 1 license for more than 1 website.

4. TERMINATION
   This license ends automatically if you break any of the terms above. WEBIX may suspend
   accounts that violate them.

5. NO WARRANTY
   The template is provided "as is". To the extent permitted by law, WEBIX is not liable for
   any damage arising from the use of the template.

6. THIRD-PARTY COMPONENTS
   The libraries below are loaded from CDNs and are covered by their authors' own licenses
   (free to use, including commercially). This WEBIX license does not change those licenses.
{libs_block_en}{photo_note_en}

Full terms: WEBIX Terms of Service, section "Giấy phép sử dụng template" (Template license).
"""


def build(slug):
    src = os.path.join(DEMOS, slug)
    if not os.path.isdir(src):
        sys.exit(f"Không thấy thư mục {src}")
    name, tech, tip = TEMPLATES[slug]
    os.makedirs(OUT, exist_ok=True)
    dest = os.path.join(OUT, f"{slug}.zip")
    with zipfile.ZipFile(dest, "w", zipfile.ZIP_DEFLATED) as z:
        for folder, _, files in os.walk(src):
            for f in sorted(files):
                full = os.path.join(folder, f)
                z.write(full, os.path.join(slug, os.path.relpath(full, src)))
        z.writestr(f"{slug}/README.txt", readme(slug, name, tech, tip).encode("utf-8"))
        z.writestr(f"{slug}/LICENSE.txt", license_text(name, src).encode("utf-8"))
    print(f"  {slug}.zip  {os.path.getsize(dest) // 1024} KB")


def find_chrome():
    for p in (r"C:\Program Files\Google\Chrome\Application\chrome.exe",
              r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
              "/usr/bin/google-chrome", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"):
        if os.path.exists(p):
            return p
    sys.exit("Không tìm thấy Chrome / Edge để chụp ảnh bìa.")


def cover(slug, chrome, tmp):
    """Mở demo bằng Chrome chạy ẩn (1440×900), chụp màn hình, thu nhỏ còn 1200×750 JPG."""
    from PIL import Image
    png = os.path.join(tmp, slug + ".png")
    url = "file:///" + os.path.join(DEMOS, slug, "index.html").replace("\\", "/")
    subprocess.run([chrome, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--no-first-run",
                    "--user-data-dir=" + os.path.join(tmp, "profile"), "--window-size=1440,900",
                    "--virtual-time-budget=8000", "--screenshot=" + png, url],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    os.makedirs(COVERS, exist_ok=True)
    dest = os.path.join(COVERS, slug + ".jpg")
    Image.open(png).convert("RGB").resize((1200, 750), Image.LANCZOS).save(dest, quality=84, optimize=True, progressive=True)
    print(f"  {slug}.jpg  {os.path.getsize(dest) // 1024} KB")


if __name__ == "__main__":
    if "--covers" in sys.argv:
        print("Chụp ảnh bìa →", COVERS)
        chrome = find_chrome()
        with tempfile.TemporaryDirectory() as tmp:
            for slug in TEMPLATES:
                cover(slug, chrome, tmp)
    else:
        print("Đóng gói template →", OUT)
        for slug in TEMPLATES:
            build(slug)
