"""
Sinh commit message (tiếng Việt, dạng Conventional Commits) từ các file đã được `git add`.
Dùng bởi submit-work-0112.bat:  python make-commit-msg.py > .git/SUBMIT_MSG

Dòng đầu: <loại>(<phạm vi>): <tóm tắt các khu vực thay đổi> (01/12)
Phần thân: danh sách file Thêm / Sửa / Xóa / Đổi tên.
"""
import subprocess
import sys

DATE_TAG = "01/12"

# Tên dễ đọc cho từng khu vực của dự án (khớp theo tiền tố đường dẫn)
AREAS = [
    ("InternshipPortal.Web/Views/Home/", "Trang chủ"),
    ("InternshipPortal.Web/Views/Job/", "Tin tuyển dụng"),
    ("InternshipPortal.Web/Views/Company/", "Doanh nghiệp"),
    ("InternshipPortal.Web/Views/Application/", "Quản lý ứng tuyển"),
    ("InternshipPortal.Web/Views/StudentPortal/", "Cổng sinh viên"),
    ("InternshipPortal.Web/Views/Report/", "Nhật ký thực tập"),
    ("InternshipPortal.Web/Views/Evaluation/", "Chấm điểm"),
    ("InternshipPortal.Web/Views/Dashboard/", "Tổng quan"),
    ("InternshipPortal.Web/Views/Account/", "Đăng nhập/Đăng ký"),
    ("InternshipPortal.Web/Views/Settings/", "Cài đặt hệ thống"),
    ("InternshipPortal.Web/Views/Shared/", "Bố cục chung (header/footer)"),
    ("InternshipPortal.Web/wwwroot/css/", "CSS"),
    ("InternshipPortal.Web/wwwroot/js/", "JavaScript"),
    ("InternshipPortal.Web/wwwroot/img/", "Hình ảnh"),
    ("InternshipPortal.Web/Controllers/", "Controller"),
    ("InternshipPortal.Web/Models/", "Model"),
    ("InternshipPortal.Web/Data/", "Dữ liệu/CSDL"),
    ("InternshipPortal.Web/Infrastructure/", "Hạ tầng"),
    ("InternshipPortal.Tests/", "Test"),
    ("docs/", "Tài liệu"),
]
UI_PREFIXES = ("InternshipPortal.Web/Views/", "InternshipPortal.Web/wwwroot/")
STATUS_VI = {"A": "Thêm", "M": "Sửa", "D": "Xóa", "R": "Đổi tên", "C": "Sao chép"}


def staged_changes():
    out = subprocess.run(["git", "diff", "--cached", "--name-status", "-M"],
                         capture_output=True, text=True, encoding="utf-8").stdout
    changes = []
    for line in out.splitlines():
        parts = line.split("\t")
        if len(parts) < 2:
            continue
        code = parts[0][0]
        path = parts[-1]
        changes.append((code, path, parts[1] if code == "R" and len(parts) == 3 else None))
    return changes


def area_of(path):
    if "/" not in path and path.endswith((".bat", ".py", ".ps1")):
        return "Script nộp bài"
    for prefix, name in AREAS:
        if path.startswith(prefix):
            return name
    return "Khác"


def build_message(changes):
    paths = [p for _, p, _ in changes]
    only_ui = all(p.startswith(UI_PREFIXES) for p in paths)
    only_tests = all(p.startswith("InternshipPortal.Tests/") for p in paths)
    only_docs = all(p.endswith(".md") for p in paths)
    has_new = any(code == "A" for code, _, _ in changes)

    only_scripts = all("/" not in p and p.endswith((".bat", ".py", ".ps1")) for p in paths)

    if only_docs:
        kind = "docs"
    elif only_scripts:
        kind = "chore"
    elif only_tests:
        kind = "test"
    elif only_ui:
        kind = "style(ui)" if not has_new else "feat(ui)"
    else:
        kind = "feat"

    # Giữ thứ tự xuất hiện, bỏ trùng
    areas = list(dict.fromkeys(area_of(p) for p in paths))
    summary = ", ".join(areas[:4]) + (f" và {len(areas) - 4} mục khác" if len(areas) > 4 else "")
    verb = "cập nhật giao diện" if kind.startswith(("style", "feat(ui)")) else "cập nhật"
    subject = f"{kind}: {verb} {summary} ({DATE_TAG})"

    lines = [subject, ""]
    for code, path, old in changes:
        label = STATUS_VI.get(code, code)
        lines.append(f"- {label}: {old} -> {path}" if old else f"- {label}: {path}")
    return "\n".join(lines) + "\n"


def main():
    changes = staged_changes()
    if not changes:
        print("Không có file nào được thêm để commit.", file=sys.stderr)
        sys.exit(1)
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stdout.write(build_message(changes))


if __name__ == "__main__":
    main()
