namespace Eindproject.Services;

public record StoredImageResult(
    string Id,
    string Url,
    string ThumbnailUrl,
    long OriginalSize,
    long CompressedSize,
    long ThumbnailSize,
    int Width,
    int Height,
    int ThumbnailWidth,
    int ThumbnailHeight,
    string Format
);

public class ImageValidationException(string message) : Exception(message);

public interface IImageStorageService
{
    Task<StoredImageResult> SaveImageAsync(
        Stream stream,
        string originalFileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<StoredImageResult> SaveDataUrlAsync(
        string dataUrl,
        CancellationToken cancellationToken = default);

    string? GetImageFilePath(string fileName);

    string GetThumbnailUrl(string imageUrl);

    bool DeleteImageByUrl(string imageUrl);
}
