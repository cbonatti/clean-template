using MyTemplaceX.API.Middleware;

namespace MyTemplaceX.API.Bootstrap
{
    public static class WebApplicationExtensions
    {
        public static WebApplication UseAppPipeline(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors();
            app.UseRateLimiter();
            app.UseMiddleware<UserTimezoneMiddleware>();
            app.UseMiddleware<JwtValidationMiddleware>();
            app.UseMiddleware<AuthorizationMiddleware>();

            app.MapControllers();

            return app;
        }
    }
}
