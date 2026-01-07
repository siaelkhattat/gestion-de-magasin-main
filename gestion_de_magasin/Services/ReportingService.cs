using gestion_de_magasin.Data;
using gestion_de_magasin.Models;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_magasin.Services
{
    public class ReportingService
    {
        private readonly ApplicationDbContext _context;
        public ReportingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<decimal> GetTotalRevenueAsync(DateTime? start = null, DateTime? end = null)
        {
            var lines = _context.CommandeLignes.AsQueryable();
            if (start.HasValue) lines = lines.Where(l => l.Commande.DateCommande >= start.Value);
            if (end.HasValue) lines = lines.Where(l => l.Commande.DateCommande <= end.Value);
            return await lines.SumAsync(l => l.Quantite * l.PrixUnitaire);
        }

        public async Task<int> GetSalesCountAsync(DateTime? start = null, DateTime? end = null)
        {
            var q = _context.Commandes.AsQueryable();
            if (start.HasValue) q = q.Where(c => c.DateCommande >= start.Value);
            if (end.HasValue) q = q.Where(c => c.DateCommande <= end.Value);
            return await q.CountAsync();
        }

        public async Task<List<(DateTime date, decimal total)>> GetDailySalesAsync(DateTime start, DateTime end)
        {
            var lines = await _context.CommandeLignes
                .Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end)
                .Select(l => new { l.Commande.DateCommande, Amount = l.Quantite * l.PrixUnitaire })
                .ToListAsync();
            var grouped = lines
                .GroupBy(x => new DateTime(x.DateCommande.Year, x.DateCommande.Month, x.DateCommande.Day))
                .Select(g => (date: g.Key, total: g.Sum(x => x.Amount)))
                .OrderBy(x => x.date)
                .ToList();
            return grouped;
        }

        public record TopProduct(string Nom, int QuantiteVendue, decimal ChiffreAffaires);

        public async Task<List<TopProduct>> GetTopProductsAsync(int limit = 10, DateTime? start = null, DateTime? end = null)
        {
            var lines = _context.CommandeLignes.AsQueryable();
            if (start.HasValue) lines = lines.Where(l => l.Commande.DateCommande >= start.Value);
            if (end.HasValue) lines = lines.Where(l => l.Commande.DateCommande <= end.Value);

            var dataQuery = lines
                .Select(l => new { l.ArticleId, Nom = l.Article.Nom, Quantite = l.Quantite, PrixUnitaire = l.PrixUnitaire })
                .GroupBy(x => new { x.ArticleId, x.Nom })
                .Select(g => new
                {
                    Nom = g.Key.Nom,
                    QuantiteVendue = g.Sum(x => x.Quantite),
                    ChiffreAffaires = g.Sum(x => x.Quantite * x.PrixUnitaire)
                })
                .OrderByDescending(x => x.QuantiteVendue)
                .Take(limit);

            var list = await dataQuery.ToListAsync();
            return list.Select(x => new TopProduct(x.Nom, x.QuantiteVendue, x.ChiffreAffaires)).ToList();
        }

        public async Task<List<Commande>> GetRecentTransactionsAsync(int limit = 20)
        {
            return await _context.Commandes
                .Include(c => c.Client)
                .Include(c => c.Vendeur)
                .Include(c => c.Lignes).ThenInclude(l => l.Article)
                .Include(c => c.Paiement)
                .OrderByDescending(c => c.DateCommande)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<List<Article>> GetLowStockAsync(int limit = 50)
        {
            return await _context.Articles
                .Include(a => a.Categorie)
                .Where(a => a.EstActif && a.Stock <= a.StockMinimum)
                .OrderBy(a => a.Stock)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<(decimal total, int count, decimal average)> GetSalesSummaryAsync(DateTime start, DateTime end, int? productId = null, int? categoryId = null)
        {
            var commandes = _context.Commandes
                .Where(c => c.DateCommande >= start && c.DateCommande <= end);
            if (productId.HasValue) commandes = commandes.Where(c => c.Lignes.Any(l => l.ArticleId == productId.Value));
            if (categoryId.HasValue) commandes = commandes.Where(c => c.Lignes.Any(l => l.Article.CategorieId == categoryId.Value));

            var count = await commandes.CountAsync();

            var lines = _context.CommandeLignes.Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            if (productId.HasValue) lines = lines.Where(l => l.ArticleId == productId.Value);
            if (categoryId.HasValue) lines = lines.Where(l => l.Article.CategorieId == categoryId.Value);

            var total = await lines.SumAsync(l => l.Quantite * l.PrixUnitaire);
            var avg = count > 0 ? total / count : 0;
            return (total, count, avg);
        }

        public async Task<List<(string product, int qty, decimal revenue)>> GetSalesPerProductAsync(DateTime start, DateTime end, int? categoryId = null)
        {
            var lines = _context.CommandeLignes
                .Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            if (categoryId.HasValue) lines = lines.Where(l => l.Article.CategorieId == categoryId.Value);

            var data = await lines
                .Select(l => new { Product = l.Article.Nom, Qty = l.Quantite, Rev = l.Quantite * l.PrixUnitaire })
                .GroupBy(x => x.Product)
                .Select(g => new { Product = g.Key, Qty = g.Sum(x => x.Qty), Rev = g.Sum(x => x.Rev) })
                .OrderByDescending(x => x.Rev)
                .ToListAsync();
            return data.Select(x => (x.Product, x.Qty, x.Rev)).ToList();
        }

        public async Task<List<(string category, int qty, decimal revenue)>> GetSalesPerCategoryAsync(DateTime start, DateTime end)
        {
            var lines = await _context.CommandeLignes
                .Include(l => l.Article).ThenInclude(a => a.Categorie)
                .Include(l => l.Commande)
                .Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end)
                .ToListAsync();

            var data = lines
                .Where(l => l.Article.Categorie != null)
                .GroupBy(l => l.Article.Categorie!.Nom)
                .Select(g => (category: g.Key, qty: g.Sum(x => x.Quantite), revenue: g.Sum(x => x.Quantite * x.PrixUnitaire)))
                .OrderByDescending(x => x.revenue)
                .ToList();

            return data;
        }

        public async Task<(int totalOrders, int onlineOrders, int offlineOrders, decimal onlineRevenue, decimal offlineRevenue, int totalItems)> GetChannelSummaryForPeriodAsync(DateTime start, DateTime end)
        {
            var commandes = _context.Commandes.Where(c => c.DateCommande >= start && c.DateCommande <= end);
            var totalOrders = await commandes.CountAsync();
            var onlineOrders = await commandes.Where(c => c.TypeVente == SaleType.Online).CountAsync();
            var offlineOrders = await commandes.Where(c => c.TypeVente == SaleType.Offline).CountAsync();

            var lines = _context.CommandeLignes.Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            var onlineRevenue = await lines.Where(l => l.Commande.TypeVente == SaleType.Online).SumAsync(l => l.Quantite * l.PrixUnitaire);
            var offlineRevenue = await lines.Where(l => l.Commande.TypeVente == SaleType.Offline).SumAsync(l => l.Quantite * l.PrixUnitaire);
            var totalItems = await lines.SumAsync(l => l.Quantite);

            return (totalOrders, onlineOrders, offlineOrders, onlineRevenue, offlineRevenue, totalItems);
        }

        public async Task<List<(string product, int qty)>> GetTopProductsByQuantityAsync(DateTime start, DateTime end, int limit = 10)
        {
            var lines = _context.CommandeLignes.Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            var data = await lines
                .Select(l => new { Product = l.Article.Nom, Qty = l.Quantite })
                .GroupBy(x => x.Product)
                .Select(g => new { Product = g.Key, Qty = g.Sum(x => x.Qty) })
                .OrderByDescending(x => x.Qty)
                .Take(limit)
                .ToListAsync();
            return data.Select(x => (x.Product, x.Qty)).ToList();
        }

        public async Task<List<(string product, decimal revenue)>> GetTopProductsByRevenueAsync(DateTime start, DateTime end, int limit = 10)
        {
            var lines = _context.CommandeLignes.Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            var data = await lines
                .Select(l => new { Product = l.Article.Nom, Rev = l.Quantite * l.PrixUnitaire })
                .GroupBy(x => x.Product)
                .Select(g => new { Product = g.Key, Rev = g.Sum(x => x.Rev) })
                .OrderByDescending(x => x.Rev)
                .Take(limit)
                .ToListAsync();
            return data.Select(x => (x.Product, x.Rev)).ToList();
        }

        public async Task<List<(string product, int qty, decimal revenue)>> GetLowPerformingProductsAsync(DateTime start, DateTime end, int limit = 10)
        {
            var lines = await _context.CommandeLignes
                .Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end)
                .Select(l => new { Product = l.Article.Nom, Qty = l.Quantite, Rev = l.Quantite * l.PrixUnitaire })
                .ToListAsync();
            var grouped = lines
                .GroupBy(x => x.Product)
                .Select(g => new { Product = g.Key, Qty = g.Sum(x => x.Qty), Rev = g.Sum(x => x.Rev) })
                .OrderBy(x => x.Rev)
                .Take(limit)
                .ToList();
            return grouped.Select(x => (x.Product, x.Qty, x.Rev)).ToList();
        }

        public async Task<(decimal paidRevenue, decimal unpaidRevenue, int paidOrders, int unpaidOrders)> GetPaymentStatusSummaryAsync(DateTime start, DateTime end)
        {
            var commandes = _context.Commandes.Where(c => c.DateCommande >= start && c.DateCommande <= end);
            var paidOrders = await commandes.Where(c => c.Paiement != null).CountAsync();
            var unpaidOrders = await commandes.Where(c => c.Paiement == null).CountAsync();

            var lines = _context.CommandeLignes.Where(l => l.Commande.DateCommande >= start && l.Commande.DateCommande <= end);
            var paidRevenue = await lines.Where(l => l.Commande.Paiement != null).SumAsync(l => l.Quantite * l.PrixUnitaire);
            var unpaidRevenue = await lines.Where(l => l.Commande.Paiement == null).SumAsync(l => l.Quantite * l.PrixUnitaire);

            return (paidRevenue, unpaidRevenue, paidOrders, unpaidOrders);
        }
    }
}
