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

    [StringLength(100)]
    public string Password { get; set; } = null!;

    [StringLength(100)]
    public string? Fullname { get; set; }

    public bool IsAdmin { get; set; }

    // Vai trò: SuperAdmin / Manager / Dev / Sales / Customer (xem Security/AppRoles.cs)
    [StringLength(30)]
    public string Role { get; set; } = "Customer";

    // false = tài khoản bị khóa, không đăng nhập được
    public bool IsActive { get; set; } = true;
}
