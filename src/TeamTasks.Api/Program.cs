using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TeamTasks.Api.CurrentUser;
using TeamTasks.Api.Errors;
using TeamTasks.Api.RateLimiting;
using TeamTasks.Application.Reports;
using TeamTasks.Application.Tasks;
using TeamTasks.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı.");
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services
    .AddControllers(options => options.Filters.Add<CurrentUserFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        // Bilinmeyen alan sessizce yok sayılmaz: PUT /tasks/{id} ile "status" gönderen kullanıcı 400 alır.
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        // Idempotency için saklanan cevap, ilk cevapla birebir aynı olsun (Türkçe harfler \u00F6 gibi yazılmasın).
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    if (context.ProblemDetails.Status == StatusCodes.Status400BadRequest)
        context.ProblemDetails.Extensions.TryAdd("code", "validation_failed");
});

builder.Services.AddApiRateLimiting(builder.Configuration.GetValue("RateLimit:RequestsPerMinute", 300));

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(CurrentUserFilter.HeaderName, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = CurrentUserFilter.HeaderName,
        Description = "İsteği yapan kullanıcı: 1 Ayşe (yönetici), 2 Mehmet, 3 Zeynep, 4 Can"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(CurrentUserFilter.HeaderName, document)] = []
    });
});

var app = builder.Build();

// Tablolar ve dört başlangıç kullanıcısı ilk açılışta oluşsun diye migration'lar burada uygulanır.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();

    // dotnet run --project src/TeamTasks.Api -- seed 10000
    if (args is ["seed", var count])
    {
        await SampleData.AddTasksAsync(context, int.Parse(count), DateTimeOffset.UtcNow);
        Console.WriteLine($"{count} örnek görev eklendi.");
        return;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();
app.UseRateLimiter();
app.MapControllers().RequireRateLimiting(RateLimiting.PolicyName);

app.Run();
