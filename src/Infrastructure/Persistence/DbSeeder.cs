using Application.Common.Interfaces.Auth;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext dbContext, IPasswordHasher passwordHasher)
        {
            bool hasChanges = false;

            if (!await dbContext.Users.AnyAsync(u => u.Username == "admin"))
            {
                var admin = User.Create(
                    "admin",
                    "admin@testapp.local",
                    passwordHasher.Hash("Admin123!"),
                    "Admin");

                await dbContext.Users.AddAsync(admin);
                hasChanges = true;
            }

            if (!await dbContext.Users.AnyAsync(u => u.Username == "staff"))
            {
                var staff = User.Create(
                    "staff",
                    "staff@testapp.local",
                    passwordHasher.Hash("Staff123!"),
                    "Staff");

                await dbContext.Users.AddAsync(staff);
                hasChanges = true;
            }

            if (!await dbContext.Products.AnyAsync())
            {
                var products = new List<Product>
                {
                    Product.Create("SP-001", "Bàn phím cơ Keychron K2 Pro", "Bàn phím cơ không dây 75%, hỗ trợ QMK/VIA, switch Brown", 25, 2150000m),
                    Product.Create("SP-002", "Chuột không dây Logitech MX Master 3S", "Chuột công thái học 8000 DPI, sạc USB-C, kết nối đa thiết bị", 40, 2390000m),
                    Product.Create("SP-003", "Màn hình Dell UltraSharp U2723QE 27\" 4K", "Tấm nền IPS Black, độ phân giải 4K UHD, hỗ trợ USB-C Hub 90W", 12, 12900000m),
                    Product.Create("SP-004", "Tai nghe Sony WH-1000XM5", "Tai nghe chụp tai chống ồn chủ động ANC, pin 30 giờ", 18, 7490000m),
                    Product.Create("SP-005", "Ổ cứng SSD Samsung 990 Pro 1TB NVMe", "Chuẩn PCIe Gen 4.0 x4, tốc độ đọc lên đến 7450 MB/s", 35, 2890000m),
                    Product.Create("SP-006", "RAM Corsair Vengeance DDR5 32GB", "Kit 2x16GB Bus 6000MHz, tản nhiệt nhôm đen", 20, 3150000m),
                    Product.Create("SP-007", "Webcam Logitech Brio 4K", "Webcam 4K Ultra HD, hỗ trợ Windows Hello và HDR", 15, 4200000m),
                    Product.Create("SP-008", "Hub chuyển đổi Anker 7-in-1 USB-C", "HDMI 4K, 2x USB-A, khe thẻ SD/microSD, sạc nhanh PD 100W", 50, 890000m),
                    Product.Create("SP-009", "Giá đỡ Laptop hợp kim nhôm", "Tản nhiệt tốt, gập gọn tiện lợi, phù hợp laptop 13-17 inch", 60, 450000m),
                    Product.Create("SP-010", "Ghế công thái học Sihoo M57", "Lưng lưới thoáng khí, tựa đầu 2D, tay vịn 3D, ngả lưng 126 độ", 8, 4590000m)
                };

                await dbContext.Products.AddRangeAsync(products);
                hasChanges = true;
            }

            if (hasChanges)
            {
                await dbContext.SaveChangesAsync();
            }
        }
    }
}
