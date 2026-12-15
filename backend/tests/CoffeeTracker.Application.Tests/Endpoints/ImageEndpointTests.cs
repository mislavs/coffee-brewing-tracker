using CoffeeTracker.Application.Features.Beans.Commands;
using CoffeeTracker.Application.Features.Roasters.Commands;
using CoffeeTracker.Domain.Entities;
using CoffeeTracker.Domain.Enums;
using FluentAssertions;
using System.Net;
using System.Net.Http.Headers;

namespace CoffeeTracker.Application.Tests.Endpoints;

[Collection(nameof(IntegrationTestsCollection))]
public class ImageEndpointTests(IntegrationTestFactory factory) : IntegrationTest(factory)
{
    [Theory]
    [InlineData("/api/beans/{0}/image", BeanImageLimits.MaxImageSizeBytes)]
    [InlineData("/api/roasters/{0}/logo", RoasterLogoLimits.MaxLogoSizeBytes)]
    public async Task Upload_AtSizeLimit_RoundTripsOriginalBytes(string path, int size)
    {
        var roaster = Roaster.Create("Roaster", null, null);
        await Insert(roaster);
        var bean = Bean.Create("Bean", roaster.Id, OriginType.SingleOrigin, null, null, null,
            RoastProfile.Filter, null, null, 250m, null);
        await Insert(bean);
        var url = string.Format(path, path.Contains("/beans/") ? bean.Id : roaster.Id);
        var bytes = new byte[size];
        Random.Shared.NextBytes(bytes);
        using var form = CreateForm(bytes, "image/png");
        using var client = CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        using var upload = await client.PutAsync(url, form, cancellationToken);
        upload.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var download = await client.GetAsync(url, cancellationToken);
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        var result = await download.Content.ReadAsByteArrayAsync(cancellationToken);
        result.AsSpan().SequenceEqual(bytes).Should().BeTrue();
    }

    [Theory]
    [InlineData("/api/beans/{0}/image", BeanImageLimits.MaxImageSizeBytes + 1, "image/png")]
    [InlineData("/api/roasters/{0}/logo", RoasterLogoLimits.MaxLogoSizeBytes + 1, "image/png")]
    [InlineData("/api/beans/{0}/image", 1, "image/gif")]
    [InlineData("/api/roasters/{0}/logo", 1, "image/gif")]
    public async Task Upload_InvalidFile_ReturnsBadRequest(string path, int size, string mediaType)
    {
        using var client = CreateClient();
        using var form = CreateForm(new byte[size], mediaType);

        using var response = await client.PutAsync(
            string.Format(path, Guid.NewGuid()), form, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static MultipartFormDataContent CreateForm(byte[] bytes, string mediaType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return new MultipartFormDataContent { { file, "file", "image.png" } };
    }
}
