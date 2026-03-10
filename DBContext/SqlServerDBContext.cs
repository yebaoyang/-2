namespace 叶宝阳2.DBContext
{
    using Microsoft.EntityFrameworkCore;
    using 叶宝阳2.Models;

    public class SqlServerDBContext : DbContext
    {
    
        // 必须有这个构造函数！接收DbContextOptions参数
        public SqlServerDBContext(DbContextOptions<SqlServerDBContext> options) : base(options)
        {
        }

        /// <summary>
        /// 用户表（EF Core 会根据这个 DbSet 生成对应的数据库表）
        /// </summary>
        public DbSet<User> Users { get; set; }
        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        /// <summary>
        /// 可选：配置实体特性（也可以通过特性注解，二选一）
        /// </summary>
        /// <param name="modelBuilder">模型构建器</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 示例：配置 UserName 唯一索引（可选，增强数据约束）
            modelBuilder.Entity<User>()
                .HasIndex(u => u.UserName)
                .IsUnique();
            // 配置联合主键
            modelBuilder.Entity<UserRole>()
                .HasKey(ur => new { ur.UserId, ur.RoleId });

            modelBuilder.Entity<RolePermission>()
                .HasKey(rp => new { rp.RoleId, rp.PermissionId });

            // 配置关系（可选，但清晰）
            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId);

            modelBuilder.Entity<UserRole>()
                .HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId);

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId);

        }
    }
    public class Blog
    {
        public int BlogId { get; set; }
        public string Url { get; set; }
        public int Rating { get; set; }
    }
}
