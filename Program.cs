using BugTracker.Data;
using BugTracker.ErrorHandling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

var frontend = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "frontend"));

app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontend });
app.UseStaticFiles(new StaticFileOptions { FileProvider = frontend });

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.Run();