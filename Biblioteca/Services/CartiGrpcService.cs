using BibliotecaGrpc;
using Grpc.Core;

namespace Biblioteca.Services;

public class CartiGrpcService(CartiCsv csv) : Carti.CartiBase
{
    // C2: gRPC unar = o singură tavă cu toate cărțile
    public override Task<CartiReply> GetCarti(CartiRequest request, ServerCallContext context)
    {
        var reply = new CartiReply();
        reply.Carti.AddRange(csv.Primele(request.Count).Select(ToMessage));
        return Task.FromResult(reply);
    }

    // C3: gRPC streaming = cărțile pleacă una câte una, pe bandă
    public override async Task StreamCarti(CartiRequest request,
        IServerStreamWriter<Carte> responseStream, ServerCallContext context)
    {
        foreach (var c in csv.Primele(request.Count))
            await responseStream.WriteAsync(ToMessage(c));
    }

    private static Carte ToMessage(CarteDto c) => new()
    {
        Title = c.Title,
        AuthorFirstName = c.AuthorFirstName,
        AuthorLastName = c.AuthorLastName,
        Genre = c.Genre,
        Price = c.Price,
        Year = c.Year,
        Description = c.Description
    };
}