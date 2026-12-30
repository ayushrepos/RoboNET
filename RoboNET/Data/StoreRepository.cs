using System.Security.Cryptography;
using MySqlConnector;
using RoboNET.Models;

namespace RoboNET.Data
{
    public class StoreRepository
    {
        private readonly string _connectionString;

        public StoreRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        }

        private const string ProductSelect = @"
            SELECT p.Id, p.CategoryId, c.Name AS CategoryName, p.Name, p.Sku, p.Price, p.Description, p.Stock, p.Featured
            FROM product p
            JOIN category c ON c.Id = p.CategoryId ";

        public async Task<List<Category>> GetCategoriesAsync()
        {
            var categories = new List<Category>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "SELECT Id, Name FROM category ORDER BY Name";
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                categories.Add(new Category
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }

            return categories;
        }

        public async Task<Category?> GetCategoryAsync(int id)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "SELECT Id, Name FROM category WHERE Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Category
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                };
            }

            return null;
        }

        public async Task<Dictionary<int, int>> GetCategoryCountsAsync()
        {
            var counts = new Dictionary<int, int>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "SELECT CategoryId, COUNT(*) FROM product GROUP BY CategoryId";
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                counts[reader.GetInt32(0)] = (int)reader.GetInt64(1);
            }

            return counts;
        }

        public async Task<List<Product>> GetFeaturedProductsAsync(int count)
        {
            var products = new List<Product>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + "WHERE p.Featured = 1 ORDER BY p.Id DESC LIMIT @count";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@count", count);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(ReadProduct(reader));
            }

            return products;
        }

        public async Task<List<Product>> GetProductsByCategoryAsync(int categoryId)
        {
            var products = new List<Product>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + "WHERE p.CategoryId = @categoryId ORDER BY p.Name";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@categoryId", categoryId);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(ReadProduct(reader));
            }

            return products;
        }

        public async Task<Product?> GetProductAsync(int id)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + "WHERE p.Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);

            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return ReadProduct(reader);
            }

            return null;
        }

        public async Task<List<Product>> SearchProductsAsync(string query)
        {
            var products = new List<Product>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + @"
                WHERE @empty = 1
                   OR p.Name LIKE @term
                   OR p.Sku LIKE @term
                   OR p.Description LIKE @term
                   OR c.Name LIKE @term
                ORDER BY c.Name, p.Name
                LIMIT 100";
            await using var command = new MySqlCommand(sql, connection);
            var trimmed = query.Trim();
            command.Parameters.AddWithValue("@empty", trimmed.Length == 0 ? 1 : 0);
            command.Parameters.AddWithValue("@term", "%" + trimmed + "%");

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(ReadProduct(reader));
            }

            return products;
        }

        public async Task<ProductStats> GetProductStatsAsync()
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT COUNT(*),
                       COALESCE(SUM(Featured = 1), 0),
                       COALESCE(SUM(Stock = 0), 0),
                       COALESCE(SUM(Stock > 0 AND Stock <= 5), 0),
                       COALESCE(SUM(Stock), 0)
                FROM product";
            await using var command = new MySqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();

            return new ProductStats
            {
                TotalProducts = Convert.ToInt32(reader.GetValue(0)),
                FeaturedCount = Convert.ToInt32(reader.GetValue(1)),
                OutOfStockCount = Convert.ToInt32(reader.GetValue(2)),
                LowStockCount = Convert.ToInt32(reader.GetValue(3)),
                TotalStock = Convert.ToInt32(reader.GetValue(4))
            };
        }

        public async Task<List<Product>> GetLowStockProductsAsync(int count)
        {
            var products = new List<Product>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + "WHERE p.Stock <= 5 ORDER BY p.Stock, p.Name LIMIT @count";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@count", count);

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(ReadProduct(reader));
            }

            return products;
        }

        public async Task<List<Product>> GetAdminProductsAsync(string? query, int? categoryId)
        {
            var products = new List<Product>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = ProductSelect + "WHERE 1 = 1 ";
            await using var command = new MySqlCommand { Connection = connection };

            var trimmed = (query ?? string.Empty).Trim();
            if (trimmed.Length > 0)
            {
                sql += "AND (p.Name LIKE @term OR p.Sku LIKE @term OR p.Description LIKE @term) ";
                command.Parameters.AddWithValue("@term", "%" + trimmed + "%");
            }

            if (categoryId.HasValue)
            {
                sql += "AND p.CategoryId = @categoryId ";
                command.Parameters.AddWithValue("@categoryId", categoryId.Value);
            }

            command.CommandText = sql + "ORDER BY c.Name, p.Name";

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                products.Add(ReadProduct(reader));
            }

            return products;
        }

        public async Task<bool> SkuExistsAsync(string sku, int? excludeId)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "SELECT COUNT(*) FROM product WHERE Sku = @sku";
            if (excludeId.HasValue)
            {
                sql += " AND Id <> @id";
            }

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@sku", sku);
            if (excludeId.HasValue)
            {
                command.Parameters.AddWithValue("@id", excludeId.Value);
            }

            return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
        }

        public async Task<int> CreateProductAsync(Product product)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
                INSERT INTO product (CategoryId, Name, Sku, Price, Description, Stock, Featured)
                VALUES (@categoryId, @name, @sku, @price, @description, @stock, @featured);
                SELECT LAST_INSERT_ID();";
            await using var command = new MySqlCommand(sql, connection);
            AddProductParameters(command, product);

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task UpdateProductAsync(Product product)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
                UPDATE product
                SET CategoryId = @categoryId,
                    Name = @name,
                    Sku = @sku,
                    Price = @price,
                    Description = @description,
                    Stock = @stock,
                    Featured = @featured
                WHERE Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            AddProductParameters(command, product);
            command.Parameters.AddWithValue("@id", product.Id);

            await command.ExecuteNonQueryAsync();
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "DELETE FROM product WHERE Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);

            return await command.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> CategoryNameExistsAsync(string name, int? excludeId)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            var sql = "SELECT COUNT(*) FROM category WHERE Name = @name";
            if (excludeId.HasValue)
            {
                sql += " AND Id <> @id";
            }

            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@name", name);
            if (excludeId.HasValue)
            {
                command.Parameters.AddWithValue("@id", excludeId.Value);
            }

            return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
        }

        public async Task<int> CreateCategoryAsync(string name)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "INSERT INTO category (Name) VALUES (@name); SELECT LAST_INSERT_ID();";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@name", name);

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<bool> UpdateCategoryAsync(int id, string name)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "UPDATE category SET Name = @name WHERE Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@name", name);
            command.Parameters.AddWithValue("@id", id);

            return await command.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> DeleteCategoryAsync(int id)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = "DELETE FROM category WHERE Id = @id";
            await using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);

            return await command.ExecuteNonQueryAsync() > 0;
        }

        public async Task<Order> PlaceOrderAsync(CheckoutDetails details, string phone, IReadOnlyDictionary<int, int> items)
        {
            if (items.Count == 0)
            {
                throw new InvalidOperationException("Your order is empty.");
            }

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                var productIds = items.Keys.ToList();
                var idParameters = string.Join(", ", productIds.Select((_, index) => "@p" + index));
                var productSql = $"SELECT Id, Name, Sku, Price, Stock FROM product WHERE Id IN ({idParameters}) FOR UPDATE";

                var products = new Dictionary<int, (string Name, string Sku, decimal Price, int Stock)>();
                await using (var productCommand = new MySqlCommand(productSql, connection, transaction))
                {
                    for (var index = 0; index < productIds.Count; index++)
                    {
                        productCommand.Parameters.AddWithValue("@p" + index, productIds[index]);
                    }

                    await using var reader = await productCommand.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        products[reader.GetInt32(0)] = (reader.GetString(1), reader.GetString(2), reader.GetDecimal(3), reader.GetInt32(4));
                    }
                }

                var order = new Order
                {
                    OrderNumber = "RN-" + DateTime.Now.ToString("yyyyMMdd") + "-" + RandomNumberGenerator.GetInt32(100000, 1000000),
                    CustomerName = details.FullName,
                    Email = details.Email,
                    Phone = phone,
                    PhoneVerified = true,
                    AddressLine1 = details.AddressLine1,
                    AddressLine2 = details.AddressLine2,
                    City = details.City,
                    State = details.State,
                    PostalCode = details.PostalCode,
                    PaymentMethod = "Cash on Delivery",
                    Status = "Pending",
                    CreatedAt = DateTime.Now
                };

                foreach (var entry in items)
                {
                    if (entry.Value <= 0)
                    {
                        continue;
                    }

                    if (!products.TryGetValue(entry.Key, out var product))
                    {
                        throw new InvalidOperationException("One of the items in your order is no longer available. Please return to your order and try again.");
                    }

                    if (product.Stock < entry.Value)
                    {
                        var available = product.Stock == 0
                            ? "is out of stock"
                            : $"has only {product.Stock} left in stock";
                        throw new InvalidOperationException($"\"{product.Name}\" {available}. Update your order and try again.");
                    }

                    var lineTotal = product.Price * entry.Value;
                    order.Items.Add(new OrderItem
                    {
                        ProductId = entry.Key,
                        ProductName = product.Name,
                        Sku = product.Sku,
                        UnitPrice = product.Price,
                        Quantity = entry.Value,
                        LineTotal = lineTotal
                    });
                    order.Subtotal += lineTotal;
                }

                if (order.Items.Count == 0)
                {
                    throw new InvalidOperationException("Your order is empty.");
                }

                order.Total = order.Subtotal;

                const string orderSql = @"
                    INSERT INTO orders
                        (OrderNumber, CustomerName, Email, Phone, PhoneVerified, AddressLine1, AddressLine2,
                         City, State, PostalCode, PaymentMethod, Subtotal, Total, Status, CreatedAt)
                    VALUES
                        (@orderNumber, @customerName, @email, @phone, @phoneVerified, @address1, @address2,
                         @city, @state, @postalCode, @paymentMethod, @subtotal, @total, @status, @createdAt);
                    SELECT LAST_INSERT_ID();";
                await using (var orderCommand = new MySqlCommand(orderSql, connection, transaction))
                {
                    orderCommand.Parameters.AddWithValue("@orderNumber", order.OrderNumber);
                    orderCommand.Parameters.AddWithValue("@customerName", order.CustomerName);
                    orderCommand.Parameters.AddWithValue("@email", order.Email);
                    orderCommand.Parameters.AddWithValue("@phone", order.Phone);
                    orderCommand.Parameters.AddWithValue("@phoneVerified", order.PhoneVerified);
                    orderCommand.Parameters.AddWithValue("@address1", order.AddressLine1);
                    orderCommand.Parameters.AddWithValue("@address2", (object?)order.AddressLine2 ?? DBNull.Value);
                    orderCommand.Parameters.AddWithValue("@city", order.City);
                    orderCommand.Parameters.AddWithValue("@state", order.State);
                    orderCommand.Parameters.AddWithValue("@postalCode", order.PostalCode);
                    orderCommand.Parameters.AddWithValue("@paymentMethod", order.PaymentMethod);
                    orderCommand.Parameters.AddWithValue("@subtotal", order.Subtotal);
                    orderCommand.Parameters.AddWithValue("@total", order.Total);
                    orderCommand.Parameters.AddWithValue("@status", order.Status);
                    orderCommand.Parameters.AddWithValue("@createdAt", order.CreatedAt);

                    order.Id = Convert.ToInt32(await orderCommand.ExecuteScalarAsync());
                }

                const string itemSql = @"
                    INSERT INTO order_item (OrderId, ProductId, ProductName, Sku, UnitPrice, Quantity, LineTotal)
                    VALUES (@orderId, @productId, @productName, @sku, @unitPrice, @quantity, @lineTotal);";
                const string stockSql = "UPDATE product SET Stock = Stock - @quantity WHERE Id = @productId";

                foreach (var item in order.Items)
                {
                    await using (var itemCommand = new MySqlCommand(itemSql, connection, transaction))
                    {
                        itemCommand.Parameters.AddWithValue("@orderId", order.Id);
                        itemCommand.Parameters.AddWithValue("@productId", (object?)item.ProductId ?? DBNull.Value);
                        itemCommand.Parameters.AddWithValue("@productName", item.ProductName);
                        itemCommand.Parameters.AddWithValue("@sku", item.Sku);
                        itemCommand.Parameters.AddWithValue("@unitPrice", item.UnitPrice);
                        itemCommand.Parameters.AddWithValue("@quantity", item.Quantity);
                        itemCommand.Parameters.AddWithValue("@lineTotal", item.LineTotal);
                        await itemCommand.ExecuteNonQueryAsync();
                    }

                    await using (var stockCommand = new MySqlCommand(stockSql, connection, transaction))
                    {
                        stockCommand.Parameters.AddWithValue("@quantity", item.Quantity);
                        stockCommand.Parameters.AddWithValue("@productId", item.ProductId);
                        await stockCommand.ExecuteNonQueryAsync();
                    }
                }

                await transaction.CommitAsync();
                return order;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Order?> GetOrderAsync(int id)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string orderSql = @"
                SELECT Id, OrderNumber, CustomerName, Email, Phone, PhoneVerified, AddressLine1, AddressLine2,
                       City, State, PostalCode, PaymentMethod, Subtotal, Total, Status, CreatedAt
                FROM orders
                WHERE Id = @id";
            Order? order = null;
            await using (var orderCommand = new MySqlCommand(orderSql, connection))
            {
                orderCommand.Parameters.AddWithValue("@id", id);
                await using var reader = await orderCommand.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    order = ReadOrder(reader);
                }
            }

            if (order == null)
            {
                return null;
            }

            const string itemSql = @"
                SELECT Id, ProductId, ProductName, Sku, UnitPrice, Quantity, LineTotal
                FROM order_item
                WHERE OrderId = @orderId
                ORDER BY Id";
            await using (var itemCommand = new MySqlCommand(itemSql, connection))
            {
                itemCommand.Parameters.AddWithValue("@orderId", id);
                await using var reader = await itemCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    order.Items.Add(ReadOrderItem(reader, 0));
                }
            }

            return order;
        }

        public async Task<List<Order>> GetOrdersAsync()
        {
            var orders = new List<Order>();
            var byId = new Dictionary<int, Order>();

            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            const string orderSql = @"
                SELECT Id, OrderNumber, CustomerName, Email, Phone, PhoneVerified, AddressLine1, AddressLine2,
                       City, State, PostalCode, PaymentMethod, Subtotal, Total, Status, CreatedAt
                FROM orders
                ORDER BY CreatedAt DESC, Id DESC";
            await using (var orderCommand = new MySqlCommand(orderSql, connection))
            {
                await using var reader = await orderCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var order = ReadOrder(reader);
                    orders.Add(order);
                    byId[order.Id] = order;
                }
            }

            const string itemSql = @"
                SELECT OrderId, Id, ProductId, ProductName, Sku, UnitPrice, Quantity, LineTotal
                FROM order_item
                ORDER BY OrderId, Id";
            await using (var itemCommand = new MySqlCommand(itemSql, connection))
            {
                await using var reader = await itemCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var orderId = reader.GetInt32(0);
                    if (byId.TryGetValue(orderId, out var order))
                    {
                        order.Items.Add(ReadOrderItem(reader, 1));
                    }
                }
            }

            return orders;
        }

        private static Order ReadOrder(MySqlDataReader reader)
        {
            return new Order
            {
                Id = reader.GetInt32(0),
                OrderNumber = reader.GetString(1),
                CustomerName = reader.GetString(2),
                Email = reader.GetString(3),
                Phone = reader.GetString(4),
                PhoneVerified = reader.GetBoolean(5),
                AddressLine1 = reader.GetString(6),
                AddressLine2 = reader.IsDBNull(7) ? null : reader.GetString(7),
                City = reader.GetString(8),
                State = reader.GetString(9),
                PostalCode = reader.GetString(10),
                PaymentMethod = reader.GetString(11),
                Subtotal = reader.GetDecimal(12),
                Total = reader.GetDecimal(13),
                Status = reader.GetString(14),
                CreatedAt = reader.GetDateTime(15)
            };
        }

        private static OrderItem ReadOrderItem(MySqlDataReader reader, int offset)
        {
            return new OrderItem
            {
                Id = reader.GetInt32(offset),
                ProductId = reader.IsDBNull(offset + 1) ? null : reader.GetInt32(offset + 1),
                ProductName = reader.GetString(offset + 2),
                Sku = reader.GetString(offset + 3),
                UnitPrice = reader.GetDecimal(offset + 4),
                Quantity = reader.GetInt32(offset + 5),
                LineTotal = reader.GetDecimal(offset + 6)
            };
        }

        private static void AddProductParameters(MySqlCommand command, Product product)
        {
            command.Parameters.AddWithValue("@categoryId", product.CategoryId);
            command.Parameters.AddWithValue("@name", product.Name);
            command.Parameters.AddWithValue("@sku", product.Sku);
            command.Parameters.AddWithValue("@price", product.Price);
            command.Parameters.AddWithValue("@description", product.Description);
            command.Parameters.AddWithValue("@stock", product.Stock);
            command.Parameters.AddWithValue("@featured", product.Featured);
        }

        private static Product ReadProduct(MySqlDataReader reader)
        {
            return new Product
            {
                Id = reader.GetInt32(0),
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                Name = reader.GetString(3),
                Sku = reader.GetString(4),
                Price = reader.GetDecimal(5),
                Description = reader.GetString(6),
                Stock = reader.GetInt32(7),
                Featured = reader.GetBoolean(8)
            };
        }
    }
}
