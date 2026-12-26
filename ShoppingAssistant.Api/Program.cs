using ShoppingAssistant.Features.RunList;
using ShoppingAssistant.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<Options>(builder.Configuration.GetSection("Web"));
builder.Services
    .AddInfrastructure(builder.Configuration)
    .AddRunListFeature();

var app = builder.Build();
app.MapRunListEndpoint();
app.Run();

public partial class Program;
