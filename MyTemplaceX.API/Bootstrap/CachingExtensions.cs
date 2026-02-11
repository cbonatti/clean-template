namespace MyTemplaceX.API.Bootstrap
{
    public static class CachingExtensions
    {
        public static WebApplicationBuilder AddCaching(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            string? redisConnectionString = builder.Configuration.GetConnectionString("Redis");
            if (!string.IsNullOrEmpty(redisConnectionString))
            {
                builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnectionString);
            }
            else
            {
                // Fallback to in-memory cache if Redis is not configured
                builder.Services.AddDistributedMemoryCache();
            }

            return builder;
        }
    }
}
