namespace gestion_de_magasin.Services
{
    public interface ICategorySuggestionService
    {
        int? SuggestCategoryId(string? name, string? description, IEnumerable<Models.Categorie> categories);
    }
}

