namespace CoffeeTracker.Api.Endpoints;

internal static class FormFileExtensions
{
    public static async Task<byte[]> ReadBytesAsync(this IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var bytes = new byte[checked((int)file.Length)];
        await stream.ReadExactlyAsync(bytes, cancellationToken);
        return bytes;
    }
}
