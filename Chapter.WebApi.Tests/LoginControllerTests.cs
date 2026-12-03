using Chapter.WebApi.Contexts;
using Chapter.WebApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Chapter.WebApi.Tests
{
    public class LoginControllerTests
    {
        private readonly HttpClient _client;

        public LoginControllerTests()
        {
            var dbName = "ChapterLoginTestDb_" + System.Guid.NewGuid();

            var server = new TestServer(
                new WebHostBuilder()
                .UseEnvironment("Development")
                .UseStartup<Startup>()
                .ConfigureTestServices(services =>
                {
                    services.RemoveAll(typeof(DbContextOptions<ChapterContext>));
                    services.RemoveAll(typeof(ChapterContext));

                    services.AddDbContext<ChapterContext>(options =>
                        options.UseInMemoryDatabase(dbName));

                    var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ChapterContext>();

                    db.Usuarios.Add(new Usuario
                    {
                        Id = 1,
                        Email = "admin@email.com",
                        Senha = "123"
                    });

                    db.SaveChanges();
                })
            );

            _client = server.CreateClient();
        }

        [Fact]
        public async Task Login_ComCredenciaisValidas_DeveRetornarOkComToken()
        {
            // Arrange
            var usuario = new Usuario { Email = "admin@email.com", Senha = "123" };
            var content = new StringContent(JsonConvert.SerializeObject(usuario), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/login", content);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("token", responseBody);
        }

        [Fact]
        public async Task Login_ComCredenciaisInvalidas_DeveRetornarNotFound()
        {
            // Arrange
            var usuario = new Usuario { Email = "errado@email.com", Senha = "000" };
            var content = new StringContent(JsonConvert.SerializeObject(usuario), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/login", content);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
