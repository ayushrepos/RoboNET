using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RoboNET.Models;
using RoboNET.Models;

namespace RoboNET.Controllers
{
    public class CategoryController : Controller
    {
        private readonly string _connectionString;

        public CategoryController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<IActionResult> Index()
        {
            var categories = new List<Category>();

            using (var connection = new MySqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                string sql = "SELECT Id, Name FROM Category";

                using (var command = new MySqlCommand(sql, connection))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        categories.Add(new Category
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1)
                        });
                    }
                }
            }

            return View(categories);
        }
    }
}
