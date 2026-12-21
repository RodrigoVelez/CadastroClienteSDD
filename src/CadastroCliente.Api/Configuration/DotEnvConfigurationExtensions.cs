namespace CadastroCliente.Api.Configuration;

/// <summary>
/// Leitura do arquivo <c>.env</c> da raiz do repositório como fonte de configuração.
/// </summary>
/// <remarks>
/// O <c>.env</c> é a única fonte das credenciais do PostgreSQL de desenvolvimento e já é
/// consumido pelo <c>docker-compose.yml</c> da raiz. Carregá-lo aqui evita duplicar essas
/// credenciais em <c>appsettings</c> (que vai para o Git) e dispensa exportar as variáveis à
/// mão antes de cada execução. Variáveis de ambiente reais têm precedência sobre o arquivo.
/// </remarks>
internal static class DotEnvConfigurationExtensions
{
    /// <summary>
    /// Acrescenta as variáveis do arquivo <c>.env</c> encontrado na raiz do repositório.
    /// Quando o arquivo não existe, a configuração segue inalterada.
    /// </summary>
    public static IConfigurationBuilder AddRepositoryDotEnvFile(this IConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var path = FindDotEnvFile(AppContext.BaseDirectory);
        if (path is null)
        {
            return builder;
        }

        return builder.AddInMemoryCollection(ParseDotEnvFile(path));
    }

    /// <summary>Procura o <c>.env</c> no diretório informado e nos diretórios acima dele.</summary>
    private static string? FindDotEnvFile(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Converte as linhas <c>CHAVE=valor</c> do arquivo em pares de configuração, ignorando
    /// linhas em branco e comentários.
    /// </summary>
    private static IEnumerable<KeyValuePair<string, string?>> ParseDotEnvFile(string path)
    {
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            yield return new KeyValuePair<string, string?>(key, value);
        }
    }
}
