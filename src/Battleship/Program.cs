using Battleship;
using Battleship.Data;
using Battleship.Middleware;
using Battleship.Services;
using Battleship.Services.Randomness;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(opts => AppJson.Configure(opts.JsonSerializerOptions));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("BattleshipDb")
    ?? "Data Source=battleship.db";
builder.Services.AddDbContext<BattleshipDbContext>(opt => opt.UseSqlite(connectionString));

builder.Services.AddSingleton<IGameStore, InMemoryGameStore>();
builder.Services.AddSingleton<IRandomProviderFactory, RandomProviderFactory>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISummaryRepository, SummaryRepository>();
builder.Services.AddScoped<IGameService, GameService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BattleshipDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve the static client (wwwroot/index.html) from the same origin as the API.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseMiddleware<DomainExceptionMiddleware>();
app.MapControllers();

app.Run();

public partial class Program { }
