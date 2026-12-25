namespace GitCandy.Data.SonnetDB;

/// <summary>
/// 解析 GitCandy 使用的 SonnetDB Server 连接串。
/// </summary>
public sealed record SonnetDbRemoteConnectionSettings(
    Uri BaseUri,
    string DatabaseName,
    string? Token)
{
    /// <summary>
    /// 从 SonnetDB ADO.NET 连接串读取远程服务地址、数据库名和令牌。
    /// </summary>
    /// <param name="connectionString">连接串。</param>
    /// <returns>远程连接设置。</returns>
    public static SonnetDbRemoteConnectionSettings Parse(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string part in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = part.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            values[part[..separator].Trim()] = part[(separator + 1)..].Trim();
        }

        if (!values.TryGetValue("Data Source", out string? dataSource)
            || !Uri.TryCreate(dataSource, UriKind.Absolute, out Uri? sourceUri)
            || (!string.Equals(sourceUri.Scheme, "sonnetdb+http", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(sourceUri.Scheme, "sonnetdb+https", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "GitCandy requires a remote SonnetDB connection string using sonnetdb+http:// or sonnetdb+https://.");
        }

        string scheme = sourceUri.Scheme.EndsWith("https", StringComparison.OrdinalIgnoreCase)
            ? Uri.UriSchemeHttps
            : Uri.UriSchemeHttp;
        var baseUri = new UriBuilder(sourceUri)
        {
            Scheme = scheme,
            Path = "/",
            Query = string.Empty,
            Fragment = string.Empty
        }.Uri;

        string databaseName = values.TryGetValue("Database", out string? configuredDatabase)
            && !string.IsNullOrWhiteSpace(configuredDatabase)
            ? configuredDatabase
            : sourceUri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()
                ?? throw new InvalidOperationException(
                    "The remote SonnetDB connection string must include a database name.");

        string? token = values.TryGetValue("Token", out string? configuredToken)
            && !string.IsNullOrWhiteSpace(configuredToken)
            ? configuredToken
            : null;

        return new SonnetDbRemoteConnectionSettings(
            baseUri,
            Uri.UnescapeDataString(databaseName),
            token);
    }

    /// <summary>
    /// 生成 SonnetDB Server 的 HTTP API 地址。
    /// </summary>
    /// <param name="relativePath">以斜杠开头或不带斜杠的相对路径。</param>
    /// <returns>绝对 URI。</returns>
    public Uri BuildUri(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        string path = relativePath.TrimStart('/');
        string encodedDatabase = Uri.EscapeDataString(DatabaseName);
        return new Uri(BaseUri, $"v1/db/{encodedDatabase}/{path}");
    }

    /// <summary>
    /// 获取鉴权令牌的 Bearer 值。令牌本身不会写入日志或异常消息。
    /// </summary>
    public string? AuthorizationToken => Token;
}
