namespace gestion_de_magasin.Models
{
    public enum PaymentMethod
    {
        Especes,      // Cash
        Carte,        // Card
        Cheque,       // Check
        Virement,     // Bank transfer
        Paypal,       // PayPal
        Autre         // Other
    }

    public class Paiement
    {
        public int PaiementId { get; set; }
        public decimal Montant { get; set; }
        public PaymentMethod ModePaiement { get; set; } = PaymentMethod.Especes;
        public DateTime DatePaiement { get; set; } = DateTime.Now;
        public string? ReferenceTransaction { get; set; } // Numéro de transaction

        public int CommandeId { get; set; }
        public Commande Commande { get; set; } = null!;
    }
}
