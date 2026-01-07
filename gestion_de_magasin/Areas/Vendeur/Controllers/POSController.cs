using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;
using gestion_de_magasin.Extensions;

namespace gestion_de_magasin.Areas.Vendeur.Controllers
{
    [Area("Vendeur")]
    [Authorize(Roles = "Vendeur")]
    public class POSController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public POSController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Vendeur/POS
        [Authorize(Roles = "Vendeur")]
        public async Task<IActionResult> Index()
        {
            // Double check authorization
            if (!User.IsInRole("Vendeur"))
            {
                return Forbid();
            }

            var articles = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif && a.Stock > 0)
                .OrderBy(a => a.Nom)
                .ToListAsync();

            ViewBag.Categories = await _context.Categories.ToListAsync();
            return View(articles);
        }

        // GET: Vendeur/POS/Search?term=...
        [HttpGet]
        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return Json(new List<object>());

            var articles = await _context.Articles
                .Where(a => a.EstActif && a.Stock > 0 && 
                    (a.Nom.Contains(term) || a.CodeBarre.Contains(term)))
                .Select(a => new
                {
                    id = a.ArticleId,
                    nom = a.Nom,
                    prix = a.Prix,
                    stock = a.Stock,
                    imageUrl = a.ImageUrl
                })
                .Take(10)
                .ToListAsync();

            return Json(articles);
        }

        // POST: Vendeur/POS/ProcessSale
        [HttpPost]
        [Authorize(Roles = "Vendeur")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessSale([FromBody] SaleRequest request)
        {
            if (request.Items == null || !request.Items.Any())
            {
                return Json(new { success = false, message = "Aucun article dans la vente" });
            }

            var vendeur = await _userManager.GetUserAsync(User);
            if (vendeur == null)
            {
                return Json(new { success = false, message = "Vendeur non trouvé" });
            }

            // Créer un client générique pour les ventes offline si nécessaire
            var client = await _context.Users.FirstOrDefaultAsync(u => u.Email == "client.generique@magasin.com");
            if (client == null)
            {
                client = new ApplicationUser
                {
                    UserName = "client.generique@magasin.com",
                    Email = "client.generique@magasin.com",
                    NomComplet = "Client Générique (Vente en magasin)",
                    Role = "Client",
                    EmailConfirmed = true
                };
                await _userManager.CreateAsync(client, "Client123!");
                await _userManager.AddToRoleAsync(client, "Client");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Créer la commande
                var commande = new Commande
                {
                    DateCommande = DateTime.Now,
                    ClientId = client.Id,
                    VendeurId = vendeur.Id,
                    TypeVente = SaleType.Offline,
                    Status = OrderStatus.Livree, // Vente offline = immédiatement livrée
                    NumeroFacture = $"POS-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}",
                    Lignes = new List<CommandeLigne>(),
                    MontantTotal = 0
                };

                decimal total = 0;

                // Ajouter les lignes de commande
                foreach (var item in request.Items)
                {
                    var article = await _context.Articles.FindAsync(item.ArticleId);
                    if (article == null || article.Stock < item.Quantite)
                    {
                        await transaction.RollbackAsync();
                        return Json(new { success = false, message = $"Stock insuffisant pour {article?.Nom}" });
                    }

                    var ligne = new CommandeLigne
                    {
                        ArticleId = item.ArticleId,
                        Quantite = item.Quantite,
                        PrixUnitaire = article.Prix
                    };

                    total += ligne.PrixTotal;
                    commande.Lignes.Add(ligne);

                    // Réduire le stock
                    article.Stock -= item.Quantite;

                    // Créer un mouvement de stock
                    var movement = new StockMovement
                    {
                        ArticleId = article.ArticleId,
                        DateMovement = DateTime.Now,
                        Type = MovementType.Sortie,
                        Quantite = item.Quantite,
                        Raison = "Vente en magasin (POS)",
                        CreatedByUserId = vendeur.Id,
                        Commande = commande
                    };

                    _context.StockMovements.Add(movement);
                    _context.Articles.Update(article);
                }

                commande.MontantTotal = total;

                // Créer le paiement
                var paiement = new Paiement
                {
                    Montant = total,
                    ModePaiement = request.PaymentMethod,
                    DatePaiement = DateTime.Now,
                    Commande = commande
                };

                commande.Paiement = paiement;

                _context.Commandes.Add(commande);
                _context.Paiements.Add(paiement);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { 
                    success = true, 
                    commandeId = commande.CommandeId,
                    numeroFacture = commande.NumeroFacture,
                    total = total
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"Erreur: {ex.Message}" });
            }
        }

        // GET: Vendeur/POS/Receipt/5
        [Authorize(Roles = "Vendeur")]
        public async Task<IActionResult> Receipt(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.Client)
                .Include(c => c.Vendeur)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Article)
                .Include(c => c.Paiement)
                .FirstOrDefaultAsync(c => c.CommandeId == id);

            if (commande == null) return NotFound();

            return View(commande);
        }
    }

    public class SaleRequest
    {
        public List<SaleItem> Items { get; set; } = new();
        public PaymentMethod PaymentMethod { get; set; }
    }

    public class SaleItem
    {
        public int ArticleId { get; set; }
        public int Quantite { get; set; }
    }
}

