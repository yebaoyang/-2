namespace 叶宝阳2.Models
{
    public class RefreshToken
    {
        public int Id { get; set; }
        public string Token { get; set; } = string.Empty;      // 随机生成的字符串
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public DateTime ExpiryDate { get; set; }                // 过期时间
        public bool IsRevoked { get; set; }                     // 是否已撤销
        public string? DeviceInfo { get; set; }                 // 可记录设备信息
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
