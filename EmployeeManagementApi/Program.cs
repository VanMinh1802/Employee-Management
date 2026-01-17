using EmployeeManagementApi.Models;
using EmployeeManagementApi.Services;
using EmployeeManagementApi.Mappings;
using FluentValidation;
using FluentValidation.AspNetCore;
using EmployeeManagementApi.Validators;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using EmployeeManagementApi.Service;

var builder = WebApplication.CreateBuilder(args);

//Lay cau hinh tu EmployeeDatabase trong appsettings.json va nap vao class EmployeeDatabaseSettings
builder.Services.Configure<EmployeeDatabaseSettings>(builder.Configuration.GetSection("EmployeeStoreDatabase"));
//dang ky EmployeeService vao he thong
//builder.Services.AddSingleton<IEmployeeService, EmployeeService>();

//tạo mới mỗi khi có request đến, an toàn hơn trong môi trường web
builder.Services.AddSingleton<IEmployeeService, EmployeeService>();

// 1. Đăng ký AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

// 2. Đăng ký FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<EmployeeValidator>();

// Dang ki token service
builder.Services.AddScoped<ITokenService, TokenService>();

//Them cau hinh Authentication su dung JWT Bearer
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["TokenKey"]!)),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

// Cau hinh CORS de cho phep Angular (port 4200) goi API4
//lay cau hinh cors tu appsettings.json
var allowOrigins = builder.Configuration.GetValue<string>("AllowedOrigins");
builder.Services.AddCors(options =>
{
  options.AddPolicy("AllowAngularApp",
      policy =>
      {
        policy.WithOrigins(allowOrigins!)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("X-Pagination");
      });
});

builder.Services.AddControllers();
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();
}


// app.UseHttpsRedirection(); // Tat cai nay di de tranh loi khi chay o che do HTTP

app.UseCors("AllowAngularApp"); // Kich hoat CORS

//cho phep truy cap vao folder wwwroot qua duong dan http://localhost:5055/images/...
app.UseStaticFiles();

app.UseAuthentication();//su dung xac thuc

app.UseAuthorization();//su dung phan quyen

//Dang ky middleware xu ly loi toan cuc
app.UseMiddleware<EmployeeManagementApi.Middleware.ExceptionMiddleware>();

app.MapControllers();//map cac duong dan API

app.Run();
