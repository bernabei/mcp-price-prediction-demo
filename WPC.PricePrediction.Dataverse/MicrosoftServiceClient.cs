using Microsoft.Identity.Client;
using System.Net.Http.Headers;
using System.Text.Json;

public class MicrosoftServiceClient
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _tenantId;
    private readonly string _scope;
    private readonly HttpClient _httpClient;

    public MicrosoftServiceClient(string clientId, string clientSecret, string tenantId, string scope)
    {
        _clientId = clientId;
        _clientSecret = clientSecret;
        _tenantId = tenantId;
        _scope = scope;
        _httpClient = new HttpClient();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var app = ConfidentialClientApplicationBuilder
            .Create(_clientId)
            .WithClientSecret(_clientSecret)
            .WithAuthority(new Uri($"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/token"))
            .Build();

        var scopes = new[] { $"{_scope}/.default" };
        var result = await app.AcquireTokenForClient(scopes).ExecuteAsync();

        return result.AccessToken;
    }

    private async Task EnsureAuthenticatedAsync(CancellationToken cancellationToken)
    {
        var token = await GetAccessTokenAsync();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Esegue una richiesta GET autenticata
    /// </summary>
    public async Task<string> GetAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        await EnsureAuthenticatedAsync(cancellationToken);

        var response = await _httpClient.GetAsync(_scope + endpoint, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Esegue una richiesta GET e deserializza il risultato
    /// </summary>
    public async Task<T?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        var content = await GetAsync(endpoint, cancellationToken);
        return JsonSerializer.Deserialize<T>(content);
    }

    /// <summary>
    /// Esegue una richiesta POST autenticata
    /// </summary>
    public async Task<string> PostAsync(string endpoint, HttpContent content, CancellationToken cancellationToken = default)
    {
        await EnsureAuthenticatedAsync(cancellationToken);

        var response = await _httpClient.PostAsync(_scope + endpoint, content, cancellationToken);
        response.EnsureSuccessStatusCode();

        return response.Headers.FirstOrDefault(h => h.Key == "Location").Value.FirstOrDefault();//await response.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Esegue una richiesta POST e deserializza il risultato
    /// </summary>
    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
    {
        var jsonContent = JsonSerializer.Serialize(request);
        var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

        var responseContent = await PostAsync(endpoint, content, cancellationToken);

        return await GetAsync<TResponse>(new Uri(responseContent).PathAndQuery);
    }
}