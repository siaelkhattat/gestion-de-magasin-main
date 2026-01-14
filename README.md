Présentation du projet

- Objectif : Plateforme de gestion de magasin et de vente de bout en bout prenant en charge les achats en ligne pour les clients, les points de vente physiques pour les vendeurs, la gestion des stocks et des fournisseurs pour les responsables, ainsi que l’analyse et le reporting pour les administrateurs.

- Technologies utilisées : .NET 8, ASP.NET Core MVC, Razor Views, Entity Framework Core (SQL Server), ASP.NET Core Identity, Bootstrap et Bootstrap Icons, QuestPDF pour les rapports PDF.

- Architecture : MVC classique avec des zones séparant les rôles (Administrateur, Responsable, Gestionnaire de stock, Vendeur, Identity) ; services de reporting ; DbContext EF Core définissant les entités de domaine ; Identity pour l’authentification et les rôles ; ressources statiques dans wwwroot ; interface utilisateur rendue côté serveur.

Structure par dossier

- Contrôleurs

- Objectif : Gérer les requêtes HTTP, orchestrer la logique métier, charger les données, renvoyer les vues.

- Contenu : Contrôleurs globaux du site tels que Accueil et Panier. - Exemples :

- Flux d'accueil et page d'accueil client : HomeController.cs

- Gestion du panier et mises à jour du badge de session : CartController.cs

- Modèles

- Fonction : Entités du domaine mappées aux tables de la base de données et utilisées dans les contrôleurs et services.

- Contenu : Article, Catégorie, Fournisseur, Commande et éléments de ligne associés, ApplicationUser, etc.

- Exemples :

- Article en magasin : Article.cs

- Catégorie : Categorie.cs

- Fournisseur : Fournisseur.cs

- Extension d'identité : ApplicationUser.cs

- Données

- Fonction : Contexte de base de données EF Core et fonctions d'initialisation.

- Contenu : DbContext, logique d'initialisation, stub EmailSender simple. - Exemples :

- Configuration d'EF Core et ensembles d'entités : ApplicationDbContext.cs

- Initialisation des rôles et de l'administrateur par défaut : DbInitializer.cs

- Modèle d'expéditeur d'e-mails utilisé par l'interface utilisateur Identity : EmailSender.cs

- Services

- Objectif : Encapsuler la logique métier réutilisable, indépendante des contrôleurs.

- Contenu : Service de reporting pour l'analyse et la génération de rapports (utilisé par les tableaux de bord d'administration et les PDF).

- Exemple d'inscription : Program.cs

- Domaines

- Objectif : Segmenter les fonctionnalités par rôles/modules fonctionnels ; chaque domaine possède ses propres contrôleurs/vues. - Contenu :

- Administration : tableaux de bord, gestion des utilisateurs, rapports

- Contrôleurs : Areas/Admin/Controllers/DashboardController.cs, UsersController.cs

- Vues : Tableau de bord d'administration, Rapport des ventes, Liste des utilisateurs

- Gestionnaire : gestion des stocks

- Contrôleur : Gerant/Controllers/StockController.cs

- Vues : liste des stocks, détails et modification dans Areas/Gerant/Views/Stock

- Gestionnaire de stocks : catégories, inventaire, bons de commande

- Contrôleurs : InventoryController.cs, CategoriesController.cs, PurchaseOrdersController.cs

- Vendeur : points de vente et ventes en magasin

- Contrôleur : POSController.cs

- Vue : Areas/Vendeur/Views/POS/Index.cshtml

- Identité : pages d'interface utilisateur d'authentification (inscription, connexion, gestion du profil)

- Pages : Areas/Identity/Pages
- Vues

- Objectif : Rendu HTML par vues Razor ; mise en page partagée et style des composants.

- Contenu : Mise en page partagée, pages d'accueil, affichage des produits, pages du panier, vues spécifiques à certaines zones.

- Exemples :

- Mise en page et menu globaux : Views/Shared/_Layout.cshtml

- Grille d'accueil/produits côté client : Views/Home/Index.cshtml

- Section « Détails et avis des produits » : Views/Home/Details.cshtml

- Page du panier : Views/Cart/Index.cshtml

- Modèles de vue

- Objectif : Agrégation des données pour des vues spécifiques (par exemple, articles du panier et totaux).

- Exemple : Les modèles de vue liés au panier sont hébergés avec CartController.cs.

- wwwroot

- Objectif : Ressources statiques servies directement (CSS, images, JS).

- Contenu : Thème CSS global et images. - Exemples :

- Styles globaux et classes de composants : wwwroot/css/site.css

- Images des produits : wwwroot/images/articles
- Migrations

- Objectif : Migrations et instantanés du schéma EF Core ; affichage des tables, colonnes et relations.

- Contenu : Fichiers du concepteur et instantanés décrivant le modèle de base de données.

- Exemples :

