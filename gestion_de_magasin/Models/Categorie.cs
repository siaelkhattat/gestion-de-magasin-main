namespace gestion_de_magasin.Models
{
    public class Categorie
    {
        public int CategorieId { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string? Description { get; set; }
        
        // Relation : une catégorie contient plusieurs articles
        public List<Article> Articles { get; set; } = new();
    }
}

