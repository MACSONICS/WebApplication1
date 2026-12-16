using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Controllers;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Tests;

public class BooksControllerTests : IAsyncLifetime
{
    private DbContextOptions<LibraryDbContext> _dbContextOptions;
    private LibraryDbContext _context;
    private BooksController _controller;

    public Task InitializeAsync()
    {
        _dbContextOptions = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new LibraryDbContext(_dbContextOptions);
        _controller = new BooksController(_context);

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task Create_WithValidBook_AddsBookToDatabase()
    {
        var newBook = new Book
        {
            Title = "The Great Gatsby",
            Author = "F. Scott Fitzgerald",
            ISBN = "978-0-7432-7356-5",
            PublishedYear = 1925,
            Quantity = 10
        };

        var model = new BooksIndexViewModel
        {
            NewBook = newBook,
            Books = []
        };

        var result = await _controller.Create(model);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BooksController.Index), redirectResult.ActionName);

        var addedBook = await _context.Books.FirstOrDefaultAsync(b => b.Title == "The Great Gatsby");
        Assert.NotNull(addedBook);
        Assert.Equal("F. Scott Fitzgerald", addedBook.Author);
        Assert.Equal("978-0-7432-7356-5", addedBook.ISBN);
        Assert.Equal(1925, addedBook.PublishedYear);
        Assert.Equal(10, addedBook.Quantity);
    }

    [Fact]
    public async Task Create_WithInvalidData_ReturnsBadRequest()
    {
        var invalidBook = new Book
        {
            Title = "",
            Author = "",
            ISBN = "",
            PublishedYear = 999,
            Quantity = 10
        };

        var model = new BooksIndexViewModel
        {
            NewBook = invalidBook,
            Books = []
        };

        _controller.ModelState.AddModelError("Title", "The Title field is required.");
        _controller.ModelState.AddModelError("Author", "The Author field is required.");

        var result = await _controller.Create(model);

        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", viewResult.ViewName);
        Assert.False(_controller.ModelState.IsValid);
    }

    [Fact]
    public async Task Edit_WithValidBook_UpdatesBook()
    {
        var existingBook = new Book
        {
            Title = "To Kill a Mockingbird",
            Author = "Harper Lee",
            ISBN = "978-0-06-112008-4",
            PublishedYear = 1960,
            Quantity = 5
        };
        _context.Books.Add(existingBook);
        await _context.SaveChangesAsync();

        var updatedBook = new Book
        {
            Id = existingBook.Id,
            Title = "To Kill a Mockingbird (Updated)",
            Author = "Harper Lee",
            ISBN = "978-0-06-112008-4",
            PublishedYear = 1960,
            Quantity = 15
        };

        var result = await _controller.Edit(existingBook.Id, updatedBook);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BooksController.Index), redirectResult.ActionName);

        var dbBook = await _context.Books.FindAsync(existingBook.Id);
        Assert.NotNull(dbBook);
        Assert.Equal("To Kill a Mockingbird (Updated)", dbBook.Title);
        Assert.Equal(15, dbBook.Quantity);
    }

    [Fact]
    public async Task Edit_WithMismatchedId_ReturnsNotFound()
    {
        var book = new Book
        {
            Title = "1984",
            Author = "George Orwell",
            ISBN = "978-0-452-26234-2",
            PublishedYear = 1949,
            Quantity = 7
        };

        var result = await _controller.Edit(99, book);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_WithValidId_DeletesBook()
    {
        var bookToDelete = new Book
        {
            Title = "Pride and Prejudice",
            Author = "Jane Austen",
            ISBN = "978-0-14-143951-8",
            PublishedYear = 1813,
            Quantity = 3
        };
        _context.Books.Add(bookToDelete);
        await _context.SaveChangesAsync();

        var result = await _controller.DeleteConfirmed(bookToDelete.Id);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BooksController.Index), redirectResult.ActionName);

        var deletedBook = await _context.Books.FindAsync(bookToDelete.Id);
        Assert.Null(deletedBook);
    }

    [Fact]
    public async Task Delete_WithNullId_ReturnsNotFound()
    {
        var result = await _controller.Delete(null);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_WithNonexistentId_ReturnsNotFound()
    {
        var result = await _controller.DeleteConfirmed(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_WithNonexistentId_ReturnsNotFound()
    {
        var result = await _controller.DeleteConfirmed(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Index_WithNoBooks_ReturnsEmptyList()
    {
        var result = await _controller.Index(null);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BooksIndexViewModel>(viewResult.Model);
        Assert.Empty(model.Books);
    }

    [Fact]
    public async Task Index_WithMultipleBooks_ReturnsOrderedByTitle()
    {
        _context.Books.AddRange(
            new Book { Title = "Zebra Book", Author = "Author Z", ISBN = "ISBN1", PublishedYear = 2000, Quantity = 1 },
            new Book { Title = "Apple Book", Author = "Author A", ISBN = "ISBN2", PublishedYear = 2001, Quantity = 2 },
            new Book { Title = "Banana Book", Author = "Author B", ISBN = "ISBN3", PublishedYear = 2002, Quantity = 3 }
        );
        await _context.SaveChangesAsync();

        var result = await _controller.Index(null);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BooksIndexViewModel>(viewResult.Model);
        Assert.Equal(3, model.Books.Count);
        Assert.Equal("Apple Book", model.Books[0].Title);
        Assert.Equal("Banana Book", model.Books[1].Title);
        Assert.Equal("Zebra Book", model.Books[2].Title);
    }

    [Fact]
    public async Task Index_WithSearchTerm_ReturnsMatchingBooks()
    {
        _context.Books.AddRange(
            new Book { Title = "The Hobbit", Author = "J.R.R. Tolkien", ISBN = "ISBN1", PublishedYear = 1937, Quantity = 5 },
            new Book { Title = "The Lord of the Rings", Author = "J.R.R. Tolkien", ISBN = "ISBN2", PublishedYear = 1954, Quantity = 8 },
            new Book { Title = "Harry Potter", Author = "J.K. Rowling", ISBN = "ISBN3", PublishedYear = 1998, Quantity = 10 }
        );
        await _context.SaveChangesAsync();

        var result = await _controller.Index("Tolkien");

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BooksIndexViewModel>(viewResult.Model);
        Assert.Equal(2, model.Books.Count);
        Assert.All(model.Books, b => Assert.Contains("Tolkien", b.Author));
    }

    [Fact]
    public async Task Edit_GetWithValidId_ReturnsEditView()
    {
        var book = new Book
        {
            Title = "The Catcher in the Rye",
            Author = "J.D. Salinger",
            ISBN = "978-0-316-76948-0",
            PublishedYear = 1951,
            Quantity = 4
        };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var result = await _controller.Edit(book.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Book>(viewResult.Model);
        Assert.Equal(book.Id, model.Id);
        Assert.Equal("The Catcher in the Rye", model.Title);
    }

    [Fact]
    public async Task Edit_GetWithNonexistentId_ReturnsNotFound()
    {
        var result = await _controller.Edit(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_GetWithValidId_ReturnsDeleteConfirmationView()
    {
        var book = new Book
        {
            Title = "Brave New World",
            Author = "Aldous Huxley",
            ISBN = "978-0-06-085052-4",
            PublishedYear = 1932,
            Quantity = 2
        };
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var result = await _controller.Delete(book.Id);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Book>(viewResult.Model);
        Assert.Equal(book.Id, model.Id);
        Assert.Equal("Brave New World", model.Title);
    }

    [Fact]
    public async Task Delete_GetWithNonexistentId_ReturnsNotFound()
    {
        var result = await _controller.Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }
}
