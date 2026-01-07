namespace gestion_de_magasin.Models
{
    public enum PurchaseOrderStatus
    {
        EnAttente,      // Pending
        Confirmee,      // Confirmed
        EnLivraison,    // In transit
        Livree,         // Delivered
        Annulee         // Cancelled
    }

    public class PurchaseOrder
    {
        public int PurchaseOrderId { get; set; }
        public string NumeroCommande { get; set; } = string.Empty;
        public DateTime DateCommande { get; set; } = DateTime.Now;
        public DateTime? DateLivraisonPrevue { get; set; }
        public DateTime? DateLivraisonReelle { get; set; }
        public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.EnAttente;
        public decimal MontantTotal { get; set; }
        public string? Notes { get; set; }

        // Relation avec Fournisseur
        public int FournisseurId { get; set; }
        public Fournisseur Fournisseur { get; set; } = null!;

        // Relation avec StockManager qui a créé la commande
        public string CreatedByUserId { get; set; } = string.Empty;
        public ApplicationUser CreatedByUser { get; set; } = null!;

        // Lignes de commande
        public List<PurchaseOrderLine> Lignes { get; set; } = new();
    }

    public class PurchaseOrderLine
    {
        public int PurchaseOrderLineId { get; set; }
        public int QuantiteCommandee { get; set; }
        public int QuantiteRecue { get; set; } = 0;
        public decimal PrixUnitaire { get; set; }
        public decimal PrixTotal => QuantiteCommandee * PrixUnitaire;

        // Relation avec PurchaseOrder
        public int PurchaseOrderId { get; set; }
        public PurchaseOrder PurchaseOrder { get; set; } = null!;

        // Relation avec Article
        public int ArticleId { get; set; }
        public Article Article { get; set; } = null!;
    }
}

