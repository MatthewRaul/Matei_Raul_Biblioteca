using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Api;
using Microsoft.Extensions.AI;
using OllamaSharp;
using Scalar.AspNetCore;
using Biblioteca.Models;
using Microsoft.Extensions.ML;
using Biblioteca.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("BibliotecaContext") ?? throw new InvalidOperationException("Connection string 'LibraryContext' not found.");

builder.Services.AddDbContext<LibraryContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddControllersWithViews();

builder.Services.AddValidation();
builder.Services.AddOpenApi();
IChatClient chat = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");
builder.Services.AddChatClient(chat);

builder.Services
    .AddPredictionEnginePool<BookRating, BookRatingPrediction>()
    .FromFile(modelName: "BookRecommender",
              filePath: "MLModels/BookRecommender.zip",
              watchForChanges: true);
builder.Services.AddScoped<RecommenderTrainer>();

builder.Services
    .AddPredictionEnginePool<BookText, GenrePrediction>()
    .FromFile(modelName: "GenreClassifier",
              filePath: "MLModels/GenreClassifier.zip",
              watchForChanges: true);

builder.Services.AddGrpc();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddSingleton<CartiCsv>();

builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(
    new OllamaApiClient(new Uri("http://localhost:11434"), "embeddinggemma"));
builder.Services.AddSingleton<DocumentIndex>();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();
app.MapLibraryApi();
app.MapGrpcService<RecommenderGrpcService>();
app.MapGrpcService<CartiGrpcService>();

// C1: REST + JSON
app.MapGet("/api/bench/carti", (int n, CartiCsv csv) => TypedResults.Ok(csv.Primele(n)))
   .WithTags("Proiect · gRPC vs REST");
app.MapMcp("/mcp");

app.MapGet("/api/v2/readers/{id:int}/recommendations",
    async (int id, int? top, RecommendationService service, CancellationToken ct) =>
    {
        var list = await service.RecommendAsync(id, top ?? 5, ct);
        return TypedResults.Ok(list.Select(r =>
            new RecommendationDto(r.BookId, r.Title, r.Score, r.Fallback)));
    })
.WithTags("Recomandări");

app.MapPost("/api/v2/books/{id:int}/pitch", async (int id, LibraryContext db, IChatClient ai) =>
{
    var b = await db.Book.Include(x => x.Author).Include(x => x.Genre)
        .FirstOrDefaultAsync(x => x.ID == id);
    if (b is null) return Results.NotFound();

    List<ChatMessage> messages =
    [
        new(ChatRole.System, "Ești bibliotecar. Răspunde în română, în cel mult 2 propoziții."),
        new(ChatRole.User, $"Recomandă „{b.Title}” de {b.Author?.FullName} " +
                           $"({b.Genre?.Name}). Descriere: {b.Description}")
    ];

    ChatResponse r = await ai.GetResponseAsync(messages);
    return Results.Ok(new { b.Title, Pitch = r.Text });
});

app.MapGet("/api/v2/ask", async (string q, IChatClient ai) =>
    (await ai.GetResponseAsync(q)).Text);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    db.Database.Migrate();
    LibrarySeed.Seed(db);
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    var index = app.Services.GetRequiredService<DocumentIndex>();
    await index.BuildAsync(db, Path.Combine(app.Environment.ContentRootPath, "Docs", "regulament.md"));
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "start",
    pattern: "start",
    defaults: new { controller = "Home", action = "Index" })
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();