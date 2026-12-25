using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GitCandy.Caching;

namespace GitCandy.Data.SonnetDB;

/// <summary>
/// 通过 SonnetDB Server KV keyspace 提供 GitCandy 应用缓存。
/// </summary>
public sealed class SonnetDbApplicationCache(HttpClient httpClient, string connectionString) : IApplicationCache
{
    private const string Keyspace = "gitcandy_cache";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    private readonly Lazy<SonnetDbRemoteConnectionSettings> _connection = new(
        () => SonnetDbRemoteConnectionSettings.Parse(connectionString),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <inheritdoc />
    public bool TryGetValue<TValue>(string key, out TValue? value)
    {
        ValidateKey(key);
        using HttpResponseMessage response = Send(
            HttpMethod.Post,
            _connection.Value.BuildUri($"kv/{Keyspace}/get"),
            new { Key = key });
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(response.Content.ReadAsStream());
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("found", out JsonElement found) || !found.GetBoolean())
        {
            value = default;
            return false;
        }

        string encoded = root.GetProperty("value").GetString()
            ?? throw new InvalidDataException("SonnetDB returned a cache value without bytes.");
        byte[] bytes = Convert.FromBase64String(encoded);
        value = JsonSerializer.Deserialize<TValue>(bytes, JsonOptions);
        return true;
    }

    /// <inheritdoc />
    public void Set<TValue>(string key, TValue value, DateTimeOffset absoluteExpiration)
    {
        ValidateKey(key);
        if (absoluteExpiration <= DateTimeOffset.UtcNow)
        {
            throw new ArgumentOutOfRangeException(nameof(absoluteExpiration));
        }

        SendSet(key, value, absoluteExpiration.ToUniversalTime());
    }

    /// <inheritdoc />
    public void Set<TValue>(string key, TValue value, TimeSpan absoluteExpirationRelativeToNow)
    {
        if (absoluteExpirationRelativeToNow <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(absoluteExpirationRelativeToNow));
        }

        Set(key, value, DateTimeOffset.UtcNow.Add(absoluteExpirationRelativeToNow));
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        ValidateKey(key);
        using HttpResponseMessage response = Send(
            HttpMethod.Post,
            _connection.Value.BuildUri($"kv/{Keyspace}/remove"),
            new { Key = key });
        response.EnsureSuccessStatusCode();
    }

    private void SendSet<TValue>(string key, TValue value, DateTimeOffset expiresAtUtc)
    {
        byte[] serialized = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
        using HttpResponseMessage response = Send(
            HttpMethod.Post,
            _connection.Value.BuildUri($"kv/{Keyspace}/set"),
            new
            {
                Key = key,
                Value = serialized,
                ExpiresAtUtc = expiresAtUtc
            });
        response.EnsureSuccessStatusCode();
    }

    private HttpResponseMessage Send(HttpMethod method, Uri uri, object payload)
    {
        using var request = new HttpRequestMessage(method, uri)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload, JsonOptions),
                Encoding.UTF8,
                "application/json")
        };
        if (!string.IsNullOrWhiteSpace(_connection.Value.AuthorizationToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _connection.Value.AuthorizationToken);
        }

        return _httpClient.Send(request, HttpCompletionOption.ResponseHeadersRead);
    }

    private static void ValidateKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
    }
}
