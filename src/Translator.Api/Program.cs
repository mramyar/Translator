using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Translator.Api.Configuration;
using Translator.Api.Data;
using Translator.Api.Database.Data;
using Translator.Api.Providers;
using Translator.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Configuration["Database:Provider"] ?? "SQLite";
var connectionString = builder.Configuration.GetConnectionString("TranslationDatabase");

builder.Services.AddDbContext<TranslationDbContext>(options =>
{
    if (databaseProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(connectionString);
    }
    else if (databaseProvider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        throw new InvalidOperationException(
            $"Unsupported database provider: {databaseProvider}");
    }
});

var translationSettings = builder.Configuration.GetSection(TranslationOptions.SectionName).Get<TranslationOptions>() ?? new TranslationOptions();

builder.Services.Configure<TranslationOptions>(builder.Configuration.GetSection(TranslationOptions.SectionName));
builder.Services.Configure<AzureTranslatorOptions>(builder.Configuration.GetSection(AzureTranslatorOptions.SectionName));

builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
builder.Services.AddScoped<ITranslationService, TranslationService>();

builder.Services.AddScoped<FakeTranslationProvider>();

builder.Services.AddScoped<ITranslationProvider>(serviceProvider =>
{
    var options = serviceProvider
        .GetRequiredService<IOptions<TranslationOptions>>()
        .Value;

    if (options.Provider.Equals(
        "Azure",
        StringComparison.OrdinalIgnoreCase))
    {
        return serviceProvider
            .GetRequiredService<AzureTranslationProvider>();
    }

    return serviceProvider
        .GetRequiredService<FakeTranslationProvider>();
});

builder.Services
    .AddHttpClient<AzureTranslationProvider>()
    .AddStandardResilienceHandler(options =>
    {
        // Do not automatically retry POST
        options.Retry.DisableForUnsafeHttpMethods();

        options.Retry.MaxRetryAttempts =
            translationSettings.MaxRetryAttempts;

        options.Retry.Delay = TimeSpan.FromMilliseconds(200);

        options.Retry.BackoffType = DelayBackoffType.Exponential;

        options.Retry.UseJitter = true;

        options.AttemptTimeout.Timeout =
            TimeSpan.FromSeconds(
                translationSettings.ProviderTimeoutSeconds);

        options.TotalRequestTimeout.Timeout =
            TimeSpan.FromSeconds(
                translationSettings.ProviderTimeoutSeconds *
                (translationSettings.MaxRetryAttempts + 1) + 5);
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

builder.Services.AddAuthorization();

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<TranslationDbContext>(
        name: "database",
        tags: ["ready"]);

var app = builder.Build();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.UseExceptionHandler();

//Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthorization();
app.UseHttpsRedirection();

app.MapControllers();

app.Run();

public partial class Program
{
}
