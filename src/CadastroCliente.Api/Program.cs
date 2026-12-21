using CadastroCliente.Api.Configuration;
using CadastroCliente.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// As credenciais do PostgreSQL vêm do .env da raiz, o mesmo arquivo lido pelo docker-compose.yml.
// As variáveis de ambiente são acrescentadas depois para continuarem tendo precedência sobre ele.
builder.Configuration.AddRepositoryDotEnvFile();
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Abstração de tempo usada pela auditoria do agregado Customer (Princípio VII, FR-010).
builder.Services.AddSingleton(TimeProvider.System);

// Cliente HTTP nomeado do ViaCEP — única fonte externa da feature (FR-032a, FR-038). Aqui ficam
// apenas o endereço base e o timeout de 5s que definem a indisponibilidade do serviço; a ligação
// deste cliente ao tipo ViaCepClient pertence à camada de infraestrutura, que é quem o declara.
builder.Services.AddHttpClient(DependencyInjection.ViaCepHttpClientName, client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ViaCep:BaseAddress"] ?? "https://viacep.com.br/ws/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
