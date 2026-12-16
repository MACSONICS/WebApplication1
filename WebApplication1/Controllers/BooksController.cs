using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

public class BooksController(LibraryDbContext context) : Controller
{
    public async Task<IActionResult> Index(string? searchTerm)
    {
        var books = context.Books.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            books = books.Where(book => book.Title.Contains(term) || book.Author.Contains(term));
        }

        var model = new BooksIndexViewModel
        {
            SearchTerm = searchTerm,
            Books = await books.OrderBy(book => book.Title).ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BooksIndexViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Books = await context.Books.OrderBy(book => book.Title).ToListAsync();
            return View("Index", model);
        }

        context.Books.Add(model.NewBook);
        await context.SaveChangesAsync();
        TempData["StatusMessage"] = "Book added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var book = await context.Books.FindAsync(id.Value);
        return book is null ? NotFound() : View(book);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Author,ISBN,PublishedYear,Quantity")] Book book)
    {
        if (id != book.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(book);
        }

        context.Update(book);
        await context.SaveChangesAsync();
        TempData["StatusMessage"] = "Book updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var book = await context.Books.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id.Value);
        return book is null ? NotFound() : View(book);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var book = await context.Books.FindAsync(id);
        if (book is null)
        {
            return NotFound();
        }

        context.Books.Remove(book);
        await context.SaveChangesAsync();
        TempData["StatusMessage"] = "Book deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
