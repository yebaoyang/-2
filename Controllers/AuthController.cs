using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using 叶宝阳2.DBContext;
using 叶宝阳2.Models;
using 叶宝阳2.Utils;

namespace 叶宝阳2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly SqlServerDBContext _dbContext;
        private readonly JwtHelper _jwtHelper;

        public AuthController(SqlServerDBContext dbContext, JwtHelper jwtHelper)
        {
            _dbContext = dbContext;
            _jwtHelper = jwtHelper;
        }

        /// <summary>
        /// 用户登录接口（无需授权）
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous] // 允许匿名访问（登录接口不需要鉴权）
        public async Task<ActionResult<object>> Login([FromBody] LoginRequest request)
        {
            // 1. 校验参数
            if (string.IsNullOrEmpty(request.UserName) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { Code = 400, Message = "用户名或密码不能为空" });
            }

            // 2. 查询用户
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.UserName == request.UserName && u.Password == request.Password);

            // 3. 验证用户是否存在/是否启用
            if (user == null)
            {
                return Unauthorized(new { Code = 401, Message = "用户名或密码错误" });
            }
            if (!user.IsEnabled)
            {
                return Unauthorized(new { Code = 401, Message = "账号已被禁用" });
            }

            // 4. 生成 JWT Token
            var token = _jwtHelper.GenerateToken(user.Id, user.UserName);

            // 5. 返回结果
            return Ok(new
            {
                Code = 200,
                Message = "登录成功",
                Data = new
                {
                    Token = token,
                    ExpiresIn = 30 * 60, // 过期时间（秒）
                    User = new { user.Id, user.UserName, user.Email }
                }
            });
        }

        // 登录请求参数模型
        public class LoginRequest
        {
            public string UserName { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }
    }
}
