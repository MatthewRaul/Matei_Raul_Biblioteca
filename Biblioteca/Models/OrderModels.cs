using System.ComponentModel.DataAnnotations;

namespace Biblioteca.Models;

public record OrderListItem(int OrderID, string Customer, string Book, DateTime OrderDate);

public class OrderFormViewModel
{
    public int OrderID { get; set; }

    [Required]
    public int? CustomerID { get; set; }

    [Required]
    public int? BookID { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime OrderDate { get; set; } = DateTime.Today;
}