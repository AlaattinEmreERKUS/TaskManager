using Microsoft.EntityFrameworkCore;
using TeamTasks.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default ayarı bulunamadı.");
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// Tablolar ve dört başlangıç kullanıcısı ilk açılışta oluşsun diye migration'lar burada uygulanır.
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

app.Run();
