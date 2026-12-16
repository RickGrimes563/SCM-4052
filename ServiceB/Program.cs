
var builder = WebApplication.CreateBuilder(args);

var port = int.TryParse(
    Environment.GetEnvironmentVariable("PORT"),
    out var configuredPort)
    ? configuredPort
    : 5085;

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(
        port,
        listenOptions =>
        {
            listenOptions.Protocols =
                Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
        });
});

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<ServiceB.CapacityGrpcService>();

app.MapGet("/", () => "Ticket Capacity Service is running.");

app.Run();
