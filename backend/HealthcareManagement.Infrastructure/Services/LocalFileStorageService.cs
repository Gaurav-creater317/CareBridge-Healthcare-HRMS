using HealthcareManagement.Application.DTOs.PreAuthorization;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace HealthcareManagement.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _storageFolder;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configuredPath = configuration["FileUploadSettings:StoragePath"];
        _storageFolder = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads")
            : Path.GetFullPath(configuredPath);

        Directory.CreateDirectory(_storageFolder);
    }

    public async Task<string> SaveFileAsync(UploadedFileDto file, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName);
        var safeFileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_storageFolder, safeFileName);

        await using var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        if (file.Content.CanSeek)
        {
            file.Content.Position = 0;
        }
        await file.Content.CopyToAsync(destination, cancellationToken);

        return safeFileName;
    }

    public Task<Stream> OpenReadAsync(string storedFileName, CancellationToken cancellationToken = default)
    {
        // Guard against directory traversal by allowing only the base filename.
        var fileNameOnly = Path.GetFileName(storedFileName);
        var fullPath = Path.Combine(_storageFolder, fileNameOnly);

        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("Stored document file could not be located.");
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }
}
