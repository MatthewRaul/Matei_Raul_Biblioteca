using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class OrdersController : Controller
{
    private readonly LibraryContext _context;
    public OrdersController(LibraryContext context) { _context = context; }

    // GET: Orders?customerId=3
    public async Task<IActionResult> Index(int? customerId)
    {
        ViewData["CustomerFilter"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name), "CustomerID", "Name", customerId);

        var orders = _context.Order.AsQueryable();
        if (customerId != null)
            orders = orders.Where(o => o.CustomerID == customerId);

        var rows = await orders
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new OrderListItem(o.OrderID, o.Customer.Name, o.Book.Title, o.OrderDate))
            .ToListAsync();
        return View(rows);
    }

    // GET: Orders/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var order = await _context.Order.Include(o => o.Customer).Include(o => o.Book)
            .AsNoTracking().FirstOrDefaultAsync(o => o.OrderID == id);
        if (order == null) return NotFound();
        return View(order);
    }

    // GET: Orders/Create
    public IActionResult Create()
    {
        var vm = new OrderFormViewModel { OrderDate = DateTime.Today };
        LoadLookups(vm);
        return View(vm);
    }

    // POST: Orders/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderFormViewModel vm)
    {
        if (!ModelState.IsValid) { LoadLookups(vm); return View(vm); }

        _context.Order.Add(new Order
        {
            CustomerID = vm.CustomerID!.Value,
            BookID = vm.BookID!.Value,
            OrderDate = vm.OrderDate
        });
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Orders/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var order = await _context.Order.FindAsync(id);
        if (order == null) return NotFound();

        var vm = new OrderFormViewModel
        {
            OrderID = order.OrderID,
            CustomerID = order.CustomerID,
            BookID = order.BookID,
            OrderDate = order.OrderDate
        };
        LoadLookups(vm);
        return View(vm);
    }

    // POST: Orders/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrderFormViewModel vm)
    {
        if (id != vm.OrderID) return NotFound();
        if (!ModelState.IsValid) { LoadLookups(vm); return View(vm); }

        var order = await _context.Order.FindAsync(id);
        if (order == null) return NotFound();

        order.CustomerID = vm.CustomerID!.Value;
        order.BookID = vm.BookID!.Value;
        order.OrderDate = vm.OrderDate;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Orders/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var order = await _context.Order.Include(o => o.Customer).Include(o => o.Book)
            .AsNoTracking().FirstOrDefaultAsync(o => o.OrderID == id);
        if (order == null) return NotFound();
        return View(order);
    }

    // POST: Orders/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await _context.Order.FindAsync(id);
        if (order != null) _context.Order.Remove(order);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadLookups(OrderFormViewModel vm)
    {
        ViewData["CustomerID"] = new SelectList(
            _context.Customer.OrderBy(c => c.Name), "CustomerID", "Name", vm.CustomerID);
        ViewData["BookID"] = new SelectList(
            _context.Book.OrderBy(b => b.Title), "ID", "Title", vm.BookID);
    }
}