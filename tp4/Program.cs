using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp2.Data;
using tp2.Repositories;
using tp2.Models;
using tp2.Services;

var builder = WebApplication.CreateBuilder(args);

// I.7 : on force la validation des durées de vie dans tous les environnements
// (un singleton qui capture un service scoped fait échouer le démarrage).
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<RentalRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IMovieService, MovieService>(); // Q5 : jamais Singleton (captive dependency)
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection2")));

builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(builder.Configuration.GetConnectionString("MongoDb")
        ?? throw new InvalidOperationException("La connexion MongoDb doit être configurée.")));
builder.Services.AddSingleton<IMongoCollection<MovieReview>>(services =>
    services.GetRequiredService<IMongoClient>()
        .GetDatabase(builder.Configuration["MongoDb:Database"]
            ?? throw new InvalidOperationException("La base MongoDB doit être configurée."))
        .GetCollection<MovieReview>("movieReviews"));

var app = builder.Build();


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
