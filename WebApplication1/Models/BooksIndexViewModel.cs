namespace WebApplication1.Models;

public class BooksIndexViewModel
{
    public string? SearchTerm { get; set; }

    public Book NewBook { get; set; } = new();

    public List<Book> Books { get; set; } = [];
}
