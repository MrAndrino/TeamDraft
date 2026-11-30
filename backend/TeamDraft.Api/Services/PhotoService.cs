using TeamDraft.Api.Services.Interfaces;

namespace TeamDraft.Api.Services;

/// <summary>
/// Almacenamiento local SOLO para desarrollo. Conserva el formato original
/// (sin recorte); en producción, Cloudinary realiza las transformaciones.
/// </summary>
public class PhotoService : IPhotoService
{
    private readonly IWebHostEnvironment _environment;

    public PhotoService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SavePhotoAsync(IFormFile photo)
    {
        await PhotoFileValidator.ValidateAsync(photo);

        var uploadsFolder = Path.Combine(GetWebRootPath(), "uploads", "photos");
        Directory.CreateDirectory(uploadsFolder);

        // El nombre se genera en el servidor, nunca se utiliza el nombre original.
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}";
        var filePath = Path.Combine(uploadsFolder, fileName);
        try
        {
            await using var stream = photo.OpenReadStream();
            await using var destination = new FileStream(
                filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 81920, useAsync: true);
            await stream.CopyToAsync(destination);
        }
        catch
        {
            if (File.Exists(filePath)) File.Delete(filePath);
            throw;
        }

        return $"/uploads/photos/{fileName}";
    }

    public Task DeletePhotoAsync(string photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || photoPath == "/images/default-profile.png")
            return Task.CompletedTask;

        // Aceptamos únicamente las fotos locales que esta aplicación genera.
        // Se conservan también las fotos .webp de versiones anteriores.
        var fileName = Path.GetFileName(photoPath);
        var match = System.Text.RegularExpressions.Regex.Match(
            fileName, @"^[a-f0-9]{32}\.(jpg|jpeg|png|webp)$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!photoPath.StartsWith("/uploads/photos/", StringComparison.Ordinal)
            || !match.Success)
            return Task.CompletedTask;

        var filePath = Path.Combine(GetWebRootPath(), "uploads", "photos", fileName);
        if (File.Exists(filePath)) File.Delete(filePath);
        return Task.CompletedTask;
    }

    private string GetWebRootPath() =>
        !string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? _environment.WebRootPath
            : Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
}
