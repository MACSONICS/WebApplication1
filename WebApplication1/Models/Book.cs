using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

public class Book
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a book title.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the author's name.")]
    [StringLength(100)]
    public string Author { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an ISBN.")]
    [StringLength(20)]
    [Display(Name = "ISBN")]
    public string ISBN { get; set; } = string.Empty;

    [Range(1000, 9999, ErrorMessage = "Enter a valid four-digit publication year.")]
    [Display(Name = "Published Year")]
    public int PublishedYear { get; set; }

    [Range(0, 100000, ErrorMessage = "Quantity must be between 0 and 100,000.")]
    public int Quantity { get; set; }
}
