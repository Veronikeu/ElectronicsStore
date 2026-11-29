using ElectronicsStore.Models;
using System.Text.Json;

namespace ElectronicsStore.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        // 1. Пользователи
        if (!db.Users.Any())
        {
            db.Users.Add(new User
            {
                Login = "admin",
                FullName = "Администратор",
                Role = "Admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123")
            });
            db.Users.Add(new User
            {
                Login = "seller1",
                FullName = "Иванов Иван",
                Role = "Seller",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("seller123")
            });
            db.Users.Add(new User
            {
                Login = "seller2",
                FullName = "Петрова Анна",
                Role = "Seller",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("seller123")
            });
            db.SaveChanges();
        }

        // 2. Товары из JSON
        if (!db.Products.Any())
        {
            var jsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "products.json");
            if (!File.Exists(jsonPath))
                jsonPath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "products.json");
            if (File.Exists(jsonPath))
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var list = JsonSerializer.Deserialize<List<ProductJson>>(File.ReadAllText(jsonPath), options);
                if (list != null)
                {
                    var products = list.Select(p => new Product
                    {
                        Name = p.Name?.Trim() ?? "",
                        Model = p.Model?.Trim() ?? "",
                        SerialNumber = p.SerialNumber?.Trim() ?? "",
                        Brand = p.Brand?.Trim() ?? "",
                        Category = p.Category?.Trim() ?? "",
                        ImageUrl = p.ImageUrl?.Trim() ?? "",
                        Color = p.Color?.Trim() ?? "",
                        Storage = p.Storage?.Trim() ?? "",
                        Ram = p.Ram?.Trim() ?? "",
                        Screen = p.Screen?.Trim() ?? "",
                        Processor = p.Processor?.Trim() ?? "",
                        Description = p.Description?.Trim() ?? "",
                        // 🆕 Новые поля
                        Weight = p.Weight?.Trim() ?? "",
                        Material = p.Material?.Trim() ?? "",
                        Interfaces = p.Interfaces?.Trim() ?? "",
                        Wireless = p.Wireless?.Trim() ?? "",
                        Country = p.Country?.Trim() ?? "",
                        Article = p.Article?.Trim() ?? "",
                        Battery = p.Battery?.Trim() ?? "",
                        Os = p.Os?.Trim() ?? "",
                        WarrantyMonths = p.WarrantyMonths == 0 ? 12 : p.WarrantyMonths,
                        StockQuantity = p.StockQuantity == 0 ? 1 : p.StockQuantity,
                        PurchasePrice = p.PurchasePrice,
                        RetailPrice = p.RetailPrice
                    }).ToList();
                    db.Products.AddRange(products);
                    db.SaveChanges();
                }
            }
        }

        // 3. Тестовые продажи (если их нет)
        if (!db.Sales.Any())
        {
            var seller1 = db.Users.First(u => u.Login == "seller1");
            var seller2 = db.Users.First(u => u.Login == "seller2");
            var products = db.Products.ToList();

            // Продажа 1
            var product1 = products.First(p => p.Model == "iPhone 15 Pro Max");
            var sale1 = new Sale
            {
                ProductId = product1.Id,
                SellerId = seller1.Id,
                BuyerFullName = "Смирнов Дмитрий Олегович",
                BuyerPhone = "+7 (922) 555-44-33",
                TotalSum = product1.RetailPrice,
                SaleDate = DateTime.UtcNow.AddDays(-15),
                WarrantyStart = DateTime.UtcNow.AddDays(-15),
                WarrantyEnd = DateTime.UtcNow.AddDays(-15).AddMonths(12)
            };
            db.Sales.Add(sale1);
            product1.StockQuantity -= 1;

            // Продажа 2
            var product2 = products.First(p => p.Model == "MacBook Air 13 M3");
            var sale2 = new Sale
            {
                ProductId = product2.Id,
                SellerId = seller2.Id,
                BuyerFullName = "Петрова Анна Сергеевна",
                BuyerPhone = "+7 (912) 987-65-43",
                TotalSum = product2.RetailPrice,
                SaleDate = DateTime.UtcNow.AddDays(-10),
                WarrantyStart = DateTime.UtcNow.AddDays(-10),
                WarrantyEnd = DateTime.UtcNow.AddDays(-10).AddMonths(24)
            };
            db.Sales.Add(sale2);
            product2.StockQuantity -= 1;

            // Продажа 3
            var product3 = products.First(p => p.Model == "Sony WH-1000XM5");
            var sale3 = new Sale
            {
                ProductId = product3.Id,
                SellerId = seller1.Id,
                BuyerFullName = "Сидоров Алексей Владимирович",
                BuyerPhone = "+7 (950) 111-22-33",
                TotalSum = product3.RetailPrice,
                SaleDate = DateTime.UtcNow.AddDays(-2),
                WarrantyStart = DateTime.UtcNow.AddDays(-2),
                WarrantyEnd = DateTime.UtcNow.AddDays(-2).AddMonths(12)
            };
            db.Sales.Add(sale3);
            product3.StockQuantity -= 1;

            // Продажа 4
            var product4 = products.First(p => p.Model == "Samsung Galaxy S24 Ultra");
            var sale4 = new Sale
            {
                ProductId = product4.Id,
                SellerId = seller2.Id,
                BuyerFullName = "Козлова Мария Ивановна",
                BuyerPhone = "+7 (903) 444-55-66",
                TotalSum = product4.RetailPrice,
                SaleDate = DateTime.UtcNow.AddDays(-1),
                WarrantyStart = DateTime.UtcNow.AddDays(-1),
                WarrantyEnd = DateTime.UtcNow.AddDays(-1).AddMonths(12)
            };
            db.Sales.Add(sale4);
            product4.StockQuantity -= 1;

            db.SaveChanges();

            // 4. Тестовые гарантийные обращения
            var claim1 = new WarrantyClaim
            {
                SaleId = sale1.Id,
                Description = "Не работает кнопка включения",
                Status = "Выдано обратно",
                ClosedAt = DateTime.UtcNow.AddDays(-3)
            };
            db.WarrantyClaims.Add(claim1);
            var claim2 = new WarrantyClaim
            {
                SaleId = sale2.Id,
                Description = "Не включается после обновления ОС",
                Status = "В ремонте"
            };
            db.WarrantyClaims.Add(claim2);
            var claim3 = new WarrantyClaim
            {
                SaleId = sale3.Id,
                Description = "Плохо держат заряд",
                Status = "Отказано",
                ClosedAt = DateTime.UtcNow.AddHours(-12)
            };
            db.WarrantyClaims.Add(claim3);
            db.SaveChanges();
        }
    }
}

public class ProductJson
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string Storage { get; set; } = string.Empty;
    public string Ram { get; set; } = string.Empty;
    public string Screen { get; set; } = string.Empty;
    public string Processor { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    // 🆕 Новые поля
    public string Weight { get; set; } = string.Empty;
    public string Material { get; set; } = string.Empty;
    public string Interfaces { get; set; } = string.Empty;
    public string Wireless { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Article { get; set; } = string.Empty;
    public string Battery { get; set; } = string.Empty;
    public string Os { get; set; } = string.Empty;
    public int WarrantyMonths { get; set; } = 12;
    public int StockQuantity { get; set; } = 1;
    public decimal PurchasePrice { get; set; }
    public decimal RetailPrice { get; set; }
}