namespace gestion_de_magasin.Models
{
    public enum MovementType
    {
        Entree,      // Stock entrant (achat, réception)
        Sortie,      // Stock sortant (vente, perte)
        Ajustement,  // Ajustement manuel
        Retour       // Retour client
    }

    public class StockMovement
    {
        public int StockMovementId { get; set; }
        public DateTime DateMovement { get; set; }
        public MovementType Type { get; set; }
        public int Quantite { get; set; }
        public string? Raison { get; set; } // Raison du mouvement
        public string? CreatedByUserId { get; set; } // Qui a fait le mouvement
        
        // Relation avec Article
        public int ArticleId { get; set; }
        public Article Article { get; set; } = null!;
        
        // Relation avec Commande (si mouvement lié à une vente)
        public int? CommandeId { get; set; }
        public Commande? Commande { get; set; }
    }
}

