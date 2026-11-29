using ElectronicsStore.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ElectronicsStore.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    public ReportsController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role)!;

    // Сводка за 30 дней
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-30);
        var end = to ?? DateTime.UtcNow;
        var sales = _db.Sales.Where(s => s.SaleDate >= start && s.SaleDate <= end);
        if (CurrentRole != "Admin")
            sales = sales.Where(s => s.SellerId == CurrentUserId);
        var totalSum = await sales.SumAsync(s => s.TotalSum);
        var count = await sales.CountAsync();
        return Ok(new { totalSum, count, from = start, to = end });
    }

    // По продавцам (только админ)
    [HttpGet("by-sellers")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BySellers([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-30);
        var end = to ?? DateTime.UtcNow;
        var stats = await _db.Sales
            .Where(s => s.SaleDate >= start && s.SaleDate <= end)
            .GroupBy(s => new { s.SellerId, s.Seller!.FullName })
            .Select(g => new
            {
                SellerId = g.Key.SellerId,
                SellerName = g.Key.FullName,
                Count = g.Count(),
                TotalSum = g.Sum(x => x.TotalSum)
            })
            .ToListAsync();
        return Ok(stats);
    }

    // Топ товаров
    [HttpGet("top-products")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> TopProducts()
    {
        var top = await _db.Sales
            .Include(s => s.Product)
            .GroupBy(s => s.Product!.Model)
            .Select(g => new { Model = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync();
        return Ok(top);
    }

    // План на месяц
    [HttpGet("plan")]
    public async Task<IActionResult> Plan()
    {
        var monthlyTarget = decimal.Parse(_config["SalesPlan:MonthlyTarget"] ?? "500000");
        var weeklyTarget = decimal.Parse(_config["SalesPlan:WeeklyTarget"] ?? "125000");
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var sales = _db.Sales.Where(s => s.SaleDate >= monthStart && s.SaleDate < monthEnd);
        if (CurrentRole != "Admin")
            sales = sales.Where(s => s.SellerId == CurrentUserId);
        var currentSum = await sales.SumAsync(s => s.TotalSum);
        var currentCount = await sales.CountAsync();
        var percent = monthlyTarget > 0 ? (double)(currentSum / monthlyTarget) * 100 : 0;
        return Ok(new
        {
            monthlyTarget,
            weeklyTarget,
            currentSum,
            currentCount,
            percent = Math.Round(percent, 1),
            remaining = Math.Max(0, monthlyTarget - currentSum),
            daysLeft = (monthEnd - now).Days
        });
    }

    // По неделям
    [HttpGet("weekly")]
    public async Task<IActionResult> Weekly()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var sales = _db.Sales.Where(s => s.SaleDate >= monthStart && s.SaleDate < monthEnd);
        if (CurrentRole != "Admin")
            sales = sales.Where(s => s.SellerId == CurrentUserId);
        var allSales = await sales.ToListAsync();
        var weeks = new[]
        {
            new { Name = "1 неделя", Start = monthStart, End = monthStart.AddDays(7) },
            new { Name = "2 неделя", Start = monthStart.AddDays(7), End = monthStart.AddDays(14) },
            new { Name = "3 неделя", Start = monthStart.AddDays(14), End = monthStart.AddDays(21) },
            new { Name = "4 неделя", Start = monthStart.AddDays(21), End = monthEnd }
        };
        var result = weeks.Select(w => new
        {
            week = w.Name,
            sum = allSales.Where(s => s.SaleDate >= w.Start && s.SaleDate < w.End).Sum(s => s.TotalSum),
            count = allSales.Where(s => s.SaleDate >= w.Start && s.SaleDate < w.End).Count()
        }).ToList();
        return Ok(result);
    }

    // Средний чек
    [HttpGet("average-check")]
    public async Task<IActionResult> AverageCheck()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var sales = _db.Sales.Where(s => s.SaleDate >= monthStart);
        if (CurrentRole != "Admin")
            sales = sales.Where(s => s.SellerId == CurrentUserId);
        var avg = await sales.AverageAsync(s => (double?)s.TotalSum) ?? 0;
        var count = await sales.CountAsync();
        var total = await sales.SumAsync(s => s.TotalSum);
        return Ok(new { average = Math.Round(avg, 2), count, total });
    }

    // Статистика гарантий
    [HttpGet("warranty-stats")]
    public async Task<IActionResult> WarrantyStats()
    {
        var stats = await _db.WarrantyClaims
            .GroupBy(c => c.Status)
            .Select(g => new { status = g.Key, count = g.Count() })
            .ToListAsync();
        var total = stats.Sum(s => s.count);
        var refused = stats.FirstOrDefault(s => s.status == "Отказано")?.count ?? 0;
        var refusePercent = total > 0 ? Math.Round((double)refused / (double)total * 100, 1) : 0;
        return Ok(new { items = stats, total, refusePercent });
    }

    // Сравнение с прошлым месяцем
    [HttpGet("month-comparison")]
    public async Task<IActionResult> MonthComparison()
    {
        var now = DateTime.UtcNow;
        var thisMonthStart = new DateTime(now.Year, now.Month, 1);
        var lastMonthStart = thisMonthStart.AddMonths(-1);
        var thisMonthSales = _db.Sales.Where(s => s.SaleDate >= thisMonthStart);
        var lastMonthSales = _db.Sales.Where(s => s.SaleDate >= lastMonthStart && s.SaleDate < thisMonthStart);
        if (CurrentRole != "Admin")
        {
            thisMonthSales = thisMonthSales.Where(s => s.SellerId == CurrentUserId);
            lastMonthSales = lastMonthSales.Where(s => s.SellerId == CurrentUserId);
        }
        var thisSum = await thisMonthSales.SumAsync(s => s.TotalSum);
        var lastSum = await lastMonthSales.SumAsync(s => s.TotalSum);
        var thisCount = await thisMonthSales.CountAsync();
        var lastCount = await lastMonthSales.CountAsync();
        var sumDiff = lastSum > 0 ? Math.Round((double)(thisSum - lastSum) / (double)lastSum * 100, 1) : 0;
        var countDiff = lastCount > 0 ? Math.Round((double)(thisCount - lastCount) / (double)lastCount * 100, 1) : 0;
        return Ok(new
        {
            thisMonth = new { sum = thisSum, count = thisCount },
            lastMonth = new { sum = lastSum, count = lastCount },
            sumDiff,
            countDiff
        });
    }

    // 🆕 Детальная статистика (по категориям, брендам, дорогие продажи) — видна всем
    [HttpGet("detailed")]
    public async Task<IActionResult> DetailedStats()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var query = _db.Sales.Where(s => s.SaleDate >= monthStart);
        if (CurrentRole != "Admin")
            query = query.Where(s => s.SellerId == CurrentUserId);

        var salesList = await query.Include(s => s.Product).ToListAsync();

        var byCategory = salesList
            .Where(s => s.Product != null)
            .GroupBy(s => s.Product!.Category)
            .Select(g => new { category = g.Key, count = g.Count(), sum = g.Sum(x => x.TotalSum) })
            .OrderByDescending(x => x.sum)
            .ToList();

        var byBrand = salesList
            .Where(s => s.Product != null)
            .GroupBy(s => s.Product!.Brand)
            .Select(g => new { brand = g.Key, count = g.Count(), sum = g.Sum(x => x.TotalSum) })
            .OrderByDescending(x => x.sum)
            .ToList();

        var expensiveSales = salesList
            .Where(s => s.Product != null)
            .OrderByDescending(s => s.TotalSum)
            .Take(5)
            .Select(s => new
            {
                product = s.Product!.Name + " " + s.Product.Model,
                buyer = s.BuyerFullName,
                sum = s.TotalSum,
                date = s.SaleDate
            })
            .ToList();

        return Ok(new { byCategory, byBrand, expensiveSales });
    }

    // 🆕 Выручка за год
    [HttpGet("yearly")]
    public async Task<IActionResult> Yearly()
    {
        var now = DateTime.UtcNow;
        var yearStart = new DateTime(now.Year, 1, 1);
        var yearEnd = yearStart.AddYears(1);

        var sales = _db.Sales.Where(s => s.SaleDate >= yearStart && s.SaleDate < yearEnd);
        if (CurrentRole != "Admin")
            sales = sales.Where(s => s.SellerId == CurrentUserId);

        var totalSum = await sales.SumAsync(s => s.TotalSum);
        var count = await sales.CountAsync();

        var byMonth = await sales
            .GroupBy(s => s.SaleDate.Month)
            .Select(g => new { month = g.Key, sum = g.Sum(x => x.TotalSum), count = g.Count() })
            .OrderBy(x => x.month)
            .ToListAsync();

        return Ok(new { totalSum, count, byMonth, year = now.Year });
    }
}