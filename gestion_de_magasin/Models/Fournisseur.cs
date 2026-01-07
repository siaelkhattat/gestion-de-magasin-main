using System.ComponentModel.DataAnnotations;

namespace gestion_de_magasin.Models
{
    public class Fournisseur
    {
        public int FournisseurId { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Telephone { get; set; } = string.Empty;

        [Required]
        public string Adresse { get; set; } = string.Empty;

        public List<Article> Articles { get; set; } = new();
    }
}
