
using ServiceA.Services;
using ServiceA.Data;
using ServiceA.Soap;
using ServiceA.Authentication;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Channels;
using CoreWCF.Description;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger + JWT Authorization
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT access token."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

// JWT Configuration
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddSingleton<JwtTokenService>();

var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>() ?? new JwtSettings();

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException(
        "JWT SecretKey is not configured.");
}

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.UseSecurityTokenValidators = true;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var authorization = context.Request
                    .Headers.Authorization.ToString();

                if (authorization.StartsWith(
                    "Bearer ",
                    StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = authorization.Substring(7).Trim();
                }

                var token = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(token) &&
                    context.HttpContext.Request.Path == "/ws")
                {
                    context.Token = token.ToString();
                }

                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine(
                    "JWT AUTH FAILED: " +
                    context.Exception.Message);

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// gRPC Client - Local or Docker
builder.Services.AddGrpcClient<ServiceB.Capacity.CapacityClient>(
    options =>
    {
        var serviceBUrl =
            Environment.GetEnvironmentVariable(
                "CAPACITY_SERVICE_URL")
            ?? "http://localhost:5085";

        options.Address = new Uri(serviceBUrl);
    });

builder.Services.AddScoped<CapacityClientService>();
builder.Services.AddTransient<AvailabilitySoapService>();
builder.Services.AddSingleton<BookingRepository>();
builder.Services.AddSingleton<WebSocketConnectionManager>();

// SOAP 1.1 and WSDL
builder.Services.AddServiceModelServices()
                .AddServiceModelMetadata();

builder.Services.AddSingleton<IServiceBehavior,
    UseRequestHeadersForMetadataAddressBehavior>();

var app = builder.Build();

// Authentication
app.UseAuthentication();
app.UseAuthorization();

// WebSocket
app.UseWebSockets();

app.Use(async (context, next) =>
{
    if (context.Request.Path != "/ws")
    {
        await next();
        return;
    }

    if (context.User.Identity?.IsAuthenticated != true)
    {
        context.Response.StatusCode = 401;
        return;
    }

    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var manager = context.RequestServices
        .GetRequiredService<WebSocketConnectionManager>();

    using var webSocket =
        await context.WebSockets.AcceptWebSocketAsync();

    var connectionId = manager.AddConnection(webSocket);
    var buffer = new byte[4096];

    try
    {
        while (webSocket.State ==
            System.Net.WebSockets.WebSocketState.Open)
        {
            var result = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None);

            if (result.MessageType ==
                System.Net.WebSockets.WebSocketMessageType.Close)
            {
                break;
            }

            var message = Encoding.UTF8.GetString(
                buffer, 0, result.Count);

            string responseMessage;

            try
            {
                using var json =
                    System.Text.Json.JsonDocument.Parse(message);

                var root = json.RootElement;

                var type = root.TryGetProperty(
                    "type", out var typeElement)
                    ? typeElement.GetString()
                    : null;

                if (type == "subscribe")
                {
                    var resourceId = root.TryGetProperty(
                        "resourceId", out var resourceElement)
                        ? resourceElement.GetString()
                        : null;

                    if (string.IsNullOrWhiteSpace(resourceId))
                    {
                        responseMessage =
                            "{\"type\":\"error\",\"message\":\"resourceId is required\"}";
                    }
                    else if (!manager.Subscribe(
                        connectionId, resourceId))
                    {
                        responseMessage =
                            "{\"type\":\"error\",\"message\":\"Subscription failed\"}";
                    }
                    else
                    {
                        responseMessage =
                            System.Text.Json.JsonSerializer.Serialize(new
                            {
                                type = "ack",
                                message = "Subscription successful",
                                resourceId = resourceId
                            });
                    }
                }
                else
                {
                    responseMessage =
                        "{\"type\":\"error\",\"message\":\"Unsupported message type\"}";
                }
            }
            catch
            {
                responseMessage =
                    "{\"type\":\"error\",\"message\":\"Invalid JSON\"}";
            }

            var response = Encoding.UTF8.GetBytes(responseMessage);

            await webSocket.SendAsync(
                new ArraySegment<byte>(response),
                System.Net.WebSockets.WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }
    }
    finally
    {
        manager.RemoveConnection(connectionId);

        if (webSocket.State ==
                System.Net.WebSockets.WebSocketState.Open ||
            webSocket.State ==
                System.Net.WebSockets.WebSocketState.CloseReceived)
        {
            await webSocket.CloseAsync(
                System.Net.WebSockets.WebSocketCloseStatus.NormalClosure,
                "Connection closed",
                CancellationToken.None);
        }
    }
});

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// SOAP endpoint
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder
        .AddService<AvailabilitySoapService>(options =>
        {
            options.DebugBehavior.IncludeExceptionDetailInFaults = true;
        })
        .AddServiceEndpoint<
            AvailabilitySoapService,
            IAvailabilitySoapService>(
                new BasicHttpBinding(),
                "/AvailabilityService");
});

// Enable WSDL
var metadataBehavior =
    app.Services.GetRequiredService<ServiceMetadataBehavior>();

metadataBehavior.HttpGetEnabled = true;

app.MapControllers();

app.MapGet("/", () => "Ticket Booking Service is running.");

app.Run();
