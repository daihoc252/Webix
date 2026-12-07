using System.ComponentModel.DataAnnotations;

namespace WEBIX.ViewModel.Admin
{
    // Form thêm / sửa danh mục
    public class CategoryFormViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Tên danh mục")]
        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [StringLength(100, ErrorMessage = "Tối đa 100 ký tự")]
        public string Name { get; set; } = "";
    }

    // Một dòng trong bảng danh mục
    public class CategoryRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Products { get; set; }
        public int Sold { get; set; }
    }
}
