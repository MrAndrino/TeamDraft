using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TeamDraft.Api.Services.Interfaces;

namespace TeamDraft.Api.Services;

/// <summary>
/// Guarda fotos como imágenes WebP en Cloudinary para que sobrevivan a reinicios
/// del contenedor. Las claves solo viven en variables de entorno del servidor.
/// </summary>
public sealed class CloudinaryPhotoService : IPhotoService
{
    private readonly HttpClient _client;
    private readonly ILogger<CloudinaryPhotoService> _logger;
    private readonly string _cloudName;
    private readonly string _apiKey;
    private readonly string _apiSecret;

    public CloudinaryPhotoService(
        HttpClient client,
        IConfiguration configuration,
        ILogger<CloudinaryPhotoService> logger)
    {
        _client = client;
        _client.Timeout = TimeSpan.FromSeconds(45);
        _logger = logger;
        _cloudName = configuration["Cloudinary:CloudName"] ?? string.Empty;
        _apiKey = configuration["Cloudinary:ApiKey"] ?? string.Empty;
        _apiSecret = configuration["Cloudinary:ApiSecret"] ?? string.Empty;

        if (string.IsNullOrWhiteSpace(_cloudName) ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            string.IsNullOrWhiteSpace(_apiSecret))
        {
            throw new InvalidOperationException(
                "En producción son necesarias Cloudinary:CloudName, Cloudinary:ApiKey y Cloudinary:ApiSecret.");
        }
    }

    public async Task<string> SavePhotoAsync(IFormFile photo)
    {
        await PhotoFileValidator.ValidateAsync(photo);

        // Cloudinary realiza el recorte y la conversión, evitando decodificar
        // la foto dentro del contenedor pequeño de Render.
        // La transformación es "incoming": el original almacenado será 600x600 WebP.
        const string incomingTransformation = "c_fill,g_center,h_600,q_78,w_600";
        const string storedFormat = "webp";

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var publicId = $"teamdraft/{Guid.NewGuid():N}";
        // Parámetros de la firma ordenados alfabéticamente, como exige Cloudinary.
        var parameters = $"format={storedFormat}&public_id={publicId}&timestamp={timestamp}&transformation={incomingTransformation}";

        using var form = new MultipartFormDataContent();
        await using var input = photo.OpenReadStream();
        var imagePart = new StreamContent(input);
        imagePart.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(photo.ContentType);
        form.Add(imagePart, "file", "profile" + Path.GetExtension(photo.FileName).ToLowerInvariant());
        form.Add(new StringContent(publicId), "public_id");
        form.Add(new StringContent(timestamp), "timestamp");
        form.Add(new StringContent(incomingTransformation), "transformation");
        form.Add(new StringContent(storedFormat), "format");
        form.Add(new StringContent(_apiKey), "api_key");
        form.Add(new StringContent(Sign(parameters)), "signature");

        using var response = await _client.PostAsync(
            $"https://api.cloudinary.com/v1_1/{Uri.EscapeDataString(_cloudName)}/image/upload", form);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Falló la subida de foto a Cloudinary (HTTP {StatusCode}).", (int)response.StatusCode);
            throw new InvalidOperationException("No se pudo guardar la foto. Inténtalo de nuevo.");
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var photoUrl = document.RootElement.GetProperty("secure_url").GetString();
        if (string.IsNullOrWhiteSpace(photoUrl) ||
            !Uri.TryCreate(photoUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.Host != "res.cloudinary.com" ||
            !uri.AbsolutePath.StartsWith($"/{_cloudName}/image/upload/", StringComparison.Ordinal) ||
            !Regex.IsMatch(uri.AbsolutePath, @"/teamdraft/[a-f0-9]{32}\.webp$", RegexOptions.CultureInvariant))
        {
            throw new InvalidOperationException("Cloudinary devolvió una dirección de foto no válida.");
        }

        return photoUrl;
    }

    public async Task DeletePhotoAsync(string photoPath)
    {
        // Nunca borramos imágenes ajenas, URLs arbitrarias ni imágenes por defecto.
        if (!Uri.TryCreate(photoPath, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.Host != "res.cloudinary.com" ||
            !uri.AbsolutePath.StartsWith($"/{_cloudName}/image/upload/", StringComparison.Ordinal))
        {
            return;
        }

        var match = Regex.Match(uri.AbsolutePath, @"/teamdraft/(?<id>[a-f0-9]{32})\.webp$", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return;
        }

        var publicId = $"teamdraft/{match.Groups["id"].Value}";
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var parameters = $"invalidate=true&public_id={publicId}&timestamp={timestamp}";
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["public_id"] = publicId,
            ["timestamp"] = timestamp,
            ["invalidate"] = "true",
            ["api_key"] = _apiKey,
            ["signature"] = Sign(parameters)
        });

        try
        {
            using var response = await _client.PostAsync(
                $"https://api.cloudinary.com/v1_1/{Uri.EscapeDataString(_cloudName)}/image/destroy", form);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Cloudinary no pudo eliminar una foto (HTTP {StatusCode}).", (int)response.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "No se pudo eliminar una foto en Cloudinary.");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Tiempo de espera agotado al eliminar una foto en Cloudinary.");
        }
    }

    private string Sign(string parameters)
    {
        var bytes = SHA1.HashData(Encoding.UTF8.GetBytes(parameters + _apiSecret));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
