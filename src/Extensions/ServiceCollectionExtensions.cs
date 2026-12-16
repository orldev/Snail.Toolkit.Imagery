using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Snail.Toolkit.Imagery.Extensions;

/// <summary>Registers the Imagery client over IHttpClientFactory.</summary>
public static class ServiceCollectionExtensions
{
    private const string OverloadsJustification = "Settings bound from configuration or written in code are the two sources every Microsoft.Extensions registration offers; the required first argument tells them apart.";

    private static readonly TimeSpan LongestTimeout = TimeSpan.FromMilliseconds(int.MaxValue);

    private static readonly TimeSpan LongestConnecting = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan LifeOfAConnection = TimeSpan.FromMinutes(5);

    extension(IServiceCollection services)
    {
        /// <summary>Binds <see cref="ImageryOptions"/> from the "Imagery" section and registers <see cref="IImageryClient"/> as a typed HTTP client.</summary>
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

            Validated(services.AddOptions<ImageryOptions>().Bind(configuration.GetSection(ImageryOptions.SectionName)));

            return services.AddImageryClient(configureClient);
        }

        /// <summary>Configures <see cref="ImageryOptions"/> in code and registers <see cref="IImageryClient"/> as a typed HTTP client.</summary>
        [SuppressMessage("ApiDesign", "RS0026:Do not add multiple public overloads with optional parameters", Justification = OverloadsJustification)]
        public IServiceCollection AddImagery(Action<ImageryOptions> configure, Action<IHttpClientBuilder>? configureClient = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            Validated(services.AddOptions<ImageryOptions>().Configure(configure));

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

            builder.ConfigurePrimaryHttpMessageHandler(Transport).SetHandlerLifetime(Timeout.InfiniteTimeSpan);
            configureClient?.Invoke(builder);

            return services;
        }
    }

    /// <remarks>
    /// The connections renew themselves, since a client kept by a singleton never gets a new handler from the factory and
    /// would stay with the address the server had at the start. A host that is off ends the try, not the whole retrying.
    /// </remarks>
    private static SocketsHttpHandler Transport() => new()
    {
        ConnectTimeout = LongestConnecting,
        PooledConnectionLifetime = LifeOfAConnection
    };

    private static void Validated(OptionsBuilder<ImageryOptions> builder) =>
        builder
            .Validate(
                settings => Uri.TryCreate(settings.Address, UriKind.Absolute, out Uri? address)
                            && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps),
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Address)}' has to be an absolute http or https address.")
            .Validate(
                settings => settings.ApiKey is { Length: > 0 } key && key.All(char.IsAsciiLetterOrDigit),
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.ApiKey)}' has to be the key the server gave this client: latin letters and digits.")
            .Validate(
                settings => settings.Timeout > ImageryLimits.MaxWait,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Timeout)}' has to be longer than {ImageryLimits.MaxWait.TotalSeconds} seconds, the longest the server holds a question open.")
            .Validate(
                settings => settings.Timeout <= LongestTimeout,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.Timeout)}' cannot be longer than {LongestTimeout}, the most an HttpClient takes.")
            .Validate(
                settings => settings.RetryTimeout >= TimeSpan.Zero,
                $"'{ImageryOptions.SectionName}:{nameof(ImageryOptions.RetryTimeout)}' cannot be negative.")
            .ValidateOnStart();
}
