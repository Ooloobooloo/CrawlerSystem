using Microsoft.EntityFrameworkCore;
using ServiceProcessor.Data;
using ServiceProcessor.Services;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddHostedService<CurlWorker>();

var host = builder.Build();
host.Run();