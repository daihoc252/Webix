using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace WEBIX.Models;

[Index("Email", Name = "UQ__Users__A9D105345C26CC8E", IsUnique = true)]
public partial class User
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Email { get; set; } = null!;

    // Chuỗi BĂM của mật khẩu (Security/Passwords.cs), "" = tài khoản chỉ đăng nhập bằng Google
    [StringLength(200)]
    public string Password { get; set; } = null!;

    [StringLength(100)]
    public string? Fullname { get; set; }

    public bool IsAdmin { get; set; }

    // Vai trò: SuperAdmin / Manager / Dev / Sales / Customer (xem Security/AppRoles.cs)
    [StringLength(30)]
    public string Role { get; set; } = "Customer";

    // false = tài khoản bị khóa, không đăng nhập được
    public bool IsActive { get; set; } = true;

    // Ảnh đại diện: /uploads/avatars/xxx.jpg (null = hiện chữ cái đầu của tên)
    [StringLength(300)]
    public string? Avatar { get; set; }

    // Đã bấm link xác nhận trong mail đăng ký chưa (false = chưa đăng nhập được)
    public bool EmailConfirmed { get; set; } = true;

    // Mã tài khoản Google đã liên kết (đăng nhập bằng Google)
    [StringLength(100)]
    public string? GoogleId { get; set; }
}
