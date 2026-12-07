using System.ComponentModel.DataAnnotations;

namespace WEBIX.ViewModel
{
    // Số liệu thật hiển thị trên trang Giới thiệu
    public class AboutViewModel
    {
        public int Templates { get; set; }
        public int Sold { get; set; }
        public int Categories { get; set; }
        public int Customers { get; set; }
    }

    // Form trang Liên hệ
    public class ContactViewModel
    {
        [Display(Name = "Họ tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string Name { get; set; } = "";

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập email để chúng tôi trả lời")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100)]
        public string Email { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [StringLength(20)]
        public string? Phone { get; set; }

        [Display(Name = "Bạn cần hỗ trợ về")]
        [Required(ErrorMessage = "Vui lòng chọn chủ đề")]
        public string Topic { get; set; } = "Consult";

        [Display(Name = "Nội dung")]
        [Required(ErrorMessage = "Vui lòng nhập nội dung")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Nội dung từ 10 đến 2000 ký tự")]
        public string Message { get; set; } = "";
    }
}
