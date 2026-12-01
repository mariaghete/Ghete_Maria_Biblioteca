using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;

namespace Biblioteca.Controllers
{
    public class BooksController : Controller
    {
        private readonly LibraryContext _context;
        private readonly ILogger<BooksController> _logger;

        public BooksController(LibraryContext context, ILogger<BooksController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Books
       public async Task<IActionResult> Index(string? sortOrder, string? currentFilter,
                                       string? searchString, int? pageNumber)
{
    ViewData["CurrentSort"] = sortOrder;
    ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
    ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";

    if (searchString != null) pageNumber = 1;
    else searchString = currentFilter;
    ViewData["CurrentFilter"] = searchString;

    var books = _context.Book.AsQueryable();

    if (!string.IsNullOrEmpty(searchString))
        books = books.Where(b => b.Title.Contains(searchString));

    books = sortOrder switch
    {
        "title"      => books.OrderBy(b => b.Title),
        "title_desc" => books.OrderByDescending(b => b.Title),
        "price"      => books.OrderBy(b => b.Price),
        "price_desc" => books.OrderByDescending(b => b.Price),
        _            => books.OrderByDescending(b => b.Price)
    };

    var rows = books.Select(b => new BookListItem(
        b.ID,
        b.Title,
        b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
        b.Genre != null ? b.Genre.Name : "",
        b.Price,
        b.Orders.Count));

    const int pageSize = 6;
    return View(await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize));
}

        // GET: Books/Details/5
       // GET: Books/Details/5
public async Task<IActionResult> Details(int? id)
{
    if (id == null)
    {
        return NotFound();
    }

    var book = await _context.Book
        .Include(b => b.Author)
        .Include(b => b.Genre)
        .Include(b => b.Orders)
            .ThenInclude(o => o.Customer)
        .AsNoTracking()
        .FirstOrDefaultAsync(m => m.ID == id);

    if (book == null)
    {
        return NotFound();
    }

    return View(book);
}

        // GET: Books/Create
        public IActionResult Create()
        {
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID");
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID");
            return View();
        }

        // POST: Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
        {
            if (ModelState.IsValid)
            {
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID", book.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID", book.GenreID);
            return View(book);
        }

        // GET: Books/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Book.FindAsync(id);
            if (book == null)
            {
                return NotFound();
            }
            ViewData["AuthorID"] = new SelectList(_context.Author, "ID", "ID", book.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre, "ID", "ID", book.GenreID);
            return View(book);
        }

        // APĂRAREA 3: [Bind] pe parametru
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ID,Title,Price,AuthorID,GenreID")] Book book)
        {
            if (id != book.ID) return NotFound();
            if (ModelState.IsValid)
            {
                _context.Update(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
           ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName");
ViewData["GenreID"]  = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name");
          
            return View(book);
        }

        // GET: Books/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Book
                .Include(b => b.Author)
                .Include(b => b.Genre)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // POST: Books/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Book.FindAsync(id);
            if (book != null)
            {
                _context.Book.Remove(book);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool BookExists(int id)
        {
            return _context.Book.Any(e => e.ID == id);
        }
    }
}