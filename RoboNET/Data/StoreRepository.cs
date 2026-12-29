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
            SELECT p.Id, p.CategoryId, c.Name AS CategoryName, p.Name, p.Sku, p.Price, p.Description, p.Stock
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

            var sql = ProductSelect + "WHERE p.Featured = 1 ORDER BY p.Id LIMIT @count";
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
                Stock = reader.GetInt32(7)
            };
        }
    }
}