- Dernier instantané du modèle : ApplicationDbContextModelSnapshot.cs
Fichiers et responsabilités importants

- Program.cs

- Fonctions : Configuration des services (DbContext, Identity, Sessions, ReportingService), des routes, de la journalisation et de la licence QuestPDF ; initialisation des rôles/administrateur ; création du pipeline.

- Quand : Exécution au démarrage de l’application.

- Dépendances : Hébergement Microsoft ASP.NET Core, EF Core, Identity, QuestPDF, Services de données.

- Utilisé par : L’ensemble de l’application ; tous les contrôleurs dépendent des services et routes configurés. - Lien : Program.cs

- ApplicationDbContext.cs

- Fonction : Enregistre les ensembles d'entités EF Core (Articles, Commandes, Avis, etc.) et le contexte d'identité.

- Quand : Utilisé à chaque accès à la base de données via l'injection de dépendances.

- Dépend de : EF Core et Identity.

- Utilisé par : Les contrôleurs et les services pour les requêtes et les mises à jour.

- Lien : ApplicationDbContext.cs
- DbInitializer.cs

- Fonction : Initialise les rôles (Admin, Gérant, StockManager, Vendeur, Client) et l'administrateur par défaut.

- Quand : Exécuté une fois au démarrage dans le bloc d'initialisation de Program.cs.

- Utilisé par : Le système de rôles Identity ; garantit l'accès et le contrôle initiaux.

- Lien : DbInitializer.cs
- HomeController.cs

- Fonction : Oriente les utilisateurs authentifiés vers les zones de rôles, charge les articles actifs pour l'index de la boutique et charge la production.





**Principe Général**
- Les relations sont définies par paires “clé étrangère + propriété de navigation”
- Cardinalité:
  - “un‑à‑plusieurs” via List<T> côté parent et clé étrangère côté enfant
  - “un‑à‑un” via une navigation unique et une clé étrangère dans l’entité dépendante
- Optionalité:
  - Clé étrangère nullable (int?) + navigation nullable => relation optionnelle
  - Clé étrangère non‑nullable + navigation non‑nullable => relation requise

**Articles et Catégories**
- Article → Categorie (optionnelle, plusieurs articles pour une catégorie)
  - Définition: [Article.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Article.cs) avec CategorieId int? et Categorie?; [Categorie.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Categorie.cs) avec List<Article>
