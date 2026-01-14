using System.ComponentModel.DataAnnotations;

namespace gestion_de_magasin.Models
{
    public class Review
    {
        public int ReviewId { get; set; }

        public int ArticleId { get; set; }
        public Article Article { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        [Required]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; }

        public string Sentiment { get; set; } = "Neutral";

        public DateTime Date { get; set; } = DateTime.Now;
    }
}
