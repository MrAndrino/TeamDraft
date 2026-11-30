using Microsoft.AspNetCore.Http;

namespace TeamDraft.Api.Services;

/// <summary>
/// Comprobación rápida sin decodificar imágenes en la API.
/// Cloudinary realiza la validación completa al procesar la imagen.
/// </summary>
internal static class PhotoFileValidator
{
    private const long MaxPhotoBytes = 10 * 1024 * 1024;

    public static async Task ValidateAsync(IFormFile photo)
    {
        if (photo is null || photo.Length == 0 || photo.Length > MaxPhotoBytes)
        {
            throw new InvalidOperationException("Se requiere una fotografía de hasta 10 MB.");
        }

        string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        string contentType = photo.ContentType.ToLowerInvariant();

        bool expectedType = ((extension is ".jpg" or ".jpeg") && contentType == "image/jpeg")
            || (extension == ".png" && contentType == "image/png")
            || (extension == ".webp" && contentType == "image/webp");

        if (!expectedType)
        {
            throw new InvalidOperationException("La fotografía debe ser JPG, PNG o WebP.");
        }

        await using var stream = photo.OpenReadStream();
        var header = new byte[12];
        var totalRead = 0;
        while (totalRead < header.Length)
        {
            var bytesRead = await stream.ReadAsync(header.AsMemory(totalRead));
            if (bytesRead == 0) break;
            totalRead += bytesRead;
        }

        bool validSignature = extension switch
        {
            ".jpg" or ".jpeg" => totalRead >= 3
                && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => totalRead >= 8
                && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => totalRead >= 12
                && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };

        if (!validSignature)
        {
            throw new InvalidOperationException("El archivo no tiene una firma válida de imagen.");
        }
    }
}
