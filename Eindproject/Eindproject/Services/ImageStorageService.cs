using System.Text.RegularExpressions;
using SkiaSharp;

namespace Eindproject.Services;

public partial class ImageStorageService : IImageStorageService
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
    public const int MaxDimensionPixels = 10_000;
    public const long MaxTotalPixels = 40_000_000;
    public const int MainMaxWidth = 1200;
    public const int MainMaxHeight = 1200;
    public const int ThumbnailWidth = 400;
    public const int ThumbnailHeight = 300;
    public const string UploadUrlPrefix = "/api/images/uploads/";

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".gif"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/pjpeg",
        "image/png",
        "image/webp",
        "image/gif"
    };

    private static readonly HashSet<SKEncodedImageFormat> AllowedEncodedFormats =
    [
        SKEncodedImageFormat.Jpeg,
        SKEncodedImageFormat.Png,
        SKEncodedImageFormat.Webp,
        SKEncodedImageFormat.Gif
    ];

    private static readonly Dictionary<string, string> DataUrlMimeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif"
    };

    private readonly string _storageRoot;

    public ImageStorageService(IHostEnvironment environment, IConfiguration configuration)
        : this(ResolveStorageRoot(environment.ContentRootPath, configuration["Media:StoragePath"]))
    {
    }

    public ImageStorageService(string storageRoot)
    {
        _storageRoot = Path.GetFullPath(storageRoot);
        Directory.CreateDirectory(_storageRoot);
    }

    private static string ResolveStorageRoot(string contentRootPath, string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(contentRootPath, configuredPath);
        }

        return Path.Combine(contentRootPath, "App_Data", "uploads");
    }

    public async Task<StoredImageResult> SaveImageAsync(
        Stream stream,
        string originalFileName,
        string? contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (length <= 0)
        {
            throw new ImageValidationException("Uploaded file is empty.");
        }

        if (length > MaxFileSizeBytes)
        {
            throw new ImageValidationException(
                $"File exceeds the maximum allowed size of {MaxFileSizeBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(originalFileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            throw new ImageValidationException(
                "Unsupported file extension. Only JPG, PNG, WebP, and GIF images are allowed.");
        }

        if (!string.IsNullOrWhiteSpace(contentType) && !AllowedContentTypes.Contains(contentType))
        {
            throw new ImageValidationException(
                "Unsupported content type. Only standard raster images are allowed.");
        }

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0 || buffer.Length > MaxFileSizeBytes)
        {
            throw new ImageValidationException("Uploaded image stream size is invalid.");
        }

        buffer.Position = 0;

        using var codec = SKCodec.Create(buffer);
        if (codec is null || !AllowedEncodedFormats.Contains(codec.EncodedFormat))
        {
            throw new ImageValidationException("The uploaded file is not a valid or supported image.");
        }

        if (codec.Info.Width <= 0 || codec.Info.Height <= 0)
        {
            throw new ImageValidationException("Unable to determine valid image dimensions.");
        }

        if (codec.Info.Width > MaxDimensionPixels ||
            codec.Info.Height > MaxDimensionPixels ||
            (long)codec.Info.Width * codec.Info.Height > MaxTotalPixels)
        {
            throw new ImageValidationException("Image dimensions exceed maximum allowed limits.");
        }

        using var decoded = SKBitmap.Decode(codec);
        if (decoded is null || decoded.Width <= 0 || decoded.Height <= 0)
        {
            throw new ImageValidationException("The uploaded file is corrupted or cannot be decoded as an image.");
        }

        using var orientedBitmap = ApplyOrientation(decoded, codec.EncodedOrigin);
        using var sourceImage = SKImage.FromBitmap(orientedBitmap);

        var (mainW, mainH) = CalculateFitDimensions(
            orientedBitmap.Width,
            orientedBitmap.Height,
            MainMaxWidth,
            MainMaxHeight);

        var imageId = Guid.NewGuid().ToString("N");
        var mainFileName = $"{imageId}.webp";
        var thumbFileName = $"{imageId}_thumb.webp";

        var mainFilePath = Path.Combine(_storageRoot, mainFileName);
        var thumbFilePath = Path.Combine(_storageRoot, thumbFileName);

        // Encoding newly rendered surfaces to WebP strips EXIF/GPS/camera metadata automatically
        try
        {
            using var mainData = RenderFitWebp(sourceImage, mainW, mainH, quality: 80);
            await WriteDataAsync(mainFilePath, mainData, cancellationToken);

            using var thumbData = RenderCroppedWebp(sourceImage, ThumbnailWidth, ThumbnailHeight, quality: 72);
            await WriteDataAsync(thumbFilePath, thumbData, cancellationToken);
        }
        catch
        {
            SafeDeleteFile(mainFilePath);
            SafeDeleteFile(thumbFilePath);
            throw;
        }

        var compressedBytes = new FileInfo(mainFilePath).Length;
        var thumbnailBytes = new FileInfo(thumbFilePath).Length;

        return new StoredImageResult(
            Id: imageId,
            Url: $"{UploadUrlPrefix}{mainFileName}",
            ThumbnailUrl: $"{UploadUrlPrefix}{thumbFileName}",
            OriginalSize: buffer.Length,
            CompressedSize: compressedBytes,
            ThumbnailSize: thumbnailBytes,
            Width: mainW,
            Height: mainH,
            ThumbnailWidth: ThumbnailWidth,
            ThumbnailHeight: ThumbnailHeight,
            Format: "webp");
    }

    public async Task<StoredImageResult> SaveDataUrlAsync(
        string dataUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dataUrl))
        {
            throw new ImageValidationException("Image data URL is empty.");
        }

        var match = DataUrlPattern().Match(dataUrl);
        if (!match.Success)
        {
            throw new ImageValidationException("Invalid image data URL format.");
        }

        var mimeType = match.Groups["mime"].Value;
        var base64Data = match.Groups["data"].Value;

        if (!DataUrlMimeExtensions.TryGetValue(mimeType, out var extension))
        {
            throw new ImageValidationException($"Unsupported image MIME type: {mimeType}");
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64Data);
        }
        catch (FormatException)
        {
            throw new ImageValidationException("Malformed base64 image payload.");
        }

        using var ms = new MemoryStream(bytes);
        return await SaveImageAsync(ms, $"upload{extension}", mimeType, bytes.LongLength, cancellationToken);
    }

    public string? GetImageFilePath(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || !ValidUploadFileNamePattern().IsMatch(fileName))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, fileName));
        var rootWithSep = _storageRoot.EndsWith(Path.DirectorySeparatorChar)
            ? _storageRoot
            : _storageRoot + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return File.Exists(fullPath) ? fullPath : null;
    }

    public string GetThumbnailUrl(string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return string.Empty;
        }

        if (imageUrl.StartsWith(UploadUrlPrefix, StringComparison.OrdinalIgnoreCase) &&
            imageUrl.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) &&
            !imageUrl.EndsWith("_thumb.webp", StringComparison.OrdinalIgnoreCase))
        {
            return $"{imageUrl[..^5]}_thumb.webp";
        }

        if (imageUrl.Contains("images.unsplash.com", StringComparison.OrdinalIgnoreCase))
        {
            var updated = UnsplashWidthPattern().Replace(imageUrl, "w=400");
            updated = UnsplashHeightPattern().Replace(updated, "h=300");
            return updated;
        }

        return imageUrl;
    }

    public bool DeleteImageByUrl(string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !imageUrl.StartsWith(UploadUrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var fileName = imageUrl[UploadUrlPrefix.Length..];
        var match = ValidUploadFileNamePattern().Match(fileName);
        if (!match.Success)
        {
            return false;
        }

        var id = match.Groups["id"].Value;
        var deletedAny = false;

        foreach (var variant in new[] { $"{id}.webp", $"{id}_thumb.webp" })
        {
            var path = GetImageFilePath(variant);
            if (path != null)
            {
                SafeDeleteFile(path);
                deletedAny = true;
            }
        }

        return deletedAny;
    }

    private static (int Width, int Height) CalculateFitDimensions(int width, int height, int maxWidth, int maxHeight)
    {
        if (width <= maxWidth && height <= maxHeight)
        {
            return (width, height);
        }

        var scale = Math.Min((double)maxWidth / width, (double)maxHeight / height);
        return (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
    }

    private static SKData RenderFitWebp(SKImage source, int targetWidth, int targetHeight, int quality)
    {
        var imageInfo = new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var srcRect = new SKRect(0, 0, source.Width, source.Height);
        var dstRect = new SKRect(0, 0, targetWidth, targetHeight);
        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        canvas.DrawImage(source, srcRect, dstRect, sampling);

        using var snapshot = surface.Snapshot();
        return snapshot.Encode(SKEncodedImageFormat.Webp, quality)
            ?? throw new InvalidOperationException("Failed to encode compressed WebP image.");
    }

    private static SKData RenderCroppedWebp(SKImage source, int targetWidth, int targetHeight, int quality)
    {
        var imageInfo = new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var targetAspect = (float)targetWidth / targetHeight;
        var sourceAspect = (float)source.Width / source.Height;

        float cropWidth;
        float cropHeight;
        if (sourceAspect > targetAspect)
        {
            cropHeight = source.Height;
            cropWidth = cropHeight * targetAspect;
        }
        else
        {
            cropWidth = source.Width;
            cropHeight = cropWidth / targetAspect;
        }

        var left = (source.Width - cropWidth) / 2f;
        var top = (source.Height - cropHeight) / 2f;
        var srcRect = new SKRect(left, top, left + cropWidth, top + cropHeight);
        var dstRect = new SKRect(0, 0, targetWidth, targetHeight);

        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        canvas.DrawImage(source, srcRect, dstRect, sampling);

        using var snapshot = surface.Snapshot();
        return snapshot.Encode(SKEncodedImageFormat.Webp, quality)
            ?? throw new InvalidOperationException("Failed to encode compressed WebP thumbnail.");
    }

    private static SKBitmap ApplyOrientation(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return bitmap.Copy();
        }

        var rotated = origin is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

        var width = rotated ? bitmap.Height : bitmap.Width;
        var height = rotated ? bitmap.Width : bitmap.Height;
        var result = new SKBitmap(width, height, bitmap.ColorType, bitmap.AlphaType);

        using var canvas = new SKCanvas(result);
        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Scale(-1, 1, width / 2f, height / 2f);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.RotateDegrees(180, width / 2f, height / 2f);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Scale(1, -1, width / 2f, height / 2f);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.RotateDegrees(90, bitmap.Height / 2f, bitmap.Height / 2f);
                canvas.Scale(1, -1, bitmap.Width / 2f, bitmap.Height / 2f);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(width, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(width, height);
                canvas.RotateDegrees(270);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, height);
                canvas.RotateDegrees(270);
                break;
        }

        using var srcImg = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(srcImg, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        canvas.Flush();
        return result;
    }

    private static async Task WriteDataAsync(string path, SKData data, CancellationToken cancellationToken)
    {
        await using var fileStream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await using var dataStream = data.AsStream();
        await dataStream.CopyToAsync(fileStream, cancellationToken);
    }

    private static void SafeDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore IO cleanup errors
        }
    }

    [GeneratedRegex(@"^(?<id>[a-f0-9]{32})(_thumb)?\.webp$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ValidUploadFileNamePattern();

    [GeneratedRegex(@"^data:(?<mime>image/[a-zA-Z0-9+.-]+);base64,(?<data>.+)$", RegexOptions.Compiled)]
    private static partial Regex DataUrlPattern();

    [GeneratedRegex(@"w=\d+", RegexOptions.Compiled)]
    private static partial Regex UnsplashWidthPattern();

    [GeneratedRegex(@"h=\d+", RegexOptions.Compiled)]
    private static partial Regex UnsplashHeightPattern();
}
