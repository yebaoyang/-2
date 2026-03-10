using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using 叶宝阳2.DBContext;
using 叶宝阳2.Models;

namespace 叶宝阳2.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "admin")] // 整个控制器都需要登录才能访问（也可以给单个接口加）
    public class UserController : ControllerBase
    {
        private readonly SqlServerDBContext _dbContext;

        // 构造函数注入DbContext
        public UserController(SqlServerDBContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// 获取所有用户
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<List<User>>> GetAllUsers()
        {
            //var users = await _dbContext.Users.ToListAsync();
            //return Ok(users);
            return await _dbContext.Users.ToListAsync();
        }

        /// <summary>
        /// 添加新用户
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<User>> AddUser(User user)
        {
            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();
            // 返回新增用户的完整信息（包含自增的Id）
            return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, user);
        }

        /// <summary>
        /// 根据ID获取用户
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUserById(int id)
        {
            var user = await _dbContext.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound("用户不存在");
            }
            return Ok(user);
        }

        /// <summary>
        /// 更新用户
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, User updatedUser)
        {
            if (id != updatedUser.Id)
            {
                return BadRequest("用户ID不匹配");
            }

            _dbContext.Entry(updatedUser).State = EntityState.Modified;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
                {
                    return NotFound("用户不存在");
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        /// <summary>
        /// 删除用户
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _dbContext.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound("用户不存在");
            }

            _dbContext.Users.Remove(user);
            await _dbContext.SaveChangesAsync();

            return NoContent();
        }

        // 辅助方法：检查用户是否存在
        private bool UserExists(int id)
        {
            return _dbContext.Users.Any(e => e.Id == id);
        }

        // 可选：单个接口允许匿名（比如注册接口）
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<User>> Register(User user)
        {
            if (await _dbContext.Users.AnyAsync(u => u.UserName == user.UserName))
            {
                return BadRequest(new { Message = "用户名已存在" });
            }
            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();
            return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, user);
        }





        [HttpPost("{userId}/roles")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignRoles(int userId, List<int> roleIds)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return NotFound();

            // 清除原有角色
            var existing = _dbContext.UserRoles.Where(ur => ur.UserId == userId);
            _dbContext.UserRoles.RemoveRange(existing);

            // 添加新角色
            foreach (var roleId in roleIds)
            {
                _dbContext.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
            }
            await _dbContext.SaveChangesAsync();
            return Ok();
        }
    }
    }
