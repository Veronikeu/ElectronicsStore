using ElectronicsStore.Data;
using ElectronicsStore.DTOs;
using ElectronicsStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WarrantyController : ControllerBase
{
    private readonly AppDbContext _db;
    public WarrantyController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var claims = await _db.WarrantyClaims
            .Include(c => c.Sale).ThenInclude(s => s!.Product)
            .Include(c => c.Sale).ThenInclude(s => s!.Seller)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        return Ok(claims);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateClaimDto dto)
    {
        var sale = await _db.Sales.FindAsync(dto.SaleId);
        if (sale == null) return NotFound(new { message = "Продажа не найдена" });
        if (DateTime.UtcNow > sale.WarrantyEnd)
            return BadRequest(new { message = "Гарантийный срок истёк" });

        var claim = new WarrantyClaim
        {
            SaleId = dto.SaleId,
            Description = dto.Description,
            Status = "Принято"
        };
        _db.WarrantyClaims.Add(claim);
        await _db.SaveChangesAsync();
        return Ok(claim);
    }

    // 🆕 Редактирование обращения (только админ)
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateClaimDto dto)
    {
        var claim = await _db.WarrantyClaims.FindAsync(id);
        if (claim == null) return NotFound(new { message = "Обращение не найдено" });

        claim.Description = dto.Description;
        claim.Status = dto.Status;

        if (dto.Status == "Выдано обратно" || dto.Status == "Отказано")
            claim.ClosedAt = DateTime.UtcNow;
        else
            claim.ClosedAt = null;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Обращение обновлено" });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
    {
        var claim = await _db.WarrantyClaims.FindAsync(id);
        if (claim == null) return NotFound();
        var allowed = new[] { "Принято", "В ремонте", "Выдано обратно", "Отказано" };
        if (!allowed.Contains(status))
            return BadRequest(new { message = "Недопустимый статус" });
        claim.Status = status;
        if (status == "Выдано обратно" || status == "Отказано")
            claim.ClosedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(claim);
    }

    // 🆕 Удаление обращения (только админ)
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var claim = await _db.WarrantyClaims.FindAsync(id);
        if (claim == null) return NotFound(new { message = "Обращение не найдено" });
        _db.WarrantyClaims.Remove(claim);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Обращение удалено" });
    }
}

// 🆕 DTO для редактирования обращения
public class UpdateClaimDto
{
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Принято";
}