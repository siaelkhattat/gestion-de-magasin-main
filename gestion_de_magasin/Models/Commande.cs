namespace gestion_de_magasin.Models
{
    public enum OrderStatus
    {
        EnAttente,      // Commande en attente
        EnPreparation,  // En cours de préparation
        Expediee,       // Expédiée
        Livree,         // Livrée
        Annulee         // Annulée
    }

    public enum SaleType
    {
        Online,  // Vente en ligne
        Offline  // Vente en magasin (POS)
    }

    public class Commande
    {
        public int CommandeId { get; set; }
        public DateTime DateCommande { get; set; }
        public decimal MontantTotal { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.EnAttente;
        public SaleType TypeVente { get; set; } = SaleType.Online;
        public string? NumeroFacture { get; set; } // Numéro de facture unique

        // Client (ApplicationUser)
        public string ClientId { get; set; } = string.Empty;
        public ApplicationUser Client { get; set; } = null!;

        // Vendeur (pour les ventes offline, null pour online)
        public string? VendeurId { get; set; }
        public ApplicationUser? Vendeur { get; set; }

        // Lignes de commande
        public List<CommandeLigne> Lignes { get; set; } = new();

        // Paiement
        public Paiement? Paiement { get; set; }
        
        // Mouvements de stock associés
        public List<StockMovement> StockMovements { get; set; } = new();
    }
}
