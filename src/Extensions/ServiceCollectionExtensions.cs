using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Extensions;

/// <summary>Registers the Imagery client over IHttpClientFactory.</summary>
public static class ServiceCollectionExtensions
{
    private const string OverloadsJustification = "Settings bound from configuration or written in code are the two sources every Microsoft.Extensions registration offers; the required first argument tells them apart.";

    private static readonly TimeSpan MaxTimeout = TimeSpan.FromMilliseconds(int.MaxValue);

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(5);

    extension(IServiceCollection services)
    {
        /// <summary>Binds <see cref="ImageryOptions"/> from the "Imagery" section and registers <see cref="IImageryClient"/> as a typed HTTP client, with each of its parts beside it.</summary>
        /// <remarks>
        /// <paramref name="configureClient"/> hands over the <see cref="IHttpClientBuilder"/>. Every call of this client is safe to
        /// retry, but a resilience handler has to let one try last as long as <see cref="ImageryOptions.Timeout"/>: the standard one
        /// ends a try after 10 seconds, and the server holds a question for up to <see cref="ImageryLimits.MaxWait"/>.
        /// </remarks>
        [SuppressMessage("ApiDesign", "RS0026:Do not add multiple public overloads with optional parameters", Justification = OverloadsJustification)]
        public IServiceCollection AddImagery(IConfiguration configuration, Action<IHttpClientBuilder>? configureClient = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            Validate(services.AddOptions<ImageryOptions>().Bind(configuration.GetSection(ImageryOptions.SectionName)));

            return services.AddImageryClient(configureClient);
        }

        /// <summary>Configures <see cref="ImageryOptions"/> in code and registers <see cref="IImageryClient"/> as a typed HTTP client, with each of its parts beside it.</summary>
        [SuppressMessage("ApiDesign", "RS0026:Do not add multiple public overloads with optional parameters", Justification = OverloadsJustification)]
        public IServiceCollection AddImagery(Action<ImageryOptions> configure, Action<IHttpClientBuilder>? configureClient = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            Validate(services.AddOptions<ImageryOptions>().Configure(configure));

            return services.AddImageryClient(configureClient);
        }

        private IServiceCollection AddImageryClient(Action<IHttpClientBuilder>? configureClient)
        {
            IHttpClientBuilder builder = services.AddHttpClient<IImageryClient, ImageryClient>((provider, client) =>
            {
                ImageryOptions options = provider.GetRequiredService<IOptions<ImageryOptions>>().Value;

                client.BaseAddress = new Uri(options.Address.TrimEnd('/') + "/");
                client.Timeout = options.Timeout;
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            });

            builder.ConfigurePrimaryHttpMessageHandler(CreateHandler).SetHandlerLifetime(Timeout.InfiniteTimeSpan);
            configureClient?.Invoke(builder);

            return services.AddParts();
        }

        /// <remarks>Transient as the client is, so each part belongs to the client that was made for it.</remarks>
        private IServiceCollection AddParts()
        {
            services.AddTransient<IDrawings>(provider => provider.GetRequiredService<IImageryClient>().Drawings);
            services.AddTransient<ICutouts>(provider => provider.GetRequiredService<IImageryClient>().Cutouts);
            services.AddTransient<IEnlargements>(provider => provider.GetRequiredService<IImageryClient>().Enlargements);
            services.AddTransient<IEmbeddings>(provider => provider.GetRequiredService<IImageryClient>().Embeddings);
            services.AddTransient<IModels>(provider => provider.GetRequiredService<IImageryClient>().Models);

            return services;
        }
    }

    /// <remarks>
    /// The connections renew themselves, since a client kept by a singleton never gets a new handler from the factory and
    /// would stay with the address the server had at the start. A host that is off ends the try, not the whole retrying.
    /// </remarks>
    private static SocketsHttpHandler CreateHandler() => new()
    {
        ConnectTimeout = ConnectTimeout,
        PooledConnectionLifetime = ConnectionLifetime
    };

    private static void Validate(OptionsBuilder<ImageryOptions> builder) =>
        builder
            .Validate(
                options => Uri.TryCreate(options.Address, UriKind.Absolute, out Uri? address)
                            && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps),
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Address)}' has to be an absolute http or https address.")
            .Validate(
                options => options.ApiKey is { Length: > 0 } key && key.All(char.IsAsciiLetterOrDigit),
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.ApiKey)}' has to be the key the server gave this client: latin letters and digits.")
            .Validate(
                options => options.Timeout > ImageryLimits.MaxWait,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Timeout)}' has to be longer than {ImageryLimits.MaxWait.TotalSeconds} seconds, the longest the server holds a question open.")
            .Validate(
                options => options.Timeout <= MaxTimeout,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Timeout)}' cannot be longer than {MaxTimeout}, the most an HttpClient takes.")
            .Validate(
                options => options.RetryTimeout >= TimeSpan.Zero,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.RetryTimeout)}' cannot be negative.")
            .ValidateOnStart();
}
