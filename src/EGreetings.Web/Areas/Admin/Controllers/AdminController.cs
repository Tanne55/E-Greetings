using EGreetings.Web.Data;
using EGreetings.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGreetings.Web.Areas.Admin.Controllers;

/// <summary>Lớp cha của mọi trang quản trị: chỉ vai trò Admin mới vào được.</summary>
[Area("Admin"), Authorize(Roles = DbSeeder.AdminRole)]
public abstract class AdminController : AppController;
