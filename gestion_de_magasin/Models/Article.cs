namespace gestion_de_magasin.Models
{
    public class Article
    {
        public int ArticleId { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string CodeBarre { get; set; } = string.Empty; // Code-barres pour le POS
        public decimal Prix { get; set; }
        public int Stock { get; set; }
        public int StockMinimum { get; set; } = 10; // Seuil d'alerte stock faible
        public string? ImageUrl { get; set; }
        public string Description { get; set; } = string.Empty;
        public bool EstActif { get; set; } = true; // Pour désactiver temporairement

        // Relation => Fournisseur
        public int FournisseurId { get; set; }
        public Fournisseur Fournisseur { get; set; } = null!;

        // Relation => Catégorie
        public int? CategorieId { get; set; }
        public Categorie? Categorie { get; set; }

        // Relation => Ligne de commande
        public List<CommandeLigne> CommandeLignes { get; set; } = new();
        
        // Relation => Mouvements de stock
        public List<StockMovement> StockMovements { get; set; } = new();

        // Relation => Reviews
        public List<Review> Reviews { get; set; } = new();
        
        // Propriété calculée pour vérifier si le stock est faible
        public bool StockFaible => Stock <= StockMinimum;
    }
}
