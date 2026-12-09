using System.Globalization;

namespace Biblioteca.Services;

public record CarteDto(string Title, string AuthorFirstName, string AuthorLastName,
                       string Genre, double Price, int Year, string Description);

// Citește o singură dată cele 10.000 de cărți și le ține în memorie.
public class CartiCsv
{
    public IReadOnlyList<CarteDto> Toate { get; }

    public CartiCsv(IWebHostEnvironment env)
    {
        var path = Path.Combine(env.ContentRootPath, "Data", "carti_10000.csv");
        Toate = File.ReadLines(path)
            .Skip(1)                                  // sărim peste rândul cu titlurile coloanelor
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(Parse)
            .ToList();
    }

    public IEnumerable<CarteDto> Primele(int n) => Toate.Take(Math.Clamp(n, 1, Toate.Count));

    private static CarteDto Parse(string line)
    {
        // Primele 6 coloane nu au virgule; ultima (descrierea) e între ghilimele.
        var p = line.Split(',', 7);
        return new CarteDto(p[0], p[1], p[2], p[3],
            double.Parse(p[4], CultureInfo.InvariantCulture),
            int.Parse(p[5]),
            p[6].Trim('"'));
    }
}