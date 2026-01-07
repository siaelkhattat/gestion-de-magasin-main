using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;

namespace gestion_de_magasin.Areas.StockManager.Controllers
{
    [Area("StockManager")]
    [Authorize(Roles = "StockManager,Admin,Gerant")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: StockManager/Dashboard
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            
            // Total items in stock
            var totalItems = await _context.Articles
                .Where(a => a.EstActif)
                .SumAsync(a => a.Stock);

            // Low stock alerts
            var lowStockItems = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif && a.Stock <= a.StockMinimum)
                .OrderBy(a => a.Stock)
                .ToListAsync();

            // Reserved items for online orders
            var reservedItems = await _context.StockReservations
                .Include(sr => sr.Article)
                .Where(sr => sr.Status == ReservationStatus.Active)
                .SumAsync(sr => sr.QuantiteReservee);

            // Pending purchase orders
            var pendingOrders = await _context.PurchaseOrders
                .Include(po => po.Fournisseur)
                .Where(po => po.Status == PurchaseOrderStatus.EnAttente || 
                            po.Status == PurchaseOrderStatus.Confirmee)
                .CountAsync();

            // Recent stock movements
            var recentMovements = await _context.StockMovements
                .Include(sm => sm.Article)
                .OrderByDescending(sm => sm.DateMovement)
                .Take(10)
                .ToListAsync();

            ViewBag.TotalItems = totalItems;
            ViewBag.LowStockItems = lowStockItems;
            ViewBag.LowStockCount = lowStockItems.Count;
            ViewBag.ReservedItems = reservedItems;
            ViewBag.PendingOrders = pendingOrders;
            ViewBag.RecentMovements = recentMovements;

            return View();
        }
    }
}

