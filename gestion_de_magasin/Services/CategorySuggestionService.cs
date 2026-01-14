using System.Text.RegularExpressions;
using gestion_de_magasin.Models;

namespace gestion_de_magasin.Services
{
    public class CategorySuggestionService : ICategorySuggestionService
    {
        public int? SuggestCategoryId(string? name, string? description, IEnumerable<Categorie> categories)
        {
            var text = $"{name} {description}".ToLowerInvariant();
            var tokens = Tokenize(text);
            var bestScore = -1;
            int? bestId = null;
            foreach (var cat in categories)
            {
                var catText = $"{cat.Nom} {cat.Description}".ToLowerInvariant();
                var catTokens = Tokenize(catText);
                var score = Score(tokens, catTokens);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = cat.CategorieId;
                }
            }
            return bestScore > 0 ? bestId : null;
        }

        private static HashSet<string> Tokenize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return new HashSet<string>();
            var words = Regex.Split(input, @"[^a-z0-9]+").Where(w => w.Length > 1);
            return new HashSet<string>(words);
        }

        private static int Score(HashSet<string> a, HashSet<string> b)
        {
            if (a.Count == 0 || b.Count == 0) return 0;
            var overlap = a.Intersect(b).Count();
            return overlap;
        }
    }
}

