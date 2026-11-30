using System.Text.Json;
using CoffeeTracker.Api.ExceptionHandlers;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CoffeeTracker.Api.Tests.ExceptionHandlers;

public sealed class GlobalExceptionHandlerTests
{
    private readonly GlobalExceptionHandler _sut = new(NullLogger<GlobalExceptionHandler>.Instance);

    [Fact]
    public async Task TryHandleAsync_UnexpectedException_ReturnsSafeErrorWithTraceId()
    {
        // Arrange
        using var services = new ServiceCollection().AddOptions().BuildServiceProvider();
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "test-trace" };
        context.Response.Body = body;

        // Act
        var handled = await _sut.TryHandleAsync(context, new InvalidOperationException("private connection details"), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        body.Position = 0;
        using var response = await JsonDocument.ParseAsync(body, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(500, response.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("An unexpected error occurred.", response.RootElement.GetProperty("title").GetString());
        Assert.Equal("test-trace", response.RootElement.GetProperty("traceId").GetString());
        Assert.DoesNotContain("private connection details", response.RootElement.GetRawText());
    }

    [Fact]
    public async Task TryHandleAsync_ValidationException_PreservesMultipleErrorsPerField()
    {
        // Arrange
        using var services = new ServiceCollection().AddOptions().BuildServiceProvider();
        await using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "validation-trace" };
        context.Response.Body = body;
        var exception = new ValidationException([
            new ValidationFailure("Name", "Name is required."),
            new ValidationFailure("Name", "Name must be unique."),
            new ValidationFailure("Dose", "Dose must be positive.")
        ]);

        // Act
        var handled = await _sut.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        body.Position = 0;
        using var response = await JsonDocument.ParseAsync(body, cancellationToken: TestContext.Current.CancellationToken);
        var errors = response.RootElement.GetProperty("errors");
        Assert.Equal(new[] { "Name is required.", "Name must be unique." },
            errors.GetProperty("Name").EnumerateArray().Select(error => error.GetString()).ToArray());
        Assert.Equal("Dose must be positive.", errors.GetProperty("Dose")[0].GetString());
        Assert.Equal("validation-trace", response.RootElement.GetProperty("traceId").GetString());
    }
}
