using Nexus.Infrastructure;
using Nexus.Infrastructure.Logging;

var builder = WebApplication.CreateSlimBuilder(args);

// Default port differs from the Api so both can run locally; override with ASPNETCORE_URLS.
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://127.0.0.1:5100");

builder.Services.AddNexusLogging(builder.Environment, "Nexus.Worker");
builder.Services.AddPersistence();

var app = builder.Build();

app.MapHealthEndpoints();

app.Run();
