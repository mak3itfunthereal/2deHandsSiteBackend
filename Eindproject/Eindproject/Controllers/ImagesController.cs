using Eindproject.Services;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/images")]
public class ImagesController(IImageStorageService imageStorageService) : ControllerBase
{
    private const int MaxBatchFiles = 10;

    private static readonly Dictionary<string, string> CategoryImagePlaceholders = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Bikes", "https://images.unsplash.com/photo-1485965120184-e220f721d03e?auto=format&fit=crop&w=600&q=80" },
        { "Electronics", "https://images.unsplash.com/photo-1526738549149-8e07eca6c147?auto=format&fit=crop&w=600&q=80" },
        { "Furniture", "https://images.unsplash.com/photo-1555041469-a586c61ea9bc?auto=format&fit=crop&w=600&q=80" },
        { "Clothing", "https://images.unsplash.com/photo-1523381210434-271e8be1f52b?auto=format&fit=crop&w=600&q=80" },
        { "Books", "https://images.unsplash.com/photo-1544716278-ca5e3f4abd8c?auto=format&fit=crop&w=600&q=80" },
        { "Sports", "https://images.unsplash.com/photo-1517649763962-0c623266ddc0?auto=format&fit=crop&w=600&q=80" },
        { "Garden", "https://images.unsplash.com/photo-1416879595882-3373a0480b5b?auto=format&fit=crop&w=600&q=80" },
        { "Default", "https://images.unsplash.com/photo-1526738549149-8e07eca6c147?auto=format&fit=crop&w=600&q=80" }
    };

    /// <summary>
    /// Uploads, compresses, and stores one or more photos safely on the server,
    /// generating fast-loading WebP thumbnails automatically.
    /// POST /api/images/upload
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(60 * 1024 * 1024)]
    public async Task<IActionResult> Upload(CancellationToken cancellationToken)
    {
        if (!Request.HasFormContentType)
        {
            return BadRequest(new { message = "Expected multipart/form-data request." });
        }

        var form = await Request.ReadFormAsync(cancellationToken);
        var files = form.Files;

        if (files.Count == 0)
        {
            return BadRequest(new { message = "Please attach at least one image file." });
        }

        if (files.Count > MaxBatchFiles)
        {
            return BadRequest(new { message = $"You can upload at most {MaxBatchFiles} images at a time." });
        }

        var storedResults = new List<StoredImageResult>();
        try
        {
            foreach (var file in files)
            {
                await using var stream = file.OpenReadStream();
                var saved = await imageStorageService.SaveImageAsync(
                    stream,
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    cancellationToken);
                storedResults.Add(saved);
            }
        }
        catch (ImageValidationException ex)
        {
            // Clean up any already saved images in this batch if validation fails midway
            foreach (var item in storedResults)
            {
                imageStorageService.DeleteImageByUrl(item.Url);
            }
            return BadRequest(new { message = ex.Message });
        }

        var first = storedResults[0];
        return Ok(new
        {
            url = first.Url,
            thumbnailUrl = first.ThumbnailUrl,
            images = storedResults.Select(r => new
            {
                id = r.Id,
                url = r.Url,
                thumbnailUrl = r.ThumbnailUrl,
                originalSize = r.OriginalSize,
                compressedSize = r.CompressedSize,
                thumbnailSize = r.ThumbnailSize,
                width = r.Width,
                height = r.Height,
                thumbnailWidth = r.ThumbnailWidth,
                thumbnailHeight = r.ThumbnailHeight,
                format = r.Format
            })
        });
    }

    /// <summary>
    /// Serves a safely stored uploaded image or thumbnail preview.
    /// GET /api/images/uploads/{fileName}
    /// </summary>
    [HttpGet("uploads/{fileName}")]
    public IActionResult GetUploadedImage(string fileName)
    {
        var filePath = imageStorageService.GetImageFilePath(fileName);
        if (filePath is null)
        {
            return NotFound(new { message = "Image not found." });
        }

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(filePath, "image/webp");
    }

    /// <summary>
    /// Deletes a previously uploaded image and its thumbnail from server storage.
    /// DELETE /api/images/uploads/{fileName}
    /// </summary>
    [HttpDelete("uploads/{fileName}")]
    public IActionResult DeleteUploadedImage(string fileName)
    {
        var deleted = imageStorageService.DeleteImageByUrl($"{ImageStorageService.UploadUrlPrefix}{fileName}");
        return Ok(new { deleted });
    }

    /// <summary>
    /// Loads category image metadata via API.
    /// GET /api/images?category=Bikes
    /// </summary>
    [HttpGet]
    public IActionResult GetImage([FromQuery] string? category = null, [FromQuery] int? width = 600, [FromQuery] int? height = 450)
    {
        var catKey = !string.IsNullOrWhiteSpace(category) && CategoryImagePlaceholders.ContainsKey(category)
            ? category
            : "Default";

        var url = CategoryImagePlaceholders[catKey];
        return Ok(new
        {
            category = catKey,
            url,
            optimizedUrl = $"{url}&w={width}&h={height}",
            thumbnailUrl = imageStorageService.GetThumbnailUrl(url),
            format = "webp",
            status = "ready"
        });
    }

    /// <summary>
    /// Image endpoint for a specific product ID.
    /// GET /api/images/{productId}
    /// </summary>
    [HttpGet("{productId:int}")]
    public IActionResult GetProductImage(int productId, [FromQuery] int? width = 600, [FromQuery] int? height = 450)
    {
        var seed = Math.Abs(productId);
        var url = $"https://picsum.photos/seed/product{seed}/{width ?? 600}/{height ?? 450}";
        var thumbnailUrl = $"https://picsum.photos/seed/product{seed}/400/300";

        return Ok(new
        {
            productId,
            url,
            thumbnailUrl,
            format = "webp",
            loading = "lazy",
            decoding = "async"
        });
    }
}
