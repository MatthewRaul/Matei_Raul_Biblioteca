namespace Biblioteca.Models;

public record AuthorBookRow(string Title, string Genre, decimal Price, int Orders);

public class AuthorDetailsViewModel
{
    public int ID { get; set; }
    public string FullName { get; set; } = "";
    public List<AuthorBookRow> Books { get; set; } = [];
    public int TotalOrders { get; set; }
    public decimal? AveragePrice { get; set; } // [V4] B1
}