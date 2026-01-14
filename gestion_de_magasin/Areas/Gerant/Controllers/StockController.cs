using gestion_de_magasin.Data;
using gestion_de_magasin.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace gestion_de_magasin.Areas.Gerant.Controllers
{
    [Area("Gerant")]
    [Authorize(Roles = "Gerant,Admin,StockManager")]
    public class StockController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly ILogger<StockController> _logger;
        private readonly gestion_de_magasin.Services.ICategorySuggestionService _categorySuggestion;

        public StockController(ApplicationDbContext context, IWebHostEnvironment hostEnvironment, ILogger<StockController> logger, gestion_de_magasin.Services.ICategorySuggestionService categorySuggestion)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
            _logger = logger;
            _categorySuggestion = categorySuggestion;
        }

        [HttpGet]
        public IActionResult SuggestCategory(string? name, string? description)
        {
            var cats = _context.Categories.ToList();
            var suggestedId = _categorySuggestion.SuggestCategoryId(name, description, cats);
            var suggested = suggestedId.HasValue ? cats.FirstOrDefault(c => c.CategorieId == suggestedId.Value) : null;
            _logger.LogInformation("[AI] Category suggestion for name='{Name}' description='{Desc}' => {Suggestion}", name, description, suggested?.Nom ?? "None");
            if (suggested == null)
            {
                var tokens = (name + " " + description).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var c in cats)
                {
                    var text = (c.Nom + " " + c.Description).ToLowerInvariant();
                    if (tokens.Any(t => text.Contains(t)))
                    {
                        suggested = c;
                        break;
                    }
                }
                _logger.LogInformation("[AI Fallback] Keyword match suggestion => {Suggestion}", suggested?.Nom ?? "None");
            }
            return Json(new
            {
                id = suggested?.CategorieId,
                name = suggested?.Nom
            });
        }

        // GET: Gerant/tock
        public async Task<IActionResult> Index()
        {
            var articles = await _context.Articles
                .Include(a => a.Fournisseur)
                .Include(a => a.Categorie)
                .OrderBy(a => a.Nom)
                .ToListAsync();
            return View(articles);
        }

        // GET: Gerant/tock/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var article = await _context.Articles
                .Include(a => a.Fournisseur)
                .FirstOrDefaultAsync(m => m.ArticleId == id);
            if (article == null)
            {
                return NotFound();
            }

            return View(article);
        }

        // GET: Gerant/tock/Create
        // Formulaire d'ajout (GET)
        [HttpGet]
        public IActionResult Create()
        {
            // On charge les noms des fournisseurs pour la liste déroulante
            ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom");
            ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom");
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SuggestedCategoryId = null;
            return View();
        }

        // POST: Gerant/tock/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ArticleId,Nom,CodeBarre,Prix,Stock,StockMinimum,Description,FournisseurId,CategorieId")] Article article, IFormFile? imageFile)
        {
            _logger.LogDebug("[Article/Create] POST received: Nom={Nom}, Prix={Prix}, Stock={Stock}, FournisseurId={FournisseurId}, CategorieId={CategorieId}, CodeBarre={CodeBarre}", article.Nom, article.Prix, article.Stock, article.FournisseurId, article.CategorieId, article.CodeBarre);

            if (!ModelState.IsValid)
            {
                foreach (var kvp in ModelState)
                {
                    foreach (var err in kvp.Value.Errors)
                    {
                        _logger.LogWarning("ModelState error on {Key}: {Error}", kvp.Key, err.ErrorMessage);
                    }
                }
            }

            if (ModelState.IsValid)
            {
                // Set defaults if not provided
                if (string.IsNullOrEmpty(article.CodeBarre))
                {
                    // Generate a 13-char code-barres automatically
                    article.CodeBarre = Guid.NewGuid().ToString("N").Substring(0, 13);
                    _logger.LogDebug("Generated CodeBarre for article '{Nom}': {CodeBarre}", article.Nom, article.CodeBarre);
                }
                // Ensure required strings are not null for DB constraints
                article.Description = article.Description ?? string.Empty;

                if (article.StockMinimum == 0)
                {
                    article.StockMinimum = 10; // Default minimum stock
                }
                // Ensure EstActif is true and Stock is valid
                article.EstActif = true;
                if (article.Stock <= 0)
                {
                    ModelState.AddModelError("Stock", "Le stock doit être supérieur à 0 pour que l'article apparaisse dans le magasin.");
                    ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
                    ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
                    ViewBag.Categories = _context.Categories.ToList();
                    _logger.LogWarning("Article creation blocked: Stock <= 0 for Nom={Nom}", article.Nom);
                    var cats = _context.Categories.ToList();
                    ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, cats);
                    return View(article);
                }
                if (article.FournisseurId == 0 || !_context.Fournisseurs.Any(f => f.FournisseurId == article.FournisseurId))
                {
                    ModelState.AddModelError("FournisseurId", "Veuillez sélectionner un fournisseur valide.");
                    ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
                    ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
                    ViewBag.Categories = _context.Categories.ToList();
                    _logger.LogWarning("Article creation blocked: Invalid FournisseurId={FournisseurId}", article.FournisseurId);
                    var cats = _context.Categories.ToList();
                    ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, cats);
                    return View(article);
                }

                if (imageFile != null)
                {
                    string wwwRootPath = _hostEnvironment.WebRootPath;
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                    string path = Path.Combine(wwwRootPath, "images/articles/");

                    if (!Directory.Exists(path)) Directory.CreateDirectory(path);

                    using (var fileStream = new FileStream(Path.Combine(path, fileName), FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }
                    article.ImageUrl = fileName;
                }

                try
                {
                    _context.Add(article);
                    await _context.SaveChangesAsync();
                    
                    _logger.LogInformation("Article created: Id={Id}, Nom={Nom}, CodeBarre={CodeBarre}", article.ArticleId, article.Nom, article.CodeBarre);
                    TempData["Success"] = $"Article '{article.Nom}' créé avec succès! Stock: {article.Stock}, Prix: {article.Prix:C}";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la création de l'article");
                    ModelState.AddModelError("", $"Erreur lors de la sauvegarde: {ex.Message}");
                    ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
                    ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
                    ViewBag.Categories = _context.Categories.ToList();
                    var cats = _context.Categories.ToList();
                    ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, cats);
                    return View(article);
                }
            }
            ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
            ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
            ViewBag.Categories = _context.Categories.ToList();
            _logger.LogWarning("ModelState invalid; returning Create view for Nom={Nom}", article.Nom);
            var categories = _context.Categories.ToList();
            ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, categories);
            return View(article);
        }
    
        // GET: Gerant/tock/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
            ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
            ViewBag.Categories = _context.Categories.ToList();
            var catsEdit = _context.Categories.ToList();
            ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, catsEdit);
            return View(article);
        }

        // POST: Gerant/tock/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ArticleId,Nom,CodeBarre,Prix,Stock,StockMinimum,Description,ImageUrl,FournisseurId,CategorieId,EstActif")] Article article)
        {
            if (id != article.ArticleId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(article);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ArticleExists(article.ArticleId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData["Success"] = "Article mis à jour avec succès";
                return RedirectToAction(nameof(Index));
            }
            ViewData["FournisseurId"] = new SelectList(_context.Fournisseurs, "FournisseurId", "Nom", article.FournisseurId);
            ViewData["CategorieId"] = new SelectList(_context.Categories, "CategorieId", "Nom", article.CategorieId);
            ViewBag.Categories = _context.Categories.ToList();
            var catsPostEdit = _context.Categories.ToList();
            ViewBag.SuggestedCategoryId = _categorySuggestion.SuggestCategoryId(article.Nom, article.Description, catsPostEdit);
            return View(article);
        }

        // GET: Gerant/tock/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var article = await _context.Articles
                .Include(a => a.Fournisseur)
                .FirstOrDefaultAsync(m => m.ArticleId == id);
            if (article == null)
            {
                return NotFound();
            }

            return View(article);
        }

        // POST: Gerant/tock/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article != null)
            {
                _context.Articles.Remove(article);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ArticleExists(int id)
        {
            return _context.Articles.Any(e => e.ArticleId == id);
        }
    }
}
