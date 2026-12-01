using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;

namespace Biblioteca.Controllers
{
    public class OrdersController : Controller
    {
        private readonly LibraryContext _context;

        public OrdersController(LibraryContext context)
        {
            _context = context;
        }

        // GET: Orders
        public async Task<IActionResult> Index(int? customerId)
        {
            ViewData["CustomerId"] = new SelectList(
                _context.Customer.OrderBy(c => c.Name).ToList(),
                "CustomerID",
                "Name",
                customerId);

            var orders = _context.Order
                .Include(o => o.Book)
                .Include(o => o.Customer)
                .AsNoTracking()
                .AsQueryable();

            if (customerId.HasValue)
            {
                orders = orders.Where(o => o.CustomerID == customerId.Value);
            }

            orders = orders.OrderByDescending(o => o.OrderDate);

            return View(await orders.ToListAsync());
        }

        private void PopulateOrderDropdowns(object? selectedBook = null, object? selectedCustomer = null)
        {
            ViewData["BookID"] = new SelectList(
                _context.Book.OrderBy(b => b.Title).ToList(),
                "ID",
                "Title",
                selectedBook);

            ViewData["CustomerID"] = new SelectList(
                _context.Customer.OrderBy(c => c.Name).ToList(),
                "CustomerID",
                "Name",
                selectedCustomer);
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Order
                .Include(o => o.Book)
                .Include(o => o.Customer)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            PopulateOrderDropdowns();
            return View(new Order { OrderDate = DateTime.Today });
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BookID,CustomerID,OrderDate")] Order order)
        {
            if (ModelState.IsValid)
            {
                _context.Add(order);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateOrderDropdowns(order.BookID, order.CustomerID);
            return View(order);
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Order.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            PopulateOrderDropdowns(order.BookID, order.CustomerID);
            return View(order);
        }

        // POST: Orders/Edit/5
        [HttpPost, ActionName("Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var orderToUpdate = await _context.Order.FirstOrDefaultAsync(o => o.OrderID == id);
            if (orderToUpdate == null)
            {
                return NotFound();
            }

            if (await TryUpdateModelAsync(
                orderToUpdate,
                "",
                o => o.BookID, o => o.CustomerID, o => o.OrderDate))
            {
                try
                {
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError("", "Nu s-au putut salva modificările comenzii.");
                }
            }

            PopulateOrderDropdowns(orderToUpdate.BookID, orderToUpdate.CustomerID);
            return View(orderToUpdate);
        }

        // GET: Orders/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Order
                .Include(o => o.Book)
                .Include(o => o.Customer)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Order.FindAsync(id);
            if (order != null)
            {
                _context.Order.Remove(order);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}