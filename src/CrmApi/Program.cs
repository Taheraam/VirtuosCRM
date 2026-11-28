using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using CrmApi.Data;
using CrmApi.Soap;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// 1. Database configuration (SQLite by default, SQL Server via config toggle)
var provider = builder.Configuration.GetValue<string>("DatabaseProvider") ?? "Sqlite";
builder.Services.AddDbContext<CrmDbContext>(options =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    }
    else
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=crm.db");
    }
});

// 2. REST API + Swagger + CORS
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "CRM Connector Lab API",
        Version = "v1",
        Description = "ASP.NET Core REST + CoreWCF SOAP API backed by EF Core"
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebFrontend", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// 3. CoreWCF SOAP service + WSDL metadata
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();
builder.Services.AddSingleton<CrmSoapService>();

var app = builder.Build();

// Ensure schema exists and seed demo data on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
    await db.Database.EnsureCreatedAsync();

    if (app.Configuration.GetValue<bool>("SeedSampleData", true))
    {
        await DbSeeder.SeedAsync(db);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowWebFrontend");

// Serve src/Web directly if present so `dotnet run` gives an immediate UI at /
var webDir = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "Web"));
if (Directory.Exists(webDir))
{
    var fileProvider = new PhysicalFileProvider(webDir);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = fileProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = fileProvider });
}

app.MapControllers();

var serverAddresses = app.Services
    .GetService<IServer>()?
    .Features.Get<IServerAddressesFeature>()?
    .Addresses;

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<CrmSoapService>(serviceOptions =>
    {
        // WebApplicationFactory (TestServer) has no bound Kestrel addresses;
        // provide a fallback HTTP base address so CoreWCF can build its dispatcher.
        if (serverAddresses is null || serverAddresses.Count == 0)
        {
            serviceOptions.BaseAddresses.Add(new Uri("http://localhost"));
        }
    });
    serviceBuilder.AddServiceEndpoint<CrmSoapService, ICrmSoapService>(
        new BasicHttpBinding(),
        "/soap/CrmService.svc");

    var metadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    metadataBehavior.HttpGetEnabled = true;
});

app.Run();

public partial class Program { }
