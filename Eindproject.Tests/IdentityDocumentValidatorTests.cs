using Eindproject.Services;

namespace Eindproject.Tests;

public class IdentityDocumentValidatorTests
{
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    public void AcceptsSupportedImageSignatures(string contentType)
    {
        var image = contentType switch
        {
            "image/jpeg" => new byte[] { 0xff, 0xd8, 0xff, 0x00 },
            "image/png" => new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a },
            "image/webp" => new byte[]
            {
                (byte)'R', (byte)'I', (byte)'F', (byte)'F',
                0, 0, 0, 0,
                (byte)'W', (byte)'E', (byte)'B', (byte)'P'
            },
            _ => throw new ArgumentOutOfRangeException(nameof(contentType))
        };

        Assert.True(IdentityDocumentValidator.IsValid(image, contentType));
    }

    [Fact]
    public void RejectsUnsupportedOrMismatchedImageContent()
    {
        Assert.False(IdentityDocumentValidator.IsValid(
            new byte[] { 0xff, 0xd8, 0xff }, "image/png"));
        Assert.False(IdentityDocumentValidator.IsValid(
            new byte[] { 1, 2, 3, 4 }, "image/jpeg"));
        Assert.False(IdentityDocumentValidator.IsValid(
            new byte[] { 0xff, 0xd8, 0xff }, "application/pdf"));
        Assert.False(IdentityDocumentValidator.IsValid([], "image/jpeg"));
    }

    [Fact]
    public void RejectsImagesLargerThanTheLimit()
    {
        var image = new byte[(int)IdentityDocumentValidator.MaxFileBytes + 1];
        image[0] = 0xff;
        image[1] = 0xd8;
        image[2] = 0xff;

        Assert.False(IdentityDocumentValidator.IsValid(image, "image/jpeg"));
    }
}
