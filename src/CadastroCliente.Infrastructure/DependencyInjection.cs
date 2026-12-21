using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CadastroCliente.Infrastructure;

/// <summary>
/// Registro dos serviços da camada de infraestrutura no contêiner de injeção de dependência.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Nome da connection string do PostgreSQL em <c>appsettings.json</c>.</summary>
    public const string PostgresConnectionStringName = "CadastroCliente";

    /// <summary>
    /// Nome do <see cref="HttpClient"/> do ViaCEP, única integração externa da feature (FR-032a).
    /// </summary>
    public const string ViaCepHttpClientName = "viacep";

    /// <summary>
    /// Registra os serviços de infraestrutura (persistência e integrações externas).
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // A connection string é resolvida já no registro para que uma configuração ausente ou
        // incompleta falhe na inicialização da aplicação, e não na primeira consulta ao banco.
        _ = BuildPostgresConnectionString(configuration);

        return services;
    }

    /// <summary>
    /// Monta a connection string do PostgreSQL a partir de <c>appsettings.json</c>, sobrepondo
    /// porta, banco, usuário e senha com as variáveis <c>POSTGRES_*</c> definidas no <c>.env</c>
    /// da raiz do repositório — as mesmas consumidas pelo <c>docker-compose.yml</c>, de modo que
    /// aplicação e container apontem sempre para o mesmo banco (<c>localhost:5433</c> por padrão).
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Quando a connection string não está configurada ou está incompleta.
    /// </exception>
    public static string BuildPostgresConnectionString(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var configured = configuration.GetConnectionString(PostgresConnectionStringName);
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                $"A connection string '{PostgresConnectionStringName}' não está configurada.");
        }

        var builder = new NpgsqlConnectionStringBuilder(configured);

        if (int.TryParse(configuration["POSTGRES_PORT"], out var port))
        {
            builder.Port = port;
        }

        builder.Database = Override(builder.Database, configuration["POSTGRES_DB"]);
        builder.Username = Override(builder.Username, configuration["POSTGRES_USER"]);
        builder.Password = Override(builder.Password, configuration["POSTGRES_PASSWORD"]);

        if (string.IsNullOrWhiteSpace(builder.Host)
            || string.IsNullOrWhiteSpace(builder.Database)
            || string.IsNullOrWhiteSpace(builder.Username)
            || string.IsNullOrWhiteSpace(builder.Password))
        {
            throw new InvalidOperationException(
                "A configuração do PostgreSQL está incompleta: defina POSTGRES_DB, POSTGRES_USER, "
                + "POSTGRES_PASSWORD e POSTGRES_PORT no arquivo .env da raiz (ou como variáveis de "
                + "ambiente), conforme o .env.example.");
        }

        return builder.ConnectionString;
    }

    /// <summary>Devolve o valor do ambiente quando informado; caso contrário, mantém o atual.</summary>
    private static string? Override(string? current, string? fromEnvironment) =>
        string.IsNullOrWhiteSpace(fromEnvironment) ? current : fromEnvironment;
}
