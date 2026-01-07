using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;

namespace gestion_de_magasin.Areas.StockManager.Controllers
{
    [Area("StockManager")]
    [Authorize(Roles = "StockManager,Admin,Gerant")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: StockManager/Categories
        public async Task<IActionResult> Index()
        {
            return View(await _context.Categories.Include(c => c.Articles).ToListAsync());
        }

        // GET: StockManager/Categories/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: StockManager/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nom,Description")] Categorie categorie)
        {
            if (ModelState.IsValid)
            {
                _context.Add(categorie);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Catégorie créée avec succès";
                return RedirectToAction(nameof(Index));
            }
            return View(categorie);
        }

        // GET: StockManager/Categories/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var categorie = await _context.Categories.FindAsync(id);
            if (categorie == null) return NotFound();
            return View(categorie);
        }

        // POST: StockManager/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CategorieId,Nom,Description")] Categorie categorie)
        {
            if (id != categorie.CategorieId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(categorie);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Catégorie mise à jour avec succès";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategorieExists(categorie.CategorieId))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(categorie);
        }

        // POST: StockManager/Categories/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var categorie = await _context.Categories.FindAsync(id);
            if (categorie != null)
            {
                _context.Categories.Remove(categorie);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Catégorie supprimée avec succès";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CategorieExists(int id)
        {
            return _context.Categories.Any(e => e.CategorieId == id);
        }
    }
}

