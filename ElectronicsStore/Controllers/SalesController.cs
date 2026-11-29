using ElectronicsStore.Data;
using ElectronicsStore.DTOs;
using ElectronicsStore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ElectronicsStore.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SalesController : ControllerBase
{
    private readonly AppDbContext _db;
    public SalesController(AppDbContext db) => _db = db;

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role)!;

    [HttpGet]
    public async Task<IActionResult> GetHistory()
    {
        var query = _db.Sales
            .Include(s => s.Product)
            .Include(s => s.Seller)
            .AsQueryable();
        if (CurrentRole != "Admin")
            query = query.Where(s => s.SellerId == CurrentUserId);
        var sales = await query.OrderByDescending(s => s.SaleDate).ToListAsync();
        var dtos = sales.Select(s => new SaleDto
        {
            Id = s.Id,
            SaleDate = s.SaleDate,
            ProductId = s.ProductId,
            ProductName = s.Product?.Name ?? "Товар удален",
            ProductModel = s.Product?.Model ?? "",
            ProductSerial = s.Product?.SerialNumber ?? "",
            SellerId = s.SellerId,
            SellerName = s.Seller?.FullName ?? $"Продавец #{s.SellerId}",
            BuyerFullName = s.BuyerFullName,
            BuyerPhone = s.BuyerPhone,
            TotalSum = s.TotalSum,
            WarrantyStart = s.WarrantyStart,
            WarrantyEnd = s.WarrantyEnd
        }).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var sale = await _db.Sales
            .Include(s => s.Product)
            .Include(s => s.Seller)
            .Include(s => s.WarrantyClaims)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (sale == null) return NotFound(new { message = "Продажа не найдена" });
        if (CurrentRole != "Admin" && sale.SellerId != CurrentUserId)
            return Forbid();
        return Ok(new
        {
            sale.Id,
            sale.SaleDate,
            ProductName = sale.Product?.Name,
            ProductModel = sale.Product?.Model,
            ProductSerial = sale.Product?.SerialNumber,
            ProductCategory = sale.Product?.Category,
            ProductBrand = sale.Product?.Brand,
            SellerName = sale.Seller?.FullName,
            sale.BuyerFullName,
            sale.BuyerPhone,
            sale.TotalSum,
            sale.WarrantyStart,
            sale.WarrantyEnd,
            WarrantyClaims = sale.WarrantyClaims.Select(c => new
            {
                c.Id,
                c.Description,
                c.Status,
                c.CreatedAt,
                c.ClosedAt
            }).ToList()
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateSale([FromBody] CreateSaleDto dto)
    {
        var product = await _db.Products.FindAsync(dto.ProductId);
        if (product == null) return NotFound(new { message = "Товар не найден" });
        if (product.IsSold || product.StockQuantity <= 0)
            return BadRequest(new { message = "Товар недоступен для продажи" });
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            product.StockQuantity -= 1;
            if (product.StockQuantity <= 0) product.IsSold = true;
            var sale = new Sale
            {
                ProductId = product.Id,
                SellerId = CurrentUserId,
                BuyerFullName = dto.BuyerFullName,
                BuyerPhone = dto.BuyerPhone,
                TotalSum = product.RetailPrice,
                SaleDate = DateTime.UtcNow,
                WarrantyStart = DateTime.UtcNow,
                WarrantyEnd = DateTime.UtcNow.AddMonths(dto.WarrantyMonths)
            };
            _db.Sales.Add(sale);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new { success = true, saleId = sale.Id, totalSum = sale.TotalSum });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, new { message = "Ошибка сервера: " + ex.Message });
        }
    }

    [HttpPost("multi")]
    public async Task<IActionResult> CreateMultiSale([FromBody] CreateMultiSaleDto dto)
    {
        if (dto.Items == null || !dto.Items.Any())
            return BadRequest(new { message = "Корзина пуста" });
        if (string.IsNullOrWhiteSpace(dto.BuyerFullName))
            return BadRequest(new { message = "Укажите ФИО покупателя" });
        if (string.IsNullOrWhiteSpace(dto.BuyerPhone))
            return BadRequest(new { message = "Укажите телефон покупателя" });

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var saleIds = new List<int>();
            decimal totalSum = 0;

            foreach (var item in dto.Items)
            {
                var product = await _db.Products.FindAsync(item.ProductId);
                if (product == null)
                {
                    await tx.RollbackAsync();
                    return NotFound(new { message = $"Товар с ID {item.ProductId} не найден" });
                }

                // ✅ Проверка: остаток должен быть >= 0 (он уже уменьшен при резерве в корзине)
                if (product.StockQuantity < 0)
                {
                    await tx.RollbackAsync();
                    return BadRequest(new { message = $"Товар {product.Name} недоступен" });
                }

                // ✅ Снимаем резерв — товар официально продан
                // StockQuantity НЕ уменьшаем, т.к. он уже уменьшен при добавлении в корзину
                product.ReservedAt = null;
                if (product.StockQuantity == 0) product.IsSold = true;

                var sale = new Sale
                {
                    ProductId = product.Id,
                    SellerId = CurrentUserId,
                    BuyerFullName = dto.BuyerFullName,
                    BuyerPhone = dto.BuyerPhone,
                    TotalSum = product.RetailPrice * item.Quantity,
                    SaleDate = DateTime.UtcNow,
                    WarrantyStart = DateTime.UtcNow,
                    WarrantyEnd = DateTime.UtcNow.AddMonths(dto.WarrantyMonths)
                };
                _db.Sales.Add(sale);
                await _db.SaveChangesAsync();
                saleIds.Add(sale.Id);
                totalSum += sale.TotalSum;
            }

            await tx.CommitAsync();
            return Ok(new { success = true, saleIds, totalSum, message = $"Продажа оформлена! Сумма: {totalSum:N0} ₽" });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, new { message = "Ошибка сервера: " + ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSaleDto dto)
    {
        var sale = await _db.Sales.FindAsync(id);
        if (sale == null) return NotFound(new { message = "Продажа не найдена" });
        sale.BuyerFullName = dto.BuyerFullName;
        sale.BuyerPhone = dto.BuyerPhone;
        sale.TotalSum = dto.TotalSum;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Продажа обновлена" });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var sale = await _db.Sales.Include(s => s.Product).FirstOrDefaultAsync(s => s.Id == id);
        if (sale == null) return NotFound(new { message = "Продажа не найдена" });

        // Возвращаем товар на склад
        if (sale.Product != null)
        {
            sale.Product.StockQuantity += 1;
            sale.Product.IsSold = false;
        }
        _db.Sales.Remove(sale);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Продажа удалена, товар возвращён на склад" });
    }
}

// 🆕 DTO для редактирования продажи
public class UpdateSaleDto
{
    public string BuyerFullName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public decimal TotalSum { get; set; }
}