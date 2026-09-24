using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qdrant.Client;

namespace AiZaya.Shared.Infrastructure.Qdrant;

public static class QdrantConfigurationExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddQdrantInfrastructure(IConfiguration configuration)
        {
            services.AddOptions<QdrantOptions>()
                .Bind(configuration.GetSection("Qdrant"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton<QdrantClient>(sp =>
            {
                var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<QdrantOptions>>().Value;
                return new QdrantClient(
                    options.Host,
                    options.Port,
                    options.Https,
                    string.Empty,
                    TimeSpan.FromSeconds(30));
            });

            services.AddSingleton<QdrantVectorStore>();

            return services;
        }
    }
}
