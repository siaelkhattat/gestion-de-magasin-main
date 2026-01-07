using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;

namespace gestion_de_magasin.Areas.StockManager.Controllers
{
    [Area("StockManager")]
    [Authorize(Roles = "StockManager,Admin,Gerant")]
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: StockManager/Inventory
        public async Task<IActionResult> Index()
        {
            var articles = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif)
                .ToListAsync();
            
            ViewBag.StockFaible = articles.Where(a => a.StockFaible).ToList();
            return View(articles);
        }

        // GET: StockManager/Inventory/AdjustStock/5
        public async Task<IActionResult> AdjustStock(int? id)
        {
            if (id == null) return NotFound();

            var article = await _context.Articles.FindAsync(id);
            if (article == null) return NotFound();

            return View(article);
        }

        // POST: StockManager/Inventory/AdjustStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(int articleId, int quantite, MovementType type, string? raison)
        {
            var article = await _context.Articles.FindAsync(articleId);
            if (article == null) return NotFound();

            // Créer le mouvement de stock
            var movement = new StockMovement
            {
                ArticleId = articleId,
                DateMovement = DateTime.Now,
                Type = type,
                Quantite = Math.Abs(quantite),
                Raison = raison ?? "Ajustement manuel",
                CreatedByUserId = User.Identity?.Name
            };

            // Mettre à jour le stock
            if (type == MovementType.Entree || type == MovementType.Retour)
            {
                article.Stock += Math.Abs(quantite);
            }
            else if (type == MovementType.Sortie || type == MovementType.Ajustement)
            {
                article.Stock = Math.Max(0, article.Stock - Math.Abs(quantite));
            }

            _context.StockMovements.Add(movement);
            _context.Articles.Update(article);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Stock ajusté avec succès. Nouveau stock: {article.Stock}";
            return RedirectToAction(nameof(Index));
        }

        // GET: StockManager/Inventory/Movements
        public async Task<IActionResult> Movements(int? articleId)
        {
            var query = _context.StockMovements
                .Include(sm => sm.Article)
                .AsQueryable();

            if (articleId.HasValue)
            {
                query = query.Where(sm => sm.ArticleId == articleId.Value);
            }

            var movements = await query
                .OrderByDescending(sm => sm.DateMovement)
                .Take(100)
                .ToListAsync();

            return View(movements);
        }

        // GET: StockManager/Inventory/LowStock
        public async Task<IActionResult> LowStock()
        {
            var articles = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif && a.Stock <= a.StockMinimum)
                .OrderBy(a => a.Stock)
                .ToListAsync();

            return View(articles);
        }
    }
}

