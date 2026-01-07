using gestion_de_magasin.Models;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_magasin.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
        {
        }


        public DbSet<Fournisseur> Fournisseurs { get; set; }
        public DbSet<Article> Articles { get; set; }
        public DbSet<Categorie> Categories { get; set; }
        public DbSet<Commande> Commandes { get; set; }
        public DbSet<CommandeLigne> CommandeLignes { get; set; }
        public DbSet<Paiement> Paiements { get; set; }
        public DbSet<StockMovement> StockMovements { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; }
        public DbSet<StockReservation> StockReservations { get; set; }
        public DbSet<Review> Reviews { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure Review relationships
            builder.Entity<Review>()
                .HasOne(r => r.Article)
                .WithMany(a => a.Reviews)
                .HasForeignKey(r => r.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
            
            builder.Entity<Review>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Commande relationships
            builder.Entity<Commande>()
                .HasOne(c => c.Client)
                .WithMany(u => u.Commandes)
                .HasForeignKey(c => c.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Commande>()
                .HasOne(c => c.Vendeur)
                .WithMany()
                .HasForeignKey(c => c.VendeurId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure StockMovement relationships
            builder.Entity<StockMovement>()
                .HasOne(sm => sm.Article)
                .WithMany(a => a.StockMovements)
                .HasForeignKey(sm => sm.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockMovement>()
                .HasOne(sm => sm.Commande)
                .WithMany(c => c.StockMovements)
                .HasForeignKey(sm => sm.CommandeId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure Article relationships
            builder.Entity<Article>()
                .HasOne(a => a.Categorie)
                .WithMany(c => c.Articles)
                .HasForeignKey(a => a.CategorieId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure CommandeLigne relationships
            builder.Entity<CommandeLigne>()
                .HasOne(cl => cl.Commande)
                .WithMany(c => c.Lignes)
                .HasForeignKey(cl => cl.CommandeId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CommandeLigne>()
                .HasOne(cl => cl.Article)
                .WithMany(a => a.CommandeLignes)
                .HasForeignKey(cl => cl.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Paiement relationship
            builder.Entity<Paiement>()
                .HasOne(p => p.Commande)
                .WithOne(c => c.Paiement)
                .HasForeignKey<Paiement>(p => p.CommandeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure PurchaseOrder relationships
            builder.Entity<PurchaseOrder>()
                .HasOne(po => po.Fournisseur)
                .WithMany()
                .HasForeignKey(po => po.FournisseurId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PurchaseOrder>()
                .HasOne(po => po.CreatedByUser)
                .WithMany()
                .HasForeignKey(po => po.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PurchaseOrderLine>()
                .HasOne(pol => pol.PurchaseOrder)
                .WithMany(po => po.Lignes)
                .HasForeignKey(pol => pol.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PurchaseOrderLine>()
                .HasOne(pol => pol.Article)
                .WithMany()
                .HasForeignKey(pol => pol.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure StockReservation relationships
            builder.Entity<StockReservation>()
                .HasOne(sr => sr.Article)
                .WithMany()
                .HasForeignKey(sr => sr.ArticleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StockReservation>()
                .HasOne(sr => sr.Commande)
                .WithMany()
                .HasForeignKey(sr => sr.CommandeId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<StockReservation>()
                .HasOne(sr => sr.CreatedByUser)
                .WithMany()
                .HasForeignKey(sr => sr.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
