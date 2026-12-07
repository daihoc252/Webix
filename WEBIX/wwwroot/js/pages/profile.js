// ============================================
// WEBIX — PAGES/PROFILE.JS
// Đổi ảnh đại diện (Views/Account/Profile.cshtml và Areas/Admin/Views/Profile/Index.cshtml):
// chọn ảnh → kiểm tra loại + dung lượng → xem trước ngay → tự gửi form
// ============================================

document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("[data-avatar-form]").forEach(function (form) {
        var input = form.querySelector("[data-avatar-input]");
        if (!input) return;

        input.addEventListener("change", function () {
            var file = input.files[0];
            if (!file) return;

            if (!/^image\/(jpeg|png|gif|webp)$/.test(file.type)) {
                alert(wxT("Chỉ nhận ảnh JPG, PNG, GIF hoặc WEBP."));
                input.value = "";
                return;
            }
            if (file.size > 2 * 1024 * 1024) {
                alert(wxT("Ảnh tối đa 2 MB, hãy chọn ảnh nhỏ hơn."));
                input.value = "";
                return;
            }

            // Xem trước: thay avatar hiện tại bằng ảnh vừa chọn
            var wrap = document.querySelector("[data-avatar-preview]");
            var avatar = wrap && wrap.firstElementChild;     // phần tử avatar (ảnh hoặc chữ cái)
            if (avatar) {
                avatar.classList.add("has-img", "is-uploading");
                avatar.textContent = "";
                var img = document.createElement("img");
                img.src = URL.createObjectURL(file);
                img.alt = "";
                avatar.appendChild(img);
            }

            form.submit();
        });
    });
});
