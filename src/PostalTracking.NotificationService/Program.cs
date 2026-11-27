var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Postal Tracking Notification Service - Setup Phase (Week 1-3)");

app.Run();
