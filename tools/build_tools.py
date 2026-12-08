"""
WEBIX — Đóng gói các TOOL (Chrome extension) để bán / phát miễn phí trên web.

    python tools/build_tools.py            # tạo App_Data/templates/<slug>.zip từ thư mục mã nguồn của tool
    python tools/build_tools.py --covers   # chụp trang giới thiệu (wwwroot/demos/<slug>/) làm ảnh bìa 1200×750

Mã nguồn tool nằm ngoài repo WEBIX (đường dẫn trong TOOLS bên dưới). Sửa đường dẫn nếu máy bạn để chỗ khác.
Zip giữ đúng cấu trúc extension (có manifest.json) để khách giải nén rồi "Load unpacked" luôn.
"""
import fnmatch
import os
import sys
import tempfile
import zipfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_templates import OUT, cover, find_chrome  # noqa: E402  (dùng chung chỗ lưu zip và hàm chụp ảnh bìa)

# slug: (thư mục mã nguồn, tên hiển thị, các mẫu file/thư mục bỏ qua, có thêm README cài đặt của WEBIX không)
TOOLS = {
    "nttu-schedule": (r"D:\code\tool\ntt tool\NTTU-Schedule", "NTTU Schedule",
                      [".git", ".github", ".gitignore", "*.zip", "Thumbs.db", ".DS_Store"], False),
    "social-video-toolkit": (r"D:\code\extension chrome", "Social Video Toolkit",
                             ["_metadata", "dist", "*.zip", "Thumbs.db", ".DS_Store"], True),
}

INSTALL = """{name} — HƯỚNG DẪN CÀI ĐẶT
==================================================

1. Giải nén file zip này ra một thư mục (chuột phải → Extract All). Giữ lại thư mục đó, đừng xóa.
2. Mở Chrome (hoặc Edge, Cốc Cốc), vào địa chỉ  chrome://extensions
3. Bật "Developer mode" (Chế độ dành cho nhà phát triển) ở góc trên bên phải.
4. Bấm "Load unpacked" (Tải tiện ích đã giải nén) và chọn thư mục có file manifest.json.
5. Tải lại (F5) các trang đang mở để dùng.

Cập nhật: giải nén bản mới đè lên thư mục cũ rồi bấm nút ↻ trên thẻ tiện ích ở chrome://extensions.
Chi tiết tính năng xem README.md. Cần hỗ trợ: chat với Admin trên WEBIX hoặc trang Liên hệ.

Giấy phép: tiện ích được bán trên WEBIX. Giấy phép Cá nhân dùng cho chính bạn,
giấy phép Thương mại dùng cho công việc / doanh nghiệp của bạn. Không được bán lại hay phát tán.
Chỉ tải và thu thập nội dung bạn có quyền sử dụng, tôn trọng điều khoản của từng nền tảng.
"""


def skipped(rel, patterns):
    parts = rel.replace("\\", "/").split("/")
    return any(fnmatch.fnmatch(p, pat) for p in parts for pat in patterns)


def build(slug):
    src, name, ignore, add_readme = TOOLS[slug]
    if not os.path.isfile(os.path.join(src, "manifest.json")):
        sys.exit(f"Không thấy manifest.json trong {src}")
    os.makedirs(OUT, exist_ok=True)
    dest = os.path.join(OUT, f"{slug}.zip")
    count = 0
    with zipfile.ZipFile(dest, "w", zipfile.ZIP_DEFLATED) as z:
        for folder, dirs, files in os.walk(src):
            rel_dir = os.path.relpath(folder, src)
            dirs[:] = [d for d in dirs if not skipped(os.path.join(rel_dir, d), ignore)]
            for f in sorted(files):
                rel = os.path.normpath(os.path.join(rel_dir, f))
                if skipped(rel, ignore):
                    continue
                z.write(os.path.join(folder, f), os.path.join(slug, rel))
                count += 1
        if add_readme:
            z.writestr(f"{slug}/CAI-DAT.txt", INSTALL.format(name=name).encode("utf-8"))
    print(f"  {slug}.zip  {count} file, {os.path.getsize(dest) // 1024} KB")


if __name__ == "__main__":
    if "--covers" in sys.argv:
        chrome = find_chrome()
        with tempfile.TemporaryDirectory() as tmp:
            for slug in TOOLS:
                cover(slug, chrome, tmp)
    else:
        print("Đóng gói tool →", OUT)
        for slug in TOOLS:
            build(slug)
