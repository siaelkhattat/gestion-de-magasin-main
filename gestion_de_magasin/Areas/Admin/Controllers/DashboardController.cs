using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Data;
using gestion_de_magasin.Models;
using gestion_de_magasin.Services;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace gestion_de_magasin.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Gerant")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ReportingService _reporting;

        public DashboardController(ApplicationDbContext context, ReportingService reporting)
        {
            _context = context;
            _reporting = reporting;
        }

        // GET: Admin/Dashboard
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            // Statistiques générales
            var totalArticles = await _context.Articles.CountAsync();
            var articlesStockFaible = await _context.Articles
                .Where(a => a.EstActif && a.Stock <= a.StockMinimum)
                .CountAsync();
            
            var totalCommandes = await _context.Commandes.CountAsync();
            var commandesAujourdhui = await _context.Commandes
                .Where(c => c.DateCommande.Date == today)
                .CountAsync();
            
            var chiffreAffairesTotal = await _reporting.GetTotalRevenueAsync();
            var chiffreAffairesMois = await _reporting.GetTotalRevenueAsync(thisMonth, null);
            var chiffreAffairesMoisDernier = await _reporting.GetTotalRevenueAsync(lastMonth, thisMonth);

            // Ventes par type
            var ventesOnline = await _context.Commandes
                .Where(c => c.TypeVente == SaleType.Online)
                .CountAsync();
            
            var ventesOffline = await _context.Commandes
                .Where(c => c.TypeVente == SaleType.Offline)
                .CountAsync();

            var topProduits = await _reporting.GetTopProductsAsync(10);

            // Ventes par vendeur (pour les ventes offline)
            var ventesParVendeur = await _context.Commandes
                .Where(c => c.TypeVente == SaleType.Offline && c.Vendeur != null)
                .GroupBy(c => new { c.VendeurId, c.Vendeur.NomComplet })
                .Select(g => new
                {
                    VendeurId = g.Key.VendeurId,
                    NomComplet = g.Key.NomComplet,
                    NombreVentes = g.Count(),
                    ChiffreAffaires = g.Sum(c => c.MontantTotal)
                })
                .OrderByDescending(x => x.ChiffreAffaires)
                .ToListAsync();

            var dailySales = await _reporting.GetDailySalesAsync(DateTime.Today.AddDays(-30), DateTime.Today);
            var recentTransactions = await _reporting.GetRecentTransactionsAsync(15);
            var lowStock = await _reporting.GetLowStockAsync(20);

            ViewBag.TotalArticles = totalArticles;
            ViewBag.ArticlesStockFaible = articlesStockFaible;
            ViewBag.TotalCommandes = totalCommandes;
            ViewBag.CommandesAujourdhui = commandesAujourdhui;
            ViewBag.ChiffreAffairesTotal = chiffreAffairesTotal;
            ViewBag.ChiffreAffairesMois = chiffreAffairesMois;
            ViewBag.ChiffreAffairesMoisDernier = chiffreAffairesMoisDernier;
            ViewBag.VentesOnline = ventesOnline;
            ViewBag.VentesOffline = ventesOffline;
            ViewBag.TopProduits = topProduits;
            ViewBag.VentesParVendeur = ventesParVendeur;
            ViewBag.DailySales = dailySales;
            ViewBag.RecentTransactions = recentTransactions;
            ViewBag.LowStock = lowStock;

            return View();
        }

        // GET: Admin/Dashboard/SalesReport
        public async Task<IActionResult> SalesReport(DateTime? startDate, DateTime? endDate, int? productId, int? categoryId)
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var start = startDate ?? monthStart;
            var end = endDate ?? DateTime.Today;

            var missingOnline = await _context.Commandes
                .Include(c => c.Lignes)
                .Where(c => c.TypeVente == SaleType.Online && c.Paiement == null && c.DateCommande >= start && c.DateCommande <= end)
                .ToListAsync();
            if (missingOnline.Any())
            {
                foreach (var c in missingOnline)
                {
                    var montant = c.Lignes.Sum(l => l.Quantite * l.PrixUnitaire);
                    var paiement = new Paiement
                    {
                        Montant = montant,
                        ModePaiement = PaymentMethod.Carte,
                        DatePaiement = DateTime.Now,
                        Commande = c
                    };
                    c.Paiement = paiement;
                    _context.Paiements.Add(paiement);
                }
                await _context.SaveChangesAsync();
            }

            var commandes = await _context.Commandes
                .Include(c => c.Client)
                .Include(c => c.Vendeur)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Article)
                .Include(c => c.Paiement)
                .Where(c => c.DateCommande >= start && c.DateCommande <= end
                    && (!productId.HasValue || c.Lignes.Any(l => l.ArticleId == productId.Value))
                    && (!categoryId.HasValue || c.Lignes.Any(l => l.Article.CategorieId == categoryId.Value)))
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();

            var summary = await _reporting.GetSalesSummaryAsync(start, end, productId, categoryId);
            var perProduct = await _reporting.GetSalesPerProductAsync(start, end, categoryId);
            var perCategory = await _reporting.GetSalesPerCategoryAsync(start, end);
            var daily = await _reporting.GetDailySalesAsync(start, end);
            var channel = await _reporting.GetChannelSummaryForPeriodAsync(start, end);
            var topQty = await _reporting.GetTopProductsByQuantityAsync(start, end, 10);
            var topRev = await _reporting.GetTopProductsByRevenueAsync(start, end, 10);
            var lowPerf = await _reporting.GetLowPerformingProductsAsync(start, end, 10);
            var paymentSummary = await _reporting.GetPaymentStatusSummaryAsync(start, end);

            ViewBag.StartDate = start;
            ViewBag.EndDate = end;
            ViewBag.TotalVentes = summary.count;
            ViewBag.TotalChiffreAffaires = summary.total;
            ViewBag.AverageOrderValue = summary.average;
            ViewBag.SalesPerProduct = perProduct;
            ViewBag.SalesPerCategory = perCategory;
            ViewBag.DailySales = daily;
            ViewBag.ChannelTotalOrders = channel.totalOrders;
            ViewBag.ChannelOnlineOrders = channel.onlineOrders;
            ViewBag.ChannelOfflineOrders = channel.offlineOrders;
            ViewBag.ChannelOnlineRevenue = channel.onlineRevenue;
            ViewBag.ChannelOfflineRevenue = channel.offlineRevenue;
            ViewBag.TotalItemsSold = channel.totalItems;
            ViewBag.TopProductsByQuantity = topQty;
            ViewBag.TopProductsByRevenue = topRev;
            ViewBag.LowPerformers = lowPerf;
            ViewBag.PaidRevenue = paymentSummary.paidRevenue;
            ViewBag.UnpaidRevenue = paymentSummary.unpaidRevenue;
            ViewBag.PaidOrders = paymentSummary.paidOrders;
            ViewBag.UnpaidOrders = paymentSummary.unpaidOrders;
            ViewBag.Products = await _context.Articles.OrderBy(a => a.Nom).ToListAsync();
            ViewBag.Categories = await _context.Categories.OrderBy(c => c.Nom).ToListAsync();

            return View(commandes);
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalesReportCsv(DateTime? startDate, DateTime? endDate, int? productId, int? categoryId)
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var start = startDate ?? monthStart;
            var end = endDate ?? DateTime.Today;

            var summary = await _reporting.GetSalesSummaryAsync(start, end, productId, categoryId);
            var channel = await _reporting.GetChannelSummaryForPeriodAsync(start, end);
            var daily = await _reporting.GetDailySalesAsync(start, end);
            var perProduct = await _reporting.GetSalesPerProductAsync(start, end, categoryId);
            var perCategory = await _reporting.GetSalesPerCategoryAsync(start, end);

            var lines = new List<string>();
            lines.Add("Monthly Sales Summary");
            lines.Add($"Start,{start:yyyy-MM-dd}");
            lines.Add($"End,{end:yyyy-MM-dd}");
            lines.Add($"Total Revenue,{summary.total}");
            lines.Add($"Total Orders,{summary.count}");
            lines.Add($"Total Items Sold,{channel.totalItems}");
            lines.Add($"Average Order Value,{summary.average}");
            lines.Add($"Online Revenue,{channel.onlineRevenue}");
            lines.Add($"Offline Revenue,{channel.offlineRevenue}");
            lines.Add("");
            lines.Add("Sales Channel Analysis");
            lines.Add($"Online Orders,{channel.onlineOrders}");
            lines.Add($"In-Store Orders,{channel.offlineOrders}");
            lines.Add($"Total Orders,{channel.totalOrders}");
            lines.Add("");
            lines.Add("Sales Per Day");
            lines.Add("Date,Revenue");
            lines.AddRange(daily.Select(d => $"{d.date:yyyy-MM-dd},{d.total}"));
            lines.Add("");
            lines.Add("Sales Per Product");
            lines.Add("Product,Quantity,Revenue");
            lines.AddRange(perProduct.Select(p => $"{p.product},{p.qty},{p.revenue}"));
            lines.Add("");
            lines.Add("Sales Per Category");
            lines.Add("Category,Quantity,Revenue");
            lines.AddRange(perCategory.Select(c => $"{c.category},{c.qty},{c.revenue}"));

            var csv = string.Join("\n", lines);
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"sales_{start:yyyyMMdd}_{end:yyyyMMdd}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportSalesReportPdf(DateTime? startDate, DateTime? endDate, int? productId, int? categoryId)
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var start = startDate ?? monthStart;
            var end = endDate ?? DateTime.Today;

            var summary = await _reporting.GetSalesSummaryAsync(start, end, productId, categoryId);
            var channel = await _reporting.GetChannelSummaryForPeriodAsync(start, end);
            var daily = await _reporting.GetDailySalesAsync(start, end);
            var perProduct = await _reporting.GetSalesPerProductAsync(start, end, categoryId);
            var perCategory = await _reporting.GetSalesPerCategoryAsync(start, end);

            var doc = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(20);
                    page.Header().Text($"Rapport des ventes - {start:yyyy-MM}").SemiBold().FontSize(16);
                    page.Content().Column(col =>
                    {
                        col.Item().Text("Monthly Sales Summary").Bold();
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(250);
                                columns.RelativeColumn();
                            });
                            table.Cell().Text("Start");
                            table.Cell().Text($"{start:yyyy-MM-dd}");
                            table.Cell().Text("End");
                            table.Cell().Text($"{end:yyyy-MM-dd}");
                            table.Cell().Text("Total Revenue");
                            table.Cell().Text($"{summary.total}");
                            table.Cell().Text("Total Orders");
                            table.Cell().Text($"{summary.count}");
                            table.Cell().Text("Total Items Sold");
                            table.Cell().Text($"{channel.totalItems}");
                            table.Cell().Text("Average Order Value");
                            table.Cell().Text($"{summary.average}");
                            table.Cell().Text("Online Revenue");
                            table.Cell().Text($"{channel.onlineRevenue}");
                            table.Cell().Text("Offline Revenue");
                            table.Cell().Text($"{channel.offlineRevenue}");
                        });

                        col.Item().Text("Sales Channel Analysis").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(250);
                                c.RelativeColumn();
                            });
                            t.Cell().Text("Online Orders");
                            t.Cell().Text($"{channel.onlineOrders}");
                            t.Cell().Text("In-Store Orders");
                            t.Cell().Text($"{channel.offlineOrders}");
                            t.Cell().Text("Total Orders");
                            t.Cell().Text($"{channel.totalOrders}");
                        });

                        col.Item().Text("Sales Per Day").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(150);
                                c.RelativeColumn();
                            });
                            t.Header(header =>
                            {
                                header.Cell().Text("Date").Bold();
                                header.Cell().Text("Revenue").Bold();
                            });
                            foreach (var d in daily)
                            {
                                t.Cell().Text($"{d.date:yyyy-MM-dd}");
                                t.Cell().Text($"{d.total}");
                            }
                        });

                        col.Item().Text("Sales Per Product").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.ConstantColumn(100);
                                c.ConstantColumn(120);
                            });
                            t.Header(h =>
                            {
                                h.Cell().Text("Product").Bold();
                                h.Cell().Text("Quantity").Bold();
                                h.Cell().Text("Revenue").Bold();
                            });
                            foreach (var p in perProduct)
                            {
                                t.Cell().Text(p.product);
                                t.Cell().Text($"{p.qty}");
                                t.Cell().Text($"{p.revenue}");
                            }
                        });

                        col.Item().Text("Sales Per Category").Bold();
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.ConstantColumn(100);
                                c.ConstantColumn(120);
                            });
                            t.Header(h =>
                            {
                                h.Cell().Text("Category").Bold();
                                h.Cell().Text("Quantity").Bold();
                                h.Cell().Text("Revenue").Bold();
                            });
                            foreach (var c in perCategory)
                            {
                                t.Cell().Text(c.category);
                                t.Cell().Text($"{c.qty}");
                                t.Cell().Text($"{c.revenue}");
                            }
                        });
                    });
                    page.Footer().AlignRight().Text(x =>
                    {
                        x.Span("Généré le ");
                        x.Span($"{DateTime.Now:yyyy-MM-dd HH:mm}");
                    });
                });
            });

            var pdfBytes = doc.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"sales_{start:yyyyMMdd}_{end:yyyyMMdd}.pdf");
        }
    }
}
