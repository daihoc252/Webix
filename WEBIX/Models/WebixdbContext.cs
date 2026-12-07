using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace WEBIX.Models;

public partial class WebixdbContext : DbContext
{
    public WebixdbContext()
    {
    }

    public WebixdbContext(DbContextOptions<WebixdbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<ChatConversation> ChatConversations { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<ContactMessage> ContactMessages { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderDetail> OrderDetails { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<PaymentTransaction> PaymentTransactions { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Wishlist> Wishlists { get; set; }

    // Chuỗi kết nối được cấu hình trong Program.cs (đọc từ file .env), không ghi cứng ở đây.
    // Khi Scaffold-DbContext lại, thêm tham số -NoOnConfiguring để không sinh lại đoạn ghi cứng.

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Categori__3214EC0781456D88");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Products__3214EC07AFF112B1");

            entity.HasOne(d => d.Category).WithMany(p => p.Products).HasConstraintName("FK__Products__Catego__4D94879B");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Users__3214EC07736FA536");

            entity.Property(e => e.Role).HasDefaultValue("Customer");
            // HasSentinel(true): giá trị false vẫn được ghi vào DB. Không có dòng này EF coi false là "chưa gán"
            // và để DB tự điền mặc định 1 → khóa tài khoản / tài khoản chưa xác nhận email bị lưu thành true.
            entity.Property(e => e.IsActive).HasDefaultValue(true).HasSentinel(true);
            entity.Property(e => e.EmailConfirmed).HasDefaultValue(true).HasSentinel(true);
        });

        // Đơn hàng: 2 khóa ngoại tới Users (khách đặt + nhân viên xử lý)
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Status).HasDefaultValue("Pending");
            entity.Property(e => e.PaymentMethod).HasDefaultValue("BankTransfer");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.HandledBy).WithMany()
                .HasForeignKey(d => d.HandledById)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<OrderDetail>(entity =>
        {
            entity.HasOne(d => d.Order).WithMany(p => p.OrderDetails)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Product).WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Tin nhắn liên hệ: người xử lý là một nhân viên (Users)
        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.HandledBy).WithMany()
                .HasForeignKey(d => d.HandledById)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // Chat trực tuyến
        modelBuilder.Entity<ChatConversation>(entity =>
        {
            entity.Property(e => e.Status).HasDefaultValue("Open");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.LastMessageAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.AssignedStaff).WithMany()
                .HasForeignKey(d => d.AssignedStaffId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // Yêu thích: khóa chính 2 cột; xóa tài khoản / template → DB tự xóa dòng (ON DELETE CASCADE)
        modelBuilder.Entity<Wishlist>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.ProductId });
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.HasOne(d => d.Product).WithMany().HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PaymentTransaction>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.HasIndex(e => new { e.Provider, e.ProviderTxnId }).IsUnique();
            entity.HasOne(d => d.Order).WithMany().HasForeignKey(d => d.OrderId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.Conversation).WithMany(p => p.Messages)
                .HasForeignKey(d => d.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Staff).WithMany()
                .HasForeignKey(d => d.StaffId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
