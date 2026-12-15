using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Eindproject.Controllers;

[ApiController]
[Route("api/uploads")]
public class UploadsController(IWebHostEnvironment environment) : ControllerBase
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif"
    };

    [HttpGet("listings/{fileName}")]
    [AllowAnonymous]
    public IActionResult GetListingImage(string fileName)
    {
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName) || !string.Equals(safeName, fileName, StringComparison.Ordinal))
        {
            return BadRequest();
        }

        var filePath = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", "listings", safeName);
        if (!System.IO.File.Exists(filePath))
        {
            return NotFound();
        }

        var ext = Path.GetExtension(safeName);
        var contentType = ContentTypes.GetValueOrDefault(ext, "application/octet-stream");
        return PhysicalFile(filePath, contentType);
    }
}
