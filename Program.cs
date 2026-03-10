// 引入必要的命名空间
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System;
using System.Text;
using 叶宝阳2.DBContext;
using 叶宝阳2.Utils;

// 构建Web应用程序
var builder = WebApplication.CreateBuilder(args);

// 1. 添加控制器服务（支持API）
builder.Services.AddControllers();

// 2. 注册SQL Server数据库上下文（核心配置，括号/分号都完整）
builder.Services.AddDbContext<SqlServerDBContext>(options =>
{
    // 读取连接字符串
    var connectionString = builder.Configuration.GetConnectionString("SqlServerConnection");

    // 校验连接字符串是否为空
    if (string.IsNullOrEmpty(connectionString))
    {
        throw new ArgumentNullException(nameof(connectionString), "连接字符串未配置，请检查appsettings.json");
    }

    // 配置使用SQL Server
    options.UseSqlServer(connectionString);

    // 开发环境开启调试日志（可选）
#if DEBUG
    options.EnableSensitiveDataLogging();
    options.EnableDetailedErrors();
#endif
}); // 这里是AddDbContext配置块的闭合大括号+小括号


// 3. 配置Swagger（核心：部署关键）
builder.Services.AddSwaggerGen(options =>
{
    // 配置Swagger文档信息（必填，否则Swagger页面无内容）
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "叶宝阳2 - 用户管理API", // 文档标题
        Version = "v1", // API版本
        Description = "用户表的增删改查接口，基于.NET 8 + SQL Server + EF Core" // 文档描述
    });

    // 可选：显示接口注释（需先在项目属性中启用“生成XML文档文件”）
    // var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    // var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    // options.IncludeXmlComments(xmlPath);
});


// 注册 JWT 工具类
builder.Services.AddScoped<JwtHelper>();


// 4. 配置 JWT 身份验证（核心）
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"] ?? "");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // 验证发行人
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            // 验证受众
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            // 验证密钥
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(secretKey),
            // 验证过期时间
            ValidateLifetime = true,
            // 允许的时钟偏差（避免本地时间差导致 Token 失效）
            ClockSkew = TimeSpan.Zero
        };
    });

// 5. 启用授权（必须加，否则 [Authorize] 无效）
builder.Services.AddAuthorization();

// 6. 配置 Swagger 支持 JWT 调试（可选，方便测试）
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v2", new() { Title = "用户管理API", Version = "v2" });

    // 添加 JWT 认证按钮
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "请输入 Token：Bearer {你的Token}"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});





// 构建应用程序
var app = builder.Build();


// 4. 配置Swagger中间件（关键：让所有环境都能访问，或指定环境）
// 方式1：仅开发/测试环境启用（推荐）
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseSwagger(); // 启用Swagger JSON端点
    app.UseSwaggerUI(options =>
    {
        // 配置Swagger UI访问路径（默认是 /swagger）
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "用户管理API v1");
        // 可选：设置Swagger UI为默认首页（访问根路径直接打开Swagger）
        options.RoutePrefix = string.Empty;
    });
}



// 3. 开发环境中间件
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// 必须先 Authentication，后 Authorization
app.UseAuthentication(); // 解析 Token
app.UseAuthorization();  // 验证权限


// 4. 路由和授权中间件
app.UseRouting();
app.UseAuthorization();

// 5. 映射控制器路由
app.MapControllers();

// 自动迁移数据库（开发环境）
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SqlServerDBContext>();
    db.Database.Migrate();
}

// 6. 启动应用程序
app.Run(); // 语句结束分号