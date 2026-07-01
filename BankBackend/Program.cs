using Microsoft.EntityFrameworkCore;
using BankBackend.Data;
using System.Text.Json.Serialization; // Bunu eklemeyi unutma

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// 1. Veritabanı Bağlantısı
var bankConnectionString = builder.Configuration.GetConnectionString("BankConnection");

if (string.IsNullOrWhiteSpace(bankConnectionString))
{
    throw new InvalidOperationException("Connection string 'BankConnection' is not configured. Set it with ConnectionStrings__BankConnection or user secrets.");
}

builder.Services.AddDbContext<BankBackend.Data.BankDbContext>(options =>
    options.UseNpgsql(bankConnectionString));

// 2. CORS Ayarı (Tarayıcı İzni) - Bunu ayrı bir blok olarak yazıyoruz
builder.Services.AddCors(options =>
{
    options.AddPolicy("IzinVer",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});

// 3. Controller ve JSON Ayarı (Döngü Hatası Çözümü) - Bunlar birbirine bağlı
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Ali -> Hesap -> Ali döngüsünü kırmak için:
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// 4. Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// --- HTTP Pipeline ---

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS'u aktif et (Policy ismi yukarıdakiyle aynı olmalı)
app.UseCors("IzinVer");

app.UseDefaultFiles(); // index.html'i varsayilan olarak arar
app.UseStaticFiles();  // wwwroot klasorunu acar

app.UseAuthorization();

app.MapControllers();

app.Run();
