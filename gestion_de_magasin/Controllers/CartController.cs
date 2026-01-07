using gestion_de_magasin.Data;
using gestion_de_magasin.Extensions;
using gestion_de_magasin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace gestion_de_magasin.Controllers
{
    [Authorize(Roles = "Client")]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("Cart") ?? new List<CartItem>();
            var model = new CartViewModel
            {
                Items = new List<CartItemViewModel>(),
                Total = 0
            };

            foreach (var item in cart)
            {
                var article = await _context.Articles.FindAsync(item.ArticleId);
                if (article != null)
                {
                    var lineTotal = article.Prix * item.Quantity;
                    model.Items.Add(new CartItemViewModel
                    {
                        ArticleId = article.ArticleId,
                        ArticleName = article.Nom,
                        Price = article.Prix,
                        Quantity = item.Quantity,
                        ImageUrl = article.ImageUrl,
                        Total = lineTotal
                    });
                    model.Total += lineTotal;
                }
            }

            return View(model);
        }

        [HttpPost]
        public IActionResult AddToCart(int id)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("Cart") ?? new List<CartItem>();
            var existingItem = cart.FirstOrDefault(c => c.ArticleId == id);

            if (existingItem != null)
            {
                existingItem.Quantity++;
            }
            else
            {
                cart.Add(new CartItem { ArticleId = id, Quantity = 1 });
            }

            HttpContext.Session.Set("Cart", cart);
            
            // Update badge count
            HttpContext.Session.SetInt32("CartCount", cart.Sum(c => c.Quantity));

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public IActionResult Remove(int id)
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("Cart") ?? new List<CartItem>();
            var item = cart.FirstOrDefault(c => c.ArticleId == id);

            if (item != null)
            {
                cart.Remove(item);
                HttpContext.Session.Set("Cart", cart);
                HttpContext.Session.SetInt32("CartCount", cart.Sum(c => c.Quantity));
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("Cart") ?? new List<CartItem>();
            if (!cart.Any()) return RedirectToAction(nameof(Index));

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FindAsync(userId);

            var commande = new Commande
            {
                DateCommande = DateTime.Now,
                ClientId = userId,
                Client = user, // Optional if ID is enough
                Lignes = new List<CommandeLigne>()
            };

            decimal total = 0;

            foreach (var item in cart)
            {
                var article = await _context.Articles.FindAsync(item.ArticleId);
                if (article != null)
                {
                    // Check stock? For now assume infinite or handled elsewhere
                    if (article.Stock >= item.Quantity)
                    {
                        article.Stock -= item.Quantity; // Decrement stock
                        _context.Update(article); 

                        var ligne = new CommandeLigne
                        {
                            ArticleId = article.ArticleId,
                            Quantite = item.Quantity,
                            PrixUnitaire = article.Prix
                        };
                        commande.Lignes.Add(ligne);
                        total += (article.Prix * item.Quantity);
                    }
                }
            }

            commande.MontantTotal = total;
            commande.TypeVente = SaleType.Online;
            
            var paiement = new Paiement
            {
                Montant = total,
                ModePaiement = PaymentMethod.Carte,
                DatePaiement = DateTime.Now,
                Commande = commande
            };
            commande.Paiement = paiement;
            
            _context.Commandes.Add(commande);
            _context.Paiements.Add(paiement);
            await _context.SaveChangesAsync();

            // Clear Cart
            HttpContext.Session.Remove("Cart");
            HttpContext.Session.Remove("CartCount");

            return View("OrderConfirmation", commande.CommandeId); // Pass Order ID
        }
    }

    // Helper Classes
    public class CartItem
    {
        public int ArticleId { get; set; }
        public int Quantity { get; set; }
    }

    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; }
        public decimal Total { get; set; }
    }

    public class CartItemViewModel
    {
        public int ArticleId { get; set; }
        public string ArticleName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; }
        public decimal Total { get; set; }
    }
}
