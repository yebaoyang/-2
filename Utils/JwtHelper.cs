using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace 叶宝阳2.Utils
{
    public class JwtHelper
    {
        private readonly IConfiguration _configuration;

        // 依赖注入配置
        public JwtHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// 生成 JWT Token
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="userName">用户名</param>
        /// <returns>JWT Token</returns>
        public string GenerateToken(int userId, string userName)
        {
            // 1. 获取 JWT 配置
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"] ?? throw new ArgumentNullException("JwtSettings:SecretKey 未配置");

            // 新增：校验密钥长度（HS256 要求 ≥32 字符）
            if (secretKey.Length < 32)
            {
                throw new ArgumentException($"JWT 密钥长度必须≥32个字符，当前长度：{secretKey.Length}", nameof(secretKey));
            }

            var issuer = jwtSettings["Issuer"] ?? throw new ArgumentNullException("JwtSettings:Issuer 未配置");
            var audience = jwtSettings["Audience"] ?? throw new ArgumentNullException("JwtSettings:Audience 未配置");
            var expiresInMinutes = int.Parse(jwtSettings["ExpiresInMinutes"] ?? "30");

            // 2. 配置 Token 声明（携带用户信息）
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()), // 用户ID
                new Claim(ClaimTypes.Name, userName), // 用户名
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // 唯一标识
            };

            // 3. 加密密钥
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // 4. 生成 Token
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.Now.AddMinutes(expiresInMinutes), // 过期时间
                signingCredentials: credentials
            );

            // 5. 转换为字符串返回
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
