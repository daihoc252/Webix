using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WEBIX.Models;

public partial class Product
{
    [Key]
    public int Id { get; set; }

    [StringLength(200)]
    public string Name { get; set; } = null!;

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Price { get; set; }

    [StringLength(500)]
    public string? Image { get; set; }

    public string? Description { get; set; }

    [StringLength(500)]
    public string? DemoUrl { get; set; }

    [StringLength(100)]
    public string? Technology { get; set; }

    // Link tải template, khách chỉ thấy khi đơn hàng đã "Hoàn tất"
    [StringLength(500)]
    public string? DownloadUrl { get; set; }

    // File template tải lên trực tiếp (App_Data/templates/xxx.zip — Helpers/TemplateFiles.cs).
    // Khách tải bằng link có chữ ký (Services/DownloadLinks.cs), ưu tiên hơn DownloadUrl.
    [StringLength(200)]
    public string? DownloadFile { get; set; }

    /// <summary>Template đã có thứ để giao cho khách chưa (file hoặc link).</summary>
    [NotMapped]
    public bool HasDownload => !string.IsNullOrWhiteSpace(DownloadFile) || !string.IsNullOrWhiteSpace(DownloadUrl);

    public int Sold { get; set; }

    public int? CategoryId { get; set; }

    [ForeignKey("CategoryId")]
    [InverseProperty("Products")]
    public virtual Category? Category { get; set; }
}
