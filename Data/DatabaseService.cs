using SQLite;
using HockeyMarket.Models;

namespace HockeyMarket.Data;

public class DatabaseService
{
    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    private async Task InitAsync()
    {
        if (_db is not null) return;
        await _initLock.WaitAsync();
        try
        {
            if (_db is not null) return;
            var path = Path.Combine(FileSystem.AppDataDirectory, "hockeymarket.db3");
            _db = new SQLiteAsyncConnection(path);
            await _db.CreateTableAsync<Product>();
            await _db.CreateTableAsync<CartItem>();
            await _db.CreateTableAsync<Favorite>();
            await _db.CreateTableAsync<Order>();
            await _db.CreateTableAsync<OrderItem>();
            await _db.CreateTableAsync<User>();
            if (await _db.Table<Product>().CountAsync() == 0)
                await SeedAsync();
        }
        finally { _initLock.Release(); }
    }

    private async Task SeedAsync()
    {
        var products = new List<Product>
        {
            new() { Name="Игровой свитер Pro", Category="Форма", Description="Дышащий игровой свитер для тренировок и матчей. Удобная посадка и прочные швы.", Price=69.90m, Sizes="XS, S, M, L, XL", Stock=18, Emoji="🏒", IsFeatured=true },
            new() { Name="Шлем защитный", Category="Защита", Description="Защитный хоккейный шлем с регулируемой посадкой.", Price=119.00m, Sizes="S, M, L", Stock=9, Emoji="🪖", IsFeatured=true },
            new() { Name="Хоккейные перчатки", Category="Защита", Description="Перчатки с усиленной защитой пальцев и ладони.", Price=84.50m, Sizes="12, 13, 14", Stock=12, Emoji="🥅", IsFeatured=true },
            new() { Name="Гетры хоккейные", Category="Форма", Description="Эластичные гетры для тренировок и игр.", Price=24.90m, Sizes="S, M, L", Stock=30, Emoji="🧦" },
            new() { Name="Клюшка композитная", Category="Клюшки", Description="Лёгкая композитная клюшка для уверенного контроля шайбы.", Price=149.00m, Sizes="55, 60, 65 flex", Stock=7, Emoji="🏑", IsFeatured=true },
            new() { Name="Коньки хоккейные", Category="Коньки", Description="Удобные коньки с надёжной фиксацией голеностопа.", Price=189.00m, Sizes="39, 40, 41, 42, 43", Stock=6, Emoji="⛸️" },
            new() { Name="Нагрудник игрока", Category="Защита", Description="Защита корпуса с амортизирующими вставками.", Price=99.00m, Sizes="S, M, L, XL", Stock=10, Emoji="🛡️" },
            new() { Name="Шорты хоккейные", Category="Форма", Description="Защитные хоккейные шорты с анатомической посадкой.", Price=109.00m, Sizes="S, M, L, XL", Stock=8, Emoji="🩳" }
        };
        await _db!.InsertAllAsync(products);
    }

    public async Task<List<Product>> GetProductsAsync(string? search = null, string? category = null)
    {
        await InitAsync();
        var query = _db!.Table<Product>();
        if (!string.IsNullOrWhiteSpace(category) && category != "Все")
            query = query.Where(p => p.Category == category);
        var items = await query.OrderBy(p => p.Name).ToListAsync();
        if (!string.IsNullOrWhiteSpace(search))
            items = items.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                || p.Category.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        return items;
    }

    public async Task<Product?> GetProductAsync(int id)
    {
        await InitAsync();
        return await _db!.Table<Product>().Where(p => p.Id == id).FirstOrDefaultAsync();
    }

    public async Task SaveProductAsync(Product product)
    {
        await InitAsync();
        if (product.Id == 0) await _db!.InsertAsync(product);
        else await _db!.UpdateAsync(product);
    }

    public async Task DeleteProductAsync(Product product)
    {
        await InitAsync();
        await _db!.DeleteAsync(product);
        var favorites = await _db.Table<Favorite>().Where(f => f.ProductId == product.Id).ToListAsync();
        foreach (var favorite in favorites) await _db.DeleteAsync(favorite);
    }

    public async Task<List<Product>> GetFeaturedAsync()
    {
        await InitAsync();
        return await _db!.Table<Product>().Where(p => p.IsFeatured).ToListAsync();
    }

