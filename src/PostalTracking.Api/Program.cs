var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Postal Tracking API - Setup Phase (Week 1-3)");

app.Run();
