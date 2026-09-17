using AzurLaneModManager.Core;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => AppIdentity.Name);

app.Run();
