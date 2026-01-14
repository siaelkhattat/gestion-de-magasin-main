using System.Diagnostics;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;
using gestion_de_magasin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace gestion_de_magasin.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IReviewSentimentService _sentiment;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context, UserManager<ApplicationUser> userManager, IReviewSentimentService sentiment)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
            _sentiment = sentiment;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                }
                if (User.IsInRole("StockManager"))
                {
                    return RedirectToAction("Index", "Inventory", new { area = "StockManager" });
                }
                if (User.IsInRole("Vendeur"))
                {
                    return RedirectToAction("Index", "POS", new { area = "Vendeur" });
                }
                if (User.IsInRole("Client"))
                {
                    var currentUser = await _userManager.GetUserAsync(User);
                    ViewBag.UserName = currentUser?.NomComplet ?? currentUser?.UserName;
                }
            }

            // Get all active articles with stock > 0
            var articles = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Fournisseur)
                .Where(a => a.EstActif == true && a.Stock > 0)
                .OrderBy(a => a.Nom)
                .ToListAsync();
            
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();
            
            return View(articles);
        }

        public async Task<IActionResult> Details(int id)
        {
            var article = await _context.Articles
                .Include(a => a.Categorie)
                .Include(a => a.Reviews)
                .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(a => a.ArticleId == id);

            if (article == null) return NotFound();

            return View(article);
        }

        [HttpPost]
        [Authorize(Roles = "Client")]
        public async Task<IActionResult> AddReview(int articleId, int rating, string comment)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            _logger.LogInformation("[Review] New review input: ArticleId={ArticleId}, UserId={UserId}, Rating={Rating}, Comment='{Comment}'", articleId, user.Id, rating, comment);
            var review = new Review
            {
                ArticleId = articleId,
                UserId = user.Id,
                Rating = rating,
                Comment = comment,
                Date = DateTime.Now
            };
            var sentiment = _sentiment.Classify(comment);
            if (sentiment == "Neutral")
            {
                if (rating >= 4) sentiment = "Positive";
                else if (rating <= 2) sentiment = "Negative";
            }
            review.Sentiment = sentiment;
            _logger.LogInformation("[Review] Classified sentiment: {Sentiment} (rating={Rating})", review.Sentiment, rating);

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = articleId });
        }

        [Authorize(Roles = "Client")]
        public async Task<IActionResult> MyOrders()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var orders = await _context.Commandes
                .Include(c => c.Lignes).ThenInclude(l => l.Article)
                .Include(c => c.Paiement)
                .Where(c => c.ClientId == currentUser.Id)
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();
            return View(orders);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
