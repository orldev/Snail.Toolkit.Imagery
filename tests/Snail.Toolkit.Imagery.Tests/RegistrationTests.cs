using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Extensions;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Tests;

/// <summary>The client as an application registers it.</summary>
public sealed class RegistrationTests
{
    [Fact]
    public async Task AddImagery_FromConfiguration_SendsTheKeyToTheAddress()
    {
        Keeping server = new();
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Imagery:Address"] = "http://mini.test/imagery", ["Imagery:ApiKey"] = "k1" })
            .Build();
        await using ServiceProvider services = new ServiceCollection()
            .AddImagery(configuration, client => client.ConfigurePrimaryHttpMessageHandler(() => server))
            .BuildServiceProvider();

        await Assert.ThrowsAsync<ImageryException>(() => services.GetRequiredService<IImageryClient>().GetStatusAsync());

        Assert.Equal("http://mini.test/imagery/status", server.Last!.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer k1", server.Last.Headers.Authorization!.ToString());
    }

    /// <summary>HttpClient drops the last part of a base address that does not end in a slash, and HttpBuilder does not: both are held to the whole path.</summary>
    [Theory]
    [InlineData("http://mini.test")]
    [InlineData("http://mini.test/")]
    [InlineData("http://mini.test/imagery")]
    [InlineData("http://mini.test/imagery/")]
    public void AddImagery_WithAnAddress_GivesTheClientAllOfIt(string address)
    {
        HttpClient? http = null;
        using ServiceProvider services = new ServiceCollection()
            .AddImagery(
                options =>
                {
                    options.Address = address;
                    options.ApiKey = "k1";
                },
                client => client.ConfigureHttpClient(made => http = made))
            .BuildServiceProvider();

        services.GetRequiredService<IImageryClient>();

        Assert.Equal(address.TrimEnd('/') + "/", http!.BaseAddress!.AbsoluteUri);
    }

    [Theory]
    [InlineData("", "k1", 100)]
    [InlineData("mini:11540", "k1", 100)]
    [InlineData("http://mini.test?client=1", "k1", 100)]
    [InlineData("http://mini.test/#imagery", "k1", 100)]
    [InlineData("http://mini.test", "", 100)]
    [InlineData("http://mini.test", "k 1", 100)]
    [InlineData("http://mini.test", "k1", 50)]
    public void AddImagery_WithSettingsThatCannotWork_IsRefused(string address, string key, int timeout)
    {
        using ServiceProvider services = new ServiceCollection()
            .AddImagery(options =>
            {
                options.Address = address;
                options.ApiKey = key;
                options.Timeout = TimeSpan.FromSeconds(timeout);
            })
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<ImageryOptions>>().Value);
    }

    /// <summary>A singleton keeps its client for good, so nothing but the transport itself can notice that the server moved.</summary>
    [Fact]
    public void AddImagery_ForAClientKeptForGood_RenewsItsConnections()
    {
        HttpMessageHandler? handler = null;
        using ServiceProvider services = new ServiceCollection()
            .AddImagery(
                options =>
                {
                    options.Address = "http://mini.test";
                    options.ApiKey = "k1";
                },
                client => client.ConfigurePrimaryHttpMessageHandler((primary, _) => handler = primary))
            .BuildServiceProvider();

        services.GetRequiredService<IImageryClient>();

        SocketsHttpHandler transport = Assert.IsType<SocketsHttpHandler>(handler);
        Assert.Equal(TimeSpan.FromMinutes(5), transport.PooledConnectionLifetime);
        Assert.Equal(TimeSpan.FromSeconds(10), transport.ConnectTimeout);
    }

    /// <summary>A class that only cuts out takes an <see cref="ICutouts"/> in its constructor and never hears of the rest.</summary>
    [Theory]
    [InlineData(typeof(IDrawings))]
    [InlineData(typeof(ICutouts))]
    [InlineData(typeof(IEnlargements))]
    [InlineData(typeof(IEmbeddings))]
    [InlineData(typeof(IModels))]
    public void AddImagery_ForOnePartOfTheClient_RegistersIt(Type part)
    {
        using ServiceProvider services = new ServiceCollection()
            .AddImagery(options =>
            {
                options.Address = "http://mini.test";
                options.ApiKey = "k1";
            })
            .BuildServiceProvider();

        Assert.IsAssignableFrom(part, services.GetRequiredService(part));
    }

    [Fact]
    public void AddImagery_ByTwoFeaturesOfOneProgram_RegistersTheClientAndItsPartsOnce()
    {
        ServiceCollection services = new();

        services.AddImagery(options => options.Address = "http://mini.test");
        services.AddImagery(options => options.ApiKey = "k1");

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Single(provider.GetServices<IImageryClient>());
        Assert.Single(provider.GetServices<IDrawings>());
        Assert.Single(provider.GetServices<ICutouts>());
        Assert.Single(provider.GetServices<IEnlargements>());
        Assert.Single(provider.GetServices<IEmbeddings>());
        Assert.Single(provider.GetServices<IModels>());
    }

    private sealed class Keeping : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }
    }
}
