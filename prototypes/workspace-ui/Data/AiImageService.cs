// PROTOTYPE — wegwerpcode. AI-schets per shot via een OpenAI-compatibele images-API.
// Geen sleutel ingesteld = knop staat uit. Sinds het prototype volledig in de browser draait (GitHub Pages) is er
// geen veilige plek voor een sleutel, dus staat AI uit (Program.cs geeft lege opties). De code blijft staan voor
// wanneer er weer een server of proxy is; zie NOTES.md.
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Storysoft.Prototype.WorkspaceUi.Data;

public sealed class AiImageOptions
{
    /// <summary>Basis-URL. Leeg = https://api.openai.com/v1. Bij Azure: https://&lt;naam&gt;.openai.azure.com</summary>
    public string? Endpoint { get; set; }
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "gpt-image-1";
    /// <summary>Alleen Azure: naam van de deployment. Gezet = Azure-modus.</summary>
    public string? Deployment { get; set; }
    public string ApiVersion { get; set; } = "2025-04-01-preview";
    /// <summary>Leeg = "low" voor gpt-image-modellen (snel en goedkoop, prima voor schetsen).</summary>
    public string? Quality { get; set; }
}

public sealed class AiImageService(HttpClient http, IOptions<AiImageOptions> options)
{
    private readonly AiImageOptions o = options.Value;

    private bool IsAzure => !string.IsNullOrWhiteSpace(o.Deployment);

    public bool IsConfigured => !string.IsNullOrWhiteSpace(o.ApiKey) && (!IsAzure || !string.IsNullOrWhiteSpace(o.Endpoint));

    public string Describe => !IsConfigured ? "" : IsAzure ? $"Azure · {o.Deployment}" : o.Model;

    public async Task<Media> GenerateAsync(Frame frame, bool vertical, CancellationToken ct = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("Geen AI-verbinding ingesteld.");

        var isGptImage = o.Model.StartsWith("gpt-image", StringComparison.OrdinalIgnoreCase);
        var size = isGptImage ? (vertical ? "1024x1536" : "1536x1024") : (vertical ? "1024x1792" : "1792x1024");
        var body = new Dictionary<string, object?>
        {
            ["prompt"] = ShotCatalog.AiPrompt(frame, vertical),
            ["size"] = size,
            ["n"] = 1,
        };
        if (!IsAzure) body["model"] = o.Model;
        var quality = o.Quality ?? (isGptImage ? "low" : null);
        if (quality is not null) body["quality"] = quality;

        var url = IsAzure
            ? $"{o.Endpoint!.TrimEnd('/')}/openai/deployments/{o.Deployment}/images/generations?api-version={o.ApiVersion}"
            : $"{(string.IsNullOrWhiteSpace(o.Endpoint) ? "https://api.openai.com/v1" : o.Endpoint.TrimEnd('/'))}/images/generations";

        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        if (IsAzure) req.Headers.Add("api-key", o.ApiKey);
        else req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", o.ApiKey);

        using var res = await http.SendAsync(req, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException(ErrorFrom(json) ?? $"HTTP {(int)res.StatusCode}");

        using var doc = JsonDocument.Parse(json);
        var item = doc.RootElement.GetProperty("data")[0];
        byte[] bytes;
        if (item.TryGetProperty("b64_json", out var b64) && b64.ValueKind == JsonValueKind.String)
            bytes = Convert.FromBase64String(b64.GetString()!);
        else if (item.TryGetProperty("url", out var link) && link.ValueKind == JsonValueKind.String)
            bytes = await http.GetByteArrayAsync(link.GetString(), ct);
        else
            throw new InvalidOperationException("Geen afbeelding in het antwoord.");

        return new Media { Kind = MediaKind.Ai, Src = "data:image/png;base64," + Convert.ToBase64String(bytes) };
    }

    private static string? ErrorFrom(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m) ? m.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
