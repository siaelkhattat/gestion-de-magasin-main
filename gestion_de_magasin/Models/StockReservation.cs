namespace gestion_de_magasin.Models
{
    public enum ReservationStatus
    {
        Active,     // Reserved for online order
        Complete,   // Order fulfilled, reservation released
        Expired,    // Reservation expired
        Cancelled   // Reservation cancelled
    }

    public class StockReservation
    {
        public int StockReservationId { get; set; }
        public int QuantiteReservee { get; set; }
        public DateTime DateReservation { get; set; } = DateTime.Now;
        public DateTime? DateExpiration { get; set; }
        public ReservationStatus Status { get; set; } = ReservationStatus.Active;
        public string? Notes { get; set; }

        // Relation avec Article
        public int ArticleId { get; set; }
        public Article Article { get; set; } = null!;

        // Relation avec Commande (si réservé pour une commande en ligne)
        public int? CommandeId { get; set; }
        public Commande? Commande { get; set; }

        // Qui a créé la réservation
        public string CreatedByUserId { get; set; } = string.Empty;
        public ApplicationUser CreatedByUser { get; set; } = null!;
    }
}

