using System.Text;
using Eindproject.Services;
using SkiaSharp;

namespace Eindproject.Tests;

public class ImageStorageServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ImageStorageService _service;

    public ImageStorageServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bidzaar-media-test-{Guid.NewGuid():N}");
        _service = new ImageStorageService(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    private static byte[] CreateSampleImageBytes(int width, int height, SKEncodedImageFormat format, int quality = 100)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.SeaGreen);

        using var paint = new SKPaint { Color = SKColors.Orange, IsAntialias = true };
        canvas.DrawCircle(width / 2f, height / 2f, Math.Min(width, height) / 3f, paint);

        using var image = surface.Snapshot();
        using var data = image.Encode(format, quality);
        return data.ToArray();
    }

    [Fact]
    public async Task SaveImageAsync_CompressesLargePhotoAndCreatesFastThumbnail()
    {
        var originalBytes = CreateSampleImageBytes(2400, 1800, SKEncodedImageFormat.Png);
        await using var stream = new MemoryStream(originalBytes);

        var result = await _service.SaveImageAsync(stream, "my-camera-photo.png", "image/png", originalBytes.LongLength);

        Assert.NotNull(result);
        Assert.StartsWith("/api/images/uploads/", result.Url);
        Assert.EndsWith(".webp", result.Url);
        Assert.EndsWith("_thumb.webp", result.ThumbnailUrl);
        Assert.Equal("webp", result.Format);

        // Resized main image respects 1200px bound
        Assert.Equal(1200, result.Width);
        Assert.Equal(900, result.Height);

        // Thumbnail preview is strictly 400x300 and smaller than main image
        Assert.Equal(400, result.ThumbnailWidth);
        Assert.Equal(300, result.ThumbnailHeight);
        Assert.True(result.ThumbnailSize > 0);
        Assert.True(result.ThumbnailSize <= result.CompressedSize);

        // Saved files exist inside storage root under random GUID filenames (never original name)
        var mainPath = _service.GetImageFilePath(Path.GetFileName(result.Url));
        var thumbPath = _service.GetImageFilePath(Path.GetFileName(result.ThumbnailUrl));
        Assert.NotNull(mainPath);
        Assert.NotNull(thumbPath);
        Assert.True(File.Exists(mainPath));
        Assert.True(File.Exists(thumbPath));
        Assert.DoesNotContain("my-camera-photo", mainPath);
    }

    [Theory]
    [InlineData("xss.svg", "image/svg+xml")]
    [InlineData("payload.exe", "application/octet-stream")]
    [InlineData("page.html", "text/html")]
    [InlineData("script.js", "application/javascript")]
    public async Task SaveImageAsync_RejectsUnsafeExtensionsAndContentTypes(string fileName, string contentType)
    {
        var bytes = Encoding.UTF8.GetBytes("<svg onload=alert(1)></svg>");
        await using var stream = new MemoryStream(bytes);

        await Assert.ThrowsAsync<ImageValidationException>(() =>
            _service.SaveImageAsync(stream, fileName, contentType, bytes.LongLength));
    }

    [Fact]
    public async Task SaveImageAsync_RejectsSpoofedNonImagePayload()
    {
        var fakeBytes = Encoding.UTF8.GetBytes("This is not a real JPEG image payload at all.");
        await using var stream = new MemoryStream(fakeBytes);

        await Assert.ThrowsAsync<ImageValidationException>(() =>
            _service.SaveImageAsync(stream, "spoofed.jpg", "image/jpeg", fakeBytes.LongLength));
    }

    [Fact]
    public async Task SaveImageAsync_RejectsEmptyOrOversizedUploads()
    {
        await using var empty = new MemoryStream();
        await Assert.ThrowsAsync<ImageValidationException>(() =>
            _service.SaveImageAsync(empty, "empty.jpg", "image/jpeg", 0));

        await using var dummy = new MemoryStream([1, 2, 3]);
        await Assert.ThrowsAsync<ImageValidationException>(() =>
            _service.SaveImageAsync(dummy, "huge.jpg", "image/jpeg", ImageStorageService.MaxFileSizeBytes + 1));
    }

    [Theory]
    [InlineData("../appsettings.json")]
    [InlineData("..\\secret.txt")]
    [InlineData("sub/abc.webp")]
    [InlineData("not-a-valid-guid.webp")]
    public void GetImageFilePath_BlocksPathTraversalAndInvalidNames(string maliciousName)
    {
        var path = _service.GetImageFilePath(maliciousName);
        Assert.Null(path);
    }

    [Fact]
    public async Task SaveDataUrlAsync_StoresWebpAndDeletesCleanly()
    {
        var jpgBytes = CreateSampleImageBytes(800, 600, SKEncodedImageFormat.Jpeg, 90);
        var dataUrl = $"data:image/jpeg;base64,{Convert.ToBase64String(jpgBytes)}";

        var stored = await _service.SaveDataUrlAsync(dataUrl);
        var mainName = Path.GetFileName(stored.Url);
        var thumbName = Path.GetFileName(stored.ThumbnailUrl);

        Assert.NotNull(_service.GetImageFilePath(mainName));
        Assert.NotNull(_service.GetImageFilePath(thumbName));

        var deleted = _service.DeleteImageByUrl(stored.Url);
        Assert.True(deleted);
        Assert.Null(_service.GetImageFilePath(mainName));
        Assert.Null(_service.GetImageFilePath(thumbName));
    }

    [Fact]
    public void GetThumbnailUrl_DerivesThumbnailForServerAndCdnUrls()
    {
        Assert.Equal(
            "/api/images/uploads/0123456789abcdef0123456789abcdef_thumb.webp",
            _service.GetThumbnailUrl("/api/images/uploads/0123456789abcdef0123456789abcdef.webp"));

        Assert.Equal(
            "https://images.unsplash.com/photo-123?auto=format&fit=crop&w=400&h=300&q=80",
            _service.GetThumbnailUrl("https://images.unsplash.com/photo-123?auto=format&fit=crop&w=800&h=600&q=80"));
    }
}
