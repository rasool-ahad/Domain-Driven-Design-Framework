using System.Text.Json;
using DDD.Core.ApplicationServices.Exceptions;
using DDD.Core.Contracts.Commons.ConfigurationModels;
using DDD.Endpoints.WebApi.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace DDD.Framework.Tests;

public class ApiResponseMiddlewareTests
{
    [Fact]
    public async Task WrapsSuccessfulJsonResponse()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new ApiResponseMiddleware(
            async httpContext => await httpContext.Response.WriteAsync("{\"value\":1}"),
            NullLogger<ApiResponseMiddleware>.Instance,
            Options.Create(new PresentationOptions()));

        await middleware.Invoke(context);

        context.Response.Body.Position = 0;
        using var response = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(1, response.RootElement.GetProperty("data").GetProperty("value").GetInt32());
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task MapsApplicationExceptionToHttpStatus()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new ApiResponseMiddleware(
            _ => throw new ApplicationNotFoundException("Missing item"),
            NullLogger<ApiResponseMiddleware>.Instance,
            Options.Create(new PresentationOptions()));

        await middleware.Invoke(context);

        context.Response.Body.Position = 0;
        using var response = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(404, context.Response.StatusCode);
        Assert.Equal("NotFound", response.RootElement.GetProperty("error").GetProperty("code").GetString());
    }
}
