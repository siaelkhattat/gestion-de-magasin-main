using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using gestion_de_magasin.Models;
using System.Linq;

namespace gestion_de_magasin.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // --- 1. LISTE DES UTILISATEURS (READ) ---
        // GET: /Admin/Users/Index
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            return View(users);
        }

        // --- 2. CRÉATION D'UN COMPTE (GET) ---
        // GET: /Admin/Users/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // --- 3. CRÉATION D'UN COMPTE (POST) ---
        // POST: /Admin/Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string email, string password, string nomComplet, string role)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                TempData["Error"] = "L'email et le mot de passe sont obligatoires.";
                return View();
            }

            if (string.IsNullOrEmpty(nomComplet))
            {
                TempData["Error"] = "Le nom complet est obligatoire.";
                return View();
            }

            if (string.IsNullOrEmpty(role))
            {
                TempData["Error"] = "Le rôle est obligatoire.";
                return View();
            }

            // Liste des rôles valides
            var validRoles = new[] { "Admin", "Gerant", "StockManager", "Vendeur", "Client" };
            if (!validRoles.Contains(role))
            {
                TempData["Error"] = $"Le rôle '{role}' n'est pas valide. Rôles autorisés: {string.Join(", ", validRoles)}";
                return View();
            }

            // Vérifier si l'utilisateur existe déjà
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                TempData["Error"] = "Un utilisateur avec cet email existe déjà.";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                NomComplet = nomComplet ?? email, // Fallback si nomComplet est null
                Role = role,
                EmailConfirmed = true // Permet la connexion immédiate sans confirmation d'email
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                // Vérifie si le rôle existe dans la base, sinon le crée
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    var roleResult = await _roleManager.CreateAsync(new IdentityRole(role));
                    if (!roleResult.Succeeded)
                    {
                        TempData["Error"] = $"Erreur lors de la création du rôle: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}";
                        await _userManager.DeleteAsync(user);
                        return View();
                    }
                }

                // Affectation du rôle au compte créé
                var addToRoleResult = await _userManager.AddToRoleAsync(user, role);
                if (!addToRoleResult.Succeeded)
                {
                    TempData["Error"] = $"Erreur lors de l'assignation du rôle: {string.Join(", ", addToRoleResult.Errors.Select(e => e.Description))}";
                    await _userManager.DeleteAsync(user);
                    return View();
                }

                TempData["Success"] = $"Utilisateur '{nomComplet}' créé avec succès avec le rôle '{role}'.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            TempData["Error"] = $"Erreur lors de la création: {string.Join(", ", result.Errors.Select(e => e.Description))}";
            return View();
        }

        // --- 4. CHANGEMENT DE RÔLE (UPDATE) ---
        // POST: /Admin/Users/ChangeRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(newRole))
            {
                TempData["Error"] = "L'ID utilisateur et le nouveau rôle sont obligatoires.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["Error"] = "Utilisateur non trouvé.";
                return RedirectToAction(nameof(Index));
            }

            if (user.Role == "Client")
            {
                TempData["Error"] = "Impossible de changer le rôle d'un client.";
                return RedirectToAction(nameof(Index));
            }

            // Sécurité : ne pas modifier l'admin principal par erreur
            if (user.Email == "admin@magasin.com" && newRole != "Admin")
            {
                TempData["Error"] = "Impossible de modifier le rôle de l'administrateur principal.";
                return RedirectToAction(nameof(Index));
            }

            // Liste des rôles valides pour changement: uniquement StockManager et Vendeur
            var validRoles = new[] { "StockManager", "Vendeur" };
            if (!validRoles.Contains(newRole))
            {
                TempData["Error"] = $"Le rôle '{newRole}' n'est pas autorisé. Choisissez uniquement: {string.Join(", ", validRoles)}.";
                return RedirectToAction(nameof(Index));
            }

            // Vérifier si le rôle existe, sinon le créer
            if (!await _roleManager.RoleExistsAsync(newRole))
            {
                var roleResult = await _roleManager.CreateAsync(new IdentityRole(newRole));
                if (!roleResult.Succeeded)
                {
                    TempData["Error"] = $"Erreur lors de la création du rôle: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Supprimer les rôles actuels
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    TempData["Error"] = $"Erreur lors de la suppression des anciens rôles: {string.Join(", ", removeResult.Errors.Select(e => e.Description))}";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Ajouter le nouveau rôle
            var addToRoleResult = await _userManager.AddToRoleAsync(user, newRole);
            if (!addToRoleResult.Succeeded)
            {
                TempData["Error"] = $"Erreur lors de l'assignation du rôle: {string.Join(", ", addToRoleResult.Errors.Select(e => e.Description))}";
                // Restaurer les anciens rôles en cas d'échec
                if (currentRoles.Any())
                {
                    await _userManager.AddToRolesAsync(user, currentRoles);
                }
                return RedirectToAction(nameof(Index));
            }

            // Mettre à jour la propriété personnalisée dans ApplicationUser
            user.Role = newRole;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["Warning"] = $"Rôle changé mais erreur lors de la mise à jour du profil: {string.Join(", ", updateResult.Errors.Select(e => e.Description))}";
            }
            else
            {
                TempData["Success"] = $"Rôle de {user.NomComplet} changé en '{newRole}' avec succès.";
            }

            return RedirectToAction(nameof(Index));
        }

        // --- 5. SUPPRESSION D'UN UTILISATEUR (DELETE) ---
        // POST: /Admin/Users/DeleteUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            // Sécurité : Empêcher la suppression de soi-même ou de l'admin principal
            if (user != null && user.Email != "admin@magasin.com")
            {
                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Index));
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
