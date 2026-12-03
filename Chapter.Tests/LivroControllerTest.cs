using Chapter.WebApi.Contexts;
using Chapter.WebApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Chapter.WebApi.Tests
{
    public class LivrosControllerTests
    {
        private readonly HttpClient _client;

        public LivrosControllerTests()
        {
            var dbName = "ChapterTestDb_" + System.Guid.NewGuid();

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

                    db.Livros.AddRange(
                        new Livro { Id = 1, Titulo = "Clean Code", QuantidadePaginas = 464, Disponivel = true },
                        new Livro { Id = 2, Titulo = "Domain-Driven Design", QuantidadePaginas = 560, Disponivel = true }
                    );

                    db.SaveChanges();
                })
            );

            _client = server.CreateClient();
        }

        [Fact]
        public async Task ListarLivros_DeveRetornarStatusOkEListaDeLivros()
        {
            // Act
            var response = await _client.GetAsync("/api/livros");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var livros = JsonConvert.DeserializeObject<List<Livro>>(json);
            Assert.NotNull(livros);
            Assert.True(livros.Count >= 2);
        }

        [Fact]
        public async Task BuscarPorId_ComIdExistente_DeveRetornarLivro()
        {
            // Act
            var response = await _client.GetAsync("/api/livros/1");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var livro = JsonConvert.DeserializeObject<Livro>(json);
            Assert.Equal("Clean Code", livro.Titulo);
        }

        [Fact]
        public async Task BuscarPorId_ComIdInexistente_DeveRetornarNotFound()
        {
            // Act
            var response = await _client.GetAsync("/api/livros/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task CadastrarLivro_DeveRetornarStatusCreated()
        {
            // Arrange
            var novoLivro = new Livro
            {
                Titulo = "Arquitetura Limpa",
                QuantidadePaginas = 432,
                Disponivel = true
            };
            var content = new StringContent(JsonConvert.SerializeObject(novoLivro), Encoding.UTF8, "application/json");

            // Act
            var response = await _client.PostAsync("/api/livros", content);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        [Fact]
        public async Task DeletarLivro_SemToken_DeveRetornarUnauthorized()
        {
            // Act
            var response = await _client.DeleteAsync("/api/livros/1");

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task DeletarLivro_ComTokenValido_DeveRetornarNoContent()
        {
            // Arrange - Realiza login para obter o token JWT
            var login = new Usuario { Email = "admin@email.com", Senha = "123" };
            var loginContent = new StringContent(JsonConvert.SerializeObject(login), Encoding.UTF8, "application/json");
            var loginResponse = await _client.PostAsync("/api/login", loginContent);
            var loginJson = await loginResponse.Content.ReadAsStringAsync();
            dynamic tokenObj = JsonConvert.DeserializeObject(loginJson);
            string token = tokenObj.token;

            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.DeleteAsync("/api/livros/1");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
    }
}
