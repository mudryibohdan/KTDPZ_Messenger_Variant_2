using Lab_2_Messenger.Hubs;
using Lab_2_Messenger.Services;
using Lab_2_Messenger.Storage;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var dbPath = builder.Configuration["MESSENGER_DB"]
    ?? Environment.GetEnvironmentVariable("MESSENGER_DB")
    ?? Path.Combine(builder.Environment.ContentRootPath, "messenger.db");
builder.Services.AddDbContext<MessengerDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<IMessengerStore, SqliteMessengerStore>();
builder.Services.AddSingleton<MessageQueue>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddScoped<StatusService>();
builder.Services.AddScoped<IStatusNotifier, SignalRStatusNotifier>();
builder.Services.AddHostedService<DeliveryBackgroundService>();

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MessengerDbContext>();
    db.Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.MapControllers();
app.MapHub<StatusHub>("/hubs/status");

app.MapGet("/api", () => Results.Ok(new
{
    service = "Lab 2 Messenger — Variant 2",
    ui = "/",
    endpoints = new[] { "POST /users", "GET /users", "POST /messages", "GET /conversations/{id}/messages" }
}));

var port = builder.Configuration["MESSENGER_PORT"]
    ?? Environment.GetEnvironmentVariable("MESSENGER_PORT")
    ?? "5050";
if (port != "0")
{
    app.Urls.Add($"http://localhost:{port}");
    Console.WriteLine($"Messenger API listening on http://localhost:{port}");
}
app.Run();

public partial class Program;
