using System.Text.RegularExpressions;

namespace gestion_de_magasin.Services
{
    public class ReviewSentimentService : IReviewSentimentService
    {
        private static readonly HashSet<string> Positive = new(new[]
        {
            "good","great","excellent","amazing","love","perfect","nice","awesome","satisfied","happy","recommend","fast","quality","best","fantastic","super",
            "bon","bonne","excellent","incroyable","adorer","parfait","sympa","genial","génial","satisfait","content","recommande","rapide","qualite","qualité","meilleur","fantastique","super"
        });
        private static readonly HashSet<string> Negative = new(new[]
        {
            "bad","poor","terrible","awful","hate","broken","slow","worst","disappointed","unsatisfied","problem","issue","bug","late","dirty",
            "mauvais","mauvaise","pauvre","terrible","affreux","deteste","déteste","casse","cassé","lent","pire","decu","déçu","insatisfait","probleme","problème","souci","bug","en retard","sale","nul","horrible"
        });

        public string Classify(string text)
        {
            var tokens = Tokenize(text.ToLowerInvariant());
            var pos = tokens.Count(t => Positive.Contains(t));
            var neg = tokens.Count(t => Negative.Contains(t));
            if (pos > neg) return "Positive";
            if (neg > pos) return "Negative";
            return "Neutral";
        }

        private static List<string> Tokenize(string input)
        {
            return Regex.Split(input, @"[^a-z0-9]+").Where(w => w.Length > 1).ToList();
        }
    }
}