    public async Task AddToCartAsync(Product product, string size = "M")
    {
        await InitAsync();
        var currentProduct = await GetProductAsync(product.Id);
        if (currentProduct is null || currentProduct.Stock <= 0) throw new InvalidOperationException("Товар закончился или больше не доступен.");
        var existing = await _db!.Table<CartItem>()
            .Where(x => x.ProductId == product.Id && x.Size == size).FirstOrDefaultAsync();
        var inCart = (await _db.Table<CartItem>().Where(x => x.ProductId == product.Id).ToListAsync()).Sum(x => x.Quantity);
        if (inCart >= currentProduct.Stock) throw new InvalidOperationException("В корзине уже максимальное доступное количество этого товара.");
        if (existing is null)
            await _db.InsertAsync(new CartItem { ProductId=product.Id, ProductName=product.Name, UnitPrice=product.Price, Quantity=1, Size=size });
        else { existing.Quantity++; await _db.UpdateAsync(existing); }
    }

    public async Task<List<CartItem>> GetCartAsync()
    {
        await InitAsync();
        return await _db!.Table<CartItem>().OrderBy(x => x.ProductName).ToListAsync();
    }

    public async Task UpdateCartQuantityAsync(CartItem item, int delta)
    {
        await InitAsync();
        item.Quantity += delta;
        if (item.Quantity <= 0) await _db!.DeleteAsync(item);
        else await _db!.UpdateAsync(item);
    }

    public async Task RemoveCartItemAsync(CartItem item)
    {
        await InitAsync();
        await _db!.DeleteAsync(item);
    }

    public async Task ToggleFavoriteAsync(int productId)
    {
        await InitAsync();
        var found = await _db!.Table<Favorite>().Where(f => f.ProductId == productId).FirstOrDefaultAsync();
        if (found is null) await _db.InsertAsync(new Favorite { ProductId = productId });
        else await _db.DeleteAsync(found);
    }

    public async Task<bool> IsFavoriteAsync(int productId)
    {
        await InitAsync();
        return await _db!.Table<Favorite>().Where(f => f.ProductId == productId).CountAsync() > 0;
    }

    public async Task<List<Product>> GetFavoritesAsync()
    {
        await InitAsync();
        var ids = (await _db!.Table<Favorite>().ToListAsync()).Select(f => f.ProductId).ToHashSet();
        return (await _db.Table<Product>().ToListAsync()).Where(p => ids.Contains(p.Id)).ToList();
    }

    public async Task PlaceOrderAsync(string name, string phone, string address)
    {
        await InitAsync();
        var cart = await GetCartAsync();
        if (cart.Count == 0) throw new InvalidOperationException("Корзина пуста.");
        // Проверяем остатки до создания заказа, чтобы не продать больше, чем есть на складе.
        foreach (var item in cart)
        {
            var product = await GetProductAsync(item.ProductId);
            if (product is null || product.Stock < item.Quantity)
                throw new InvalidOperationException($"Недостаточно товара «{item.ProductName}» на складе. Обнови количество в корзине.");
        }
        var order = new Order { CustomerName=name, Phone=phone, Address=address, CreatedAt=DateTime.Now, Total=cart.Sum(x => x.Total) };
        await _db!.InsertAsync(order);
        foreach (var item in cart)
        {
            await _db.InsertAsync(new OrderItem { OrderId=order.Id, ProductId=item.ProductId, ProductName=item.ProductName, UnitPrice=item.UnitPrice, Quantity=item.Quantity, Size=item.Size });
            var product = await GetProductAsync(item.ProductId);
            if (product is not null) { product.Stock -= item.Quantity; await _db.UpdateAsync(product); }
        }
        await _db.DeleteAllAsync<CartItem>();
    }

    public async Task<List<Order>> GetOrdersAsync()
    {
        await InitAsync();
        return await _db!.Table<Order>().OrderByDescending(o => o.CreatedAt).ToListAsync();
    }

    public async Task<User?> RegisterAsync(string name, string email, string password, string phone)
    {
        await InitAsync();
        if (await _db!.Table<User>().Where(u => u.Email == email).FirstOrDefaultAsync() is not null) return null;
        var user = new User { FullName=name, Email=email, Phone=phone, PasswordHash=Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password))) };
        await _db.InsertAsync(user);
        return user;
    }

    public async Task<User?> LoginAsync(string email, string password)
    {
        await InitAsync();
        var hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password)));
        return await _db!.Table<User>().Where(u => u.Email == email && u.PasswordHash == hash).FirstOrDefaultAsync();
    }
}
