using MyTemplaceX.API.Bootstrap;
using MyTemplaceX.Application.Services.Auths;
using Microsoft.EntityFrameworkCore;
using MyTemplaceX.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.AddSwagger();

builder.Services.AddHttpContextAccessor();

builder.AddObservability();
builder.UseSecrets();
builder.AddDataAccess();
builder.AddCaching();
builder.AddRateLimiting();
builder.AddEmail();
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));
builder.Services.AddApiServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.ConfigureCors();

WebApplication app = builder.Build();
app.UseAppPipeline();
app.Run();