namespace MyTemplaceX.API.Bootstrap
{
    public static class CorsExtensions
    {
        public static WebApplicationBuilder ConfigureCors(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("Default", policy =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        policy.WithOrigins("http://localhost:3000");
                    }

                    policy.WithOrigins("https://www.maestroflow.com.br")
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            return builder;
        }
    }
}
