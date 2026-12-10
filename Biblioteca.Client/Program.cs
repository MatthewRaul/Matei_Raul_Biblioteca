using System.Diagnostics;
using System.Text;
using System.Text.Json;
using BibliotecaGrpc;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = Encoding.UTF8;

const string Address = "https://localhost:7080";
const int ReaderId = 5;
const int TestReaderId = 900;
const int Repetari = 20;

using var channel = GrpcChannel.ForAddress(Address);
var client = new Recommender.RecommenderClient(channel);
var carti = new Carti.CartiClient(channel);
using var http = new HttpClient { BaseAddress = new Uri(Address) };
int[] Volume = [10, 100, 1000, 10000];

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 Unary · 2 Server streaming · 3 Client streaming · 4 gRPC vs REST · 5 Volum ales · 0 Ieșire");
    Console.Write("> ");
    var choice = Console.ReadLine();
    try
    {
        switch (choice)
        {
            case "1": await Unary(); break;
            case "2": await ServerStreaming(); break;
            case "3": await ClientStreaming(); break;
            case "4": await Benchmark(); break;
            case "5": await VolumAles(); break;
            case "0": return;
        }
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"RpcException: {ex.StatusCode} · {ex.Status.Detail}");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Serverul nu răspunde: {ex.Message}");
    }
}

async Task Unary()
{
    var reply = await client.RecommendAsync(new RecommendRequest { ReaderId = ReaderId, Top = 50 });
    foreach (var b in reply.Books)
        Console.WriteLine($"{b.BookId,3}  {b.Title,-40} {b.Score,5:0.00}  {b.Label}");
}

async Task ServerStreaming()
{
    using var call = client.StreamRecommendations(new RecommendRequest { ReaderId = ReaderId });
    await foreach (var b in call.ResponseStream.ReadAllAsync())
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {b.Title,-40} {b.Score,5:0.00}");
}

async Task ClientStreaming()
{
    int me = TestReaderId;
    var ratings = new[] { (999, 4) };

    using var call = client.RateBooks();
    foreach (var (book, stars) in ratings)
        await call.RequestStream.WriteAsync(
            new RatingInput { ReaderId = me, BookId = book, Stars = stars });
    await call.RequestStream.CompleteAsync();

    RateSummary s = await call.ResponseAsync;
    Console.WriteLine($"Salvate: {s.Saved} · Respinse: {s.Rejected} · Media: {s.Average:0.00}");
}

async Task<(double ms, long bytes)> MasoaraRest(int n)
{
    var sw = Stopwatch.StartNew();
    var body = await http.GetByteArrayAsync($"/api/bench/carti?n={n}");
    var lista = JsonSerializer.Deserialize<List<CarteJson>>(body, JsonSerializerOptions.Web)!;
    sw.Stop();
    return (sw.Elapsed.TotalMilliseconds, body.Length);
}

async Task<(double ms, long bytes)> MasoaraUnar(int n)
{
    var sw = Stopwatch.StartNew();
    var reply = await carti.GetCartiAsync(new CartiRequest { Count = n });
    sw.Stop();
    return (sw.Elapsed.TotalMilliseconds, reply.CalculateSize() + 5);
}

async Task<(double ms, long bytes)> MasoaraStream(int n)
{
    long bytes = 0;
    var sw = Stopwatch.StartNew();
    using var call = carti.StreamCarti(new CartiRequest { Count = n });
    await foreach (var c in call.ResponseStream.ReadAllAsync())
        bytes += c.CalculateSize() + 5;
    sw.Stop();
    return (sw.Elapsed.TotalMilliseconds, bytes);
}

async Task<(double ms, long bytes)> Masoara(Func<int, Task<(double ms, long bytes)>> f, int n)
{
    await f(n);
    var timpi = new List<double>();
    long bytes = 0;
    for (int i = 0; i < Repetari; i++)
    {
        var r = await f(n);
        timpi.Add(r.ms);
        bytes = r.bytes;
    }
    timpi.Sort();
    return (timpi[timpi.Count / 2], bytes);
}

string Fmt((double ms, long bytes) r) => $"{r.ms,9:0.00} ms {r.bytes,10:N0} B";

async Task Benchmark()
{
    Console.WriteLine($"{"Volum",6} | {"C1 REST + JSON",-24} | {"C2 gRPC unar",-24} | {"C3 gRPC streaming",-24}");
    foreach (var n in Volume)
    {
        var c1 = await Masoara(MasoaraRest, n);
        var c2 = await Masoara(MasoaraUnar, n);
        var c3 = await Masoara(MasoaraStream, n);
        Console.WriteLine($"{n,6} | {Fmt(c1)} | {Fmt(c2)} | {Fmt(c3)}");
    }
}

async Task VolumAles()
{
    Console.Write("Câte cărți (1–10000)? ");
    if (!int.TryParse(Console.ReadLine(), out var n) || n < 1 || n > 10000)
    {
        Console.WriteLine("Scrie un număr între 1 și 10000.");
        return;
    }

    var c1 = await Masoara(MasoaraRest, n);
    var c2 = await Masoara(MasoaraUnar, n);
    var c3 = await Masoara(MasoaraStream, n);

    Console.WriteLine($"C1 REST + JSON    : {Fmt(c1)}");
    Console.WriteLine($"C2 gRPC unar      : {Fmt(c2)}");
    Console.WriteLine($"C3 gRPC streaming : {Fmt(c3)}");

    var castigator = new[] { ("C1 REST + JSON", c1.ms), ("C2 gRPC unar", c2.ms), ("C3 gRPC streaming", c3.ms) }
        .MinBy(x => x.Item2);
    Console.WriteLine($"Cel mai rapid la {n} cărți: {castigator.Item1}");
}

record CarteJson(string Title, string AuthorFirstName, string AuthorLastName,
                 string Genre, double Price, int Year, string Description);