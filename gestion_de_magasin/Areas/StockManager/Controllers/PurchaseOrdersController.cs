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
    public class PurchaseOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PurchaseOrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: StockManager/PurchaseOrders
        public async Task<IActionResult> Index()
        {
            var orders = await _context.PurchaseOrders
                .Include(po => po.Fournisseur)
                .Include(po => po.CreatedByUser)
                .Include(po => po.Lignes)
                    .ThenInclude(l => l.Article)
                .OrderByDescending(po => po.DateCommande)
                .ToListAsync();

            return View(orders);
        }

        // GET: StockManager/PurchaseOrders/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Fournisseurs = await _context.Fournisseurs.ToListAsync();
            ViewBag.Articles = await _context.Articles
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif)
                .ToListAsync();
            return View();
        }

        // POST: StockManager/PurchaseOrders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] CreatePurchaseOrderRequest request)
        {
            if (request.Lignes == null || !request.Lignes.Any())
            {
                return Json(new { success = false, message = "Aucune ligne de commande" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Utilisateur non trouvé" });
            }

            var purchaseOrder = new PurchaseOrder
            {
                NumeroCommande = $"PO-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}",
                DateCommande = DateTime.Now,
                DateLivraisonPrevue = request.DateLivraisonPrevue,
                FournisseurId = request.FournisseurId,
                CreatedByUserId = user.Id,
                Status = PurchaseOrderStatus.EnAttente,
                Notes = request.Notes,
                Lignes = new List<PurchaseOrderLine>()
            };

            decimal total = 0;
            foreach (var ligne in request.Lignes)
            {
                var article = await _context.Articles.FindAsync(ligne.ArticleId);
                if (article == null) continue;

                var poLine = new PurchaseOrderLine
                {
                    ArticleId = ligne.ArticleId,
                    QuantiteCommandee = ligne.Quantite,
                    PrixUnitaire = ligne.PrixUnitaire
                };
                total += poLine.PrixTotal;
                purchaseOrder.Lignes.Add(poLine);
            }

            purchaseOrder.MontantTotal = total;
            _context.PurchaseOrders.Add(purchaseOrder);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Commande d'achat créée avec succès";
            return Json(new { success = true, purchaseOrderId = purchaseOrder.PurchaseOrderId });
        }

        // POST: StockManager/PurchaseOrders/Receive/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receive(int id, [FromBody] ReceiveOrderRequest request)
        {
            var order = await _context.PurchaseOrders
                .Include(po => po.Lignes)
                    .ThenInclude(l => l.Article)
                .FirstOrDefaultAsync(po => po.PurchaseOrderId == id);

            if (order == null)
            {
                return Json(new { success = false, message = "Commande non trouvée" });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var receivedLine in request.ReceivedLines)
                {
                    var poLine = order.Lignes.FirstOrDefault(l => l.PurchaseOrderLineId == receivedLine.PurchaseOrderLineId);
                    if (poLine == null) continue;

                    poLine.QuantiteRecue = receivedLine.QuantiteRecue;
                    var article = poLine.Article;
                    
                    // Add stock
                    article.Stock += receivedLine.QuantiteRecue;

                    // Create stock movement
                    var movement = new StockMovement
                    {
                        ArticleId = article.ArticleId,
                        DateMovement = DateTime.Now,
                        Type = MovementType.Entree,
                        Quantite = receivedLine.QuantiteRecue,
                        Raison = $"Réception commande d'achat {order.NumeroCommande}",
                        CreatedByUserId = (await _userManager.GetUserAsync(User))?.Id
                    };
                    _context.StockMovements.Add(movement);
                }

                order.Status = PurchaseOrderStatus.Livree;
                order.DateLivraisonReelle = DateTime.Now;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Commande réceptionnée avec succès";
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class CreatePurchaseOrderRequest
    {
        public int FournisseurId { get; set; }
        public DateTime? DateLivraisonPrevue { get; set; }
        public string? Notes { get; set; }
        public List<PurchaseOrderLineRequest> Lignes { get; set; } = new();
    }

    public class PurchaseOrderLineRequest
    {
        public int ArticleId { get; set; }
        public int Quantite { get; set; }
        public decimal PrixUnitaire { get; set; }
    }

    public class ReceiveOrderRequest
    {
        public List<ReceivedLine> ReceivedLines { get; set; } = new();
    }

    public class ReceivedLine
    {
        public int PurchaseOrderLineId { get; set; }
        public int QuantiteRecue { get; set; }
    }
}

