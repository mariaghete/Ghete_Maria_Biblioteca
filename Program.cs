using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<LibraryContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<RecommenderTrainer>();

builder.Services.AddPredictionEnginePool<BookRating, BookRatingPrediction>()
    .FromFile(modelName: "BookRecommender",
              filePath: "MLModels/BookRecommender.zip",
              watchForChanges: true);

builder.Services.AddPredictionEnginePool<BookGenreInput, BookGenrePrediction>()
    .FromFile(modelName: "GenreClassifier",
              filePath: "MLModels/GenreClassifier.zip",
              watchForChanges: true);
builder.Services.AddGrpc();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapGet("/api/v2/readers/{id:int}/recommendations",
    async (int id, int? top, LibraryContext db,
           PredictionEnginePool<BookRating, BookRatingPrediction> pool) =>
{
    const int minRatingsForPersonal = 20; // <-- actualizezi după ce vezi rezultatul din Biblioteca.ML.Training
    var n = Math.Clamp(top ?? 5, 1, 20);

    var rated = await db.Rating
        .Where(r => r.ReaderId == id)
        .Select(r => r.BookID)
        .ToListAsync();

    var candidates = await db.Book
        .AsNoTracking()
        .Where(b => !rated.Contains(b.ID))
        .Select(b => new { b.ID, b.Title })
        .ToListAsync();

    var recs = new List<RecommendationDto>();

    if (rated.Count >= minRatingsForPersonal)
    {
        recs = candidates
            .Select(b => new RecommendationDto(
                b.ID,
                b.Title,
                pool.Predict("BookRecommender", new BookRating { UserId = id, BookId = b.ID }).Score,
                false,
                $"MatrixFactorization (evaluări cititor: {rated.Count} >= {minRatingsForPersonal})"))
            .Where(r => !float.IsNaN(r.Score))
            .OrderByDescending(r => r.Score)
            .Take(n)
            .ToList();
    }

    if (recs.Count == 0)
    {
        var methodLabel = $"Regula R1 - Cele mai populare (evaluări cititor: {rated.Count} < {minRatingsForPersonal})";

        var popularityStats = await db.Rating
            .AsNoTracking()
            .GroupBy(r => r.BookID)
            .Select(g => new
            {
                BookId = g.Key,
                Count = g.Count(),
                Avg = g.Average(x => (double)x.Stars)
            })
            .ToListAsync();

        var booksById = candidates.ToDictionary(b => b.ID, b => b.Title);

        recs = popularityStats
            .Where(s => booksById.ContainsKey(s.BookId))
            .OrderByDescending(s => s.Count)
            .ThenByDescending(s => s.Avg)
            .Take(n)
            .Select(s => new RecommendationDto(
                s.BookId,
                booksById[s.BookId],
                (float)s.Avg,
                true,
                methodLabel))
            .ToList();
    }

    return TypedResults.Ok(recs);
})
.WithTags("Recomandări");

app.MapGet("/api/v2/books/suggest-genre",
    (string? title, string? description, PredictionEnginePool<BookGenreInput, BookGenrePrediction> pool) =>
{
    if (string.IsNullOrWhiteSpace(description))
        return Results.BadRequest(new { message = "Descrierea este necesară." });

    try
    {
        var pred = pool.Predict("GenreClassifier", new BookGenreInput
        {
            Title = title ?? string.Empty,
            Description = description,
            Genre = string.Empty
        });
        var confidence = pred.Score is { Length: > 0 } ? pred.Score.Max() : 0f;

        return Results.Ok(new
        {
            description,
            suggestedGenre = pred.PredictedGenre,
            confidence
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.WithTags("Recomandări");
app.MapMcp("/mcp");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapGrpcService<RecommenderGrpcService>();
app.Run();