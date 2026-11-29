using ElectronicsStore.Data;
using ElectronicsStore.DTOs;
using ElectronicsStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Users.Select(u => new { u.Id, u.Login, u.FullName, u.Role, u.IsBlocked }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Login == dto.Login))
            return BadRequest(new { message = "Логин уже занят" });
        var user = new User
        {
            Login = dto.Login,
            FullName = dto.FullName,
            Role = dto.Role,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.Login, user.FullName, user.Role, user.IsBlocked });
    }

    // 🆕 Редактирование пользователя
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { message = "Пользователь не найден" });

        user.FullName = dto.FullName;
        user.Role = dto.Role;

        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.Login, user.FullName, user.Role, user.IsBlocked });
    }

    [HttpPut("{id}/block")]
    public async Task<IActionResult> ToggleBlock(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();
        user.IsBlocked = !user.IsBlocked;
        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.Login, user.FullName, user.Role, user.IsBlocked });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();
        if (user.Login == "admin") return BadRequest(new { message = "Нельзя удалить главного администратора" });
        var hasSales = await _db.Sales.AnyAsync(s => s.SellerId == id);
        if (hasSales)
        {
            user.IsBlocked = true;
            await _db.SaveChangesAsync();
            return Ok(new { message = "Пользователь заблокирован (имеет продажи)", user.Id, user.Login, user.FullName, user.Role, user.IsBlocked });
        }
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// 🆕 DTO для редактирования пользователя
public class UpdateUserDto
{
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Seller";
    public string? NewPassword { get; set; }
}