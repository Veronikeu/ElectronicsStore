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
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? inStock,
        [FromQuery] string? category,
        [FromQuery] string? brand,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice)
    {
        var query = _db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p =>
                p.Name.Contains(search) ||
                p.Model.Contains(search) ||
                p.SerialNumber.Contains(search) ||
                p.Brand.Contains(search));
        if (!string.IsNullOrWhiteSpace(category) && category != "Все")
            query = query.Where(p => p.Category == category);
        if (!string.IsNullOrWhiteSpace(brand) && brand != "Все")
            query = query.Where(p => p.Brand == brand);
        if (minPrice.HasValue)
            query = query.Where(p => p.RetailPrice >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(p => p.RetailPrice <= maxPrice.Value);
        if (inStock.HasValue && inStock.Value)
            query = query.Where(p => !p.IsSold && p.StockQuantity > 0);
        var products = await query.OrderBy(p => p.Name).ToListAsync();
        return Ok(products);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var cats = await _db.Products.Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync();
        return Ok(cats);
    }

    [HttpGet("brands")]
    public async Task<IActionResult> GetBrands()
    {
        var brands = await _db.Products.Select(p => p.Brand).Distinct().OrderBy(b => b).ToListAsync();
        return Ok(brands);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "Товар не найден" });
        return Ok(p);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] List<ProductCreateDto> dtos)
    {
        var products = dtos.Select(d => new Product
        {
            Name = d.Name,
            Model = d.Model,
            SerialNumber = d.SerialNumber,
            Brand = d.Brand,
            Category = d.Category,
            ImageUrl = d.ImageUrl,
            Color = d.Color,
            Storage = d.Storage,
            Ram = d.Ram,
            Screen = d.Screen,
            Processor = d.Processor,
            Description = d.Description,
            Weight = d.Weight,
            Material = d.Material,
            Interfaces = d.Interfaces,
            Wireless = d.Wireless,
            Country = d.Country,
            Article = d.Article,
            Battery = d.Battery,
            Os = d.Os,
            WarrantyMonths = d.WarrantyMonths == 0 ? 12 : d.WarrantyMonths,
            StockQuantity = d.StockQuantity == 0 ? 1 : d.StockQuantity,
            PurchasePrice = d.PurchasePrice,
            RetailPrice = d.RetailPrice,
            ArrivalDate = DateTime.UtcNow
        }).ToList();
        _db.Products.AddRange(products);
        await _db.SaveChangesAsync();
        return Ok(products);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] ProductUpdateDto dto)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "Товар не найден" });
        p.Name = dto.Name;
        p.Model = dto.Model;
        p.Brand = dto.Brand;
        p.Category = dto.Category;
        p.Color = dto.Color;
        p.Storage = dto.Storage;
        p.Ram = dto.Ram;
        p.Screen = dto.Screen;
        p.Processor = dto.Processor;
        p.Description = dto.Description;
        p.Weight = dto.Weight;
        p.Material = dto.Material;
        p.Interfaces = dto.Interfaces;
        p.Wireless = dto.Wireless;
        p.Country = dto.Country;
        p.Article = dto.Article;
        p.Battery = dto.Battery;
        p.Os = dto.Os;
        p.WarrantyMonths = dto.WarrantyMonths;
        p.RetailPrice = dto.RetailPrice;
        await _db.SaveChangesAsync();
        return Ok(p);
    }

    [HttpPut("{id}/restock")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Restock(int id, [FromBody] RestockDto dto)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "Товар не найден" });
        p.StockQuantity += dto.Quantity;
        if (p.StockQuantity > 0) p.IsSold = false;
        p.ArrivalDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = $"Добавлено {dto.Quantity} шт. Остаток: {p.StockQuantity}", stockQuantity = p.StockQuantity });
    }

    // 🆕 Резерв товара (уменьшает остаток на 1 при добавлении в корзину)
    [HttpPut("{id}/reserve")]
    [Authorize]
    public async Task<IActionResult> Reserve(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "Товар не найден" });
        if (p.StockQuantity <= 0)
            return BadRequest(new { message = "Товар закончился" });

        p.StockQuantity -= 1;
        p.ReservedAt = DateTime.UtcNow;
        if (p.StockQuantity == 0) p.IsSold = true;
        await _db.SaveChangesAsync();
        return Ok(new { stockQuantity = p.StockQuantity });
    }

    // 🆕 Снятие резерва (возвращает товар на склад при удалении из корзины)
    [HttpPut("{id}/unreserve")]
    [Authorize]
    public async Task<IActionResult> Unreserve(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound(new { message = "Товар не найден" });

        // Если товар уже продан — не возвращаем
        if (p.IsSold && p.StockQuantity == 0)
            return Ok(new { message = "Товар уже продан", stockQuantity = p.StockQuantity });

        p.StockQuantity += 1;
        p.ReservedAt = null;
        p.IsSold = false;
        await _db.SaveChangesAsync();
        return Ok(new { stockQuantity = p.StockQuantity });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await _db.Products.FindAsync(id);
        if (p == null) return NotFound();
        if (p.IsSold) return BadRequest("Нельзя удалить проданный товар");
        _db.Products.Remove(p);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// 🆕 DTO для пополнения склада
public class RestockDto
{
    public int Quantity { get; set; }
}