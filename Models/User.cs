using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace 叶宝阳2.Models
{
    /// <summary>
    /// 用户实体类（对应数据库中的 Users 表）
    /// </summary>
    [Table("Users")] // 显式指定数据库表名，可选
    public class User
    {
        /// <summary>
        /// 用户ID（主键，自增）
        /// </summary>
        [Key] // 标记为主键
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)] // 自增列
        public int Id { get; set; }

        /// <summary>
        /// 用户名（唯一，非空）
        /// </summary>
        [Required] // 非空约束
        [MaxLength(50)] // 字符长度限制
        public string UserName { get; set; } = string.Empty;

        /// <summary>
        /// 密码（非空）
        /// </summary>
        [Required]
        [MaxLength(100)]
        public string PasswordHash { get; set; } = string.Empty; // 存储BCrypt哈希

        /// <summary>
        /// 邮箱（可选）
        /// </summary>
        [MaxLength(100)]
        [EmailAddress] // 邮箱格式验证
        public string? Email { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        [Column(TypeName = "datetime")] // 指定数据库字段类型
        public DateTime CreateTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; } = true;

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }
}