- Comment:
  - Côté enfant: CategorieId, Categorie
  - Côté parent: Articles
  - EF Core infère “un‑à‑plusieurs”, suppression côté catégorie configurée à SetNull (voir snapshot) [ApplicationDbContextModelSnapshot.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Migrations/ApplicationDbContextModelSnapshot.cs#L674-L689)

**Articles et Fournisseurs**
- Article → Fournisseur (requise, plusieurs articles par fournisseur)
  - Définition: [Article.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Article.cs) FournisseurId, Fournisseur; [Fournisseur.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Fournisseur.cs) List<Article>
- Comment:
  - Côté enfant: FournisseurId, Fournisseur
  - Côté parent: Articles
  - Relation “un‑à‑plusieurs” obligatoire (clé non‑nullable)

**Commandes et Lignes de Commande**
- Commande → CommandeLigne (un‑à‑plusieurs)
  - Définition: [Commande.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Commande.cs) Lignes; [CommandeLigne.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/CommandeLigne.cs) CommandeId, Commande
- Comment:
  - Côté parent: Lignes
  - Côté enfant: CommandeId, Commande
  - EF Core infère la FK et la navigation inversée

**Lignes de Commande et Articles**
- CommandeLigne → Article (requise, plusieurs lignes pour un article)
  - Définition: [CommandeLigne.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/CommandeLigne.cs) ArticleId, Article; [Article.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Article.cs) CommandeLignes
- Comment:
  - “un‑à‑plusieurs” obligatoire (clé non‑nullable)

**Commande et Paiement**
- Commande ↔ Paiement (un‑à‑un)
  - Définition: [Commande.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Commande.cs) Paiement?; [Paiement.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Paiement.cs) CommandeId, Commande
- Comment:
  - FK portée par Paiement (entité dépendante), navigation unique côté Commande

**Commande, Client et Vendeur (ApplicationUser)**
- Commande → Client (obligatoire, plusieurs commandes par client)
  - Définition: [Commande.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Commande.cs) ClientId, Client; [ApplicationUser.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/ApplicationUser.cs) List<Commande> Commandes
- Commande → Vendeur (optionnelle)
  - Définition: [Commande.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Commande.cs) VendeurId?, Vendeur?
- Comment:
  - Deux relations “plusieurs‑à‑un” vers ApplicationUser, l’une requise (Client), l’autre optionnelle (Vendeur)

**Mouvements de Stock**
- StockMovement → Article (obligatoire)
  - Définition: [StockMovement.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/StockMovement.cs) ArticleId, Article; [Article.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Article.cs) StockMovements
- StockMovement → Commande (optionnelle)
  - Définition: [StockMovement.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/StockMovement.cs) CommandeId?, Commande?
- Comment:
  - Article ← StockMovements: “un‑à‑plusieurs”
  - Lien optionnel vers Commande quand le mouvement est lié à une vente

**Réservations de Stock**
- StockReservation → Article (obligatoire)
- StockReservation → Commande (optionnelle)
- StockReservation → CreatedByUser (obligatoire)
  - Définition: [StockReservation.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/StockReservation.cs)
- Comment:
  - Plusieurs réservations par article; réservation peut être associée à une commande; chaque réservation a un créateur (ApplicationUser)

**Achats Fournisseur (Purchase Orders)**
- PurchaseOrder → Fournisseur (obligatoire)
- PurchaseOrder → CreatedByUser (obligatoire)
- PurchaseOrder → Lignes (un‑à‑plusieurs)
- PurchaseOrderLine → Article (obligatoire)
  - Définition: [PurchaseOrder.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/PurchaseOrder.cs)
- Comment:
  - PO a des lignes, chaque ligne référence un Article; lien fort avec Fournisseur et le créateur

**Avis (Reviews)**
- Review → Article (obligatoire, plusieurs avis par article)
- Review → ApplicationUser (obligatoire)
- Article → Reviews (un‑à‑plusieurs)
  - Définition: [Review.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Review.cs), [Article.cs](file:///Users/mac/Downloads/gestion-de-magasin-main/gestion_de_magasin/Models/Article.cs)
- Comment:
  - Les avis associent un utilisateur et un article; l’article agrège ses avis

**Résumé des Cardinalités**
- Categorie 1..* Articles
- Fournisseur 1..* Articles
- Article 1..* CommandeLignes
- Commande 1..* CommandeLignes
- Commande 1..1 Paiement
- Commande (Client) 1..* Commandes, (Vendeur) 0..* Commandes
- Article 1..* StockMovements
- Commande 0..* StockMovements
- Article 1..* StockReservations
- Commande 0..* StockReservations
- PurchaseOrder 1..* PurchaseOrderLines; Fournisseur et CreatedByUser requis
- Article 1..* Reviews; Review lié à ApplicationUser

Ces relations reposent sur les conventions EF Core (noms “<Entity>Id” pour la FK, propriétés de navigation) et l’optionalité est dictée par la nullabilité des propriétés (int? et navigation nullable).











quelques fonctionnalités d'IA : 
Suggestion de Catégorie (IA)

- Service: CategorySuggestionService.cs
  - Technique: tokenisation (mots alphanumériques), score par recouvrement des tokens entre le texte de l’article (Nom + Description) et chaque catégorie (Nom + Description).
  - Renvoie l’ID de la catégorie avec le meilleur score si le score > 0.
- Fallback: correspondance par mots-clés si aucun score n’est trouvé (parcours des tokens dans les descriptions de catégories).
- Endpoint: SuggestCategory — retourne JSON { id, name } et écrit des logs “AI” et “AI Fallback”.
- DI: Program.cs — enregistrement du service ICategorySuggestionService.
- UI: auto‑sélection du dropdown sur suggestion + badge visible.
  - Create: Create.cshtml script
  - Edit: Edit.cshtml script
Sentiment des Avis (IA)

- Service: ReviewSentimentService.cs
  - Technique: lexique simple FR/EN (listes de mots positifs/négatifs), tokenisation via expressions régulières, comptage des occurrences.
  - Si l’analyse lexicale est neutre, on applique un override par la note: note ≥ 4 => Positive; note ≤ 2 => Negative.
- Contrôleur: classification exécutée au moment du POST de l’avis, logs sur entrée et sortie, et stockage en base.
  - HomeController.cs:AddReview
- Modèle: champ Sentiment persistant en DB.
  - Review.cs
- Affichage: badge de sentiment dans la page produit.
  - Details.cshtml
- DI: Program.cs — IReviewSentimentService.
Recherche Intelligente (Client)

- 100% côté client, sans endpoint supplémentaire.
- Technique: distance de Levenshtein (tolérance aux fautes ≤ 2) + petit dictionnaire de synonymes (FR/EN).
- Filtrage direct des cartes produits dans le DOM; aucune requête serveur.
- Emplacements:
  - Barre et script: Index.cshtml , Index.cshtml scripts et logique étendue juste après.
Résumé Techniques Utilisées

- Suggestion de catégorie (IA): overlap de tokens + fallback mots‑clés; endpoint JSON; auto‑sélection UI; logs.
- Sentiment des avis (IA): lexique FR/EN + override par note; stockage DB; badge UI; logs.
- Recherche intelligente: Levenshtein + synonymes; filtrage DOM; aucune modification backend.
