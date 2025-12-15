using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace PatientHospitalTracking.Controllers
{
    public class AccountController : Controller
    {
        private readonly DatabaseContext _context;

        public AccountController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: Account/Login
        public IActionResult Login()
        {
            // Si déjà connecté, rediriger vers l'accueil
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("UserId")))
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }


        // AJOUTEZ CETTE MÉTHODE DANS HOMECONTROLLER
        [HttpGet]
        public IActionResult TestDatabase()
        {
            try
            {
                // Utilisez votre contexte existant
                var canConnect = _context.Database.CanConnect();

                if (canConnect)
                {
                    // Test 1: Compter les patients
                    var patientCount = _context.Patients.Count();

                    // Test 2: Insérer un patient de test
                    var testPatient = new Patient
                    {
                        Nom = "TestDepuisHome",
                        Prenom = "Controller",
                        DateNaissance = new DateTime(1990, 1, 1),
                        Sexe = "M",
                        Telephone = "0123456789",
                        Adresse = "Test Adresse"
                    };

                    _context.Patients.Add(testPatient);
                    var result = _context.SaveChanges();

                    // Test 3: Récupérer le dernier patient
                    var lastPatient = _context.Patients
                        .OrderByDescending(p => p.IdPatient)
                        .FirstOrDefault();

                    ViewBag.Message = "✅ Connexion BD réussie!";
                    ViewBag.PatientCount = patientCount;
                    ViewBag.SaveResult = $"Insertion: {result} ligne(s) affectée(s)";
                    ViewBag.LastPatientId = lastPatient?.IdPatient;
                    ViewBag.LastPatientName = $"{lastPatient?.Nom} {lastPatient?.Prenom}";
                }
                else
                {
                    ViewBag.Message = "❌ Impossible de se connecter à la BD";
                }

                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Message = "❌ Erreur lors du test";
                ViewBag.Error = ex.Message;
                ViewBag.InnerError = ex.InnerException?.Message;
                return View();
            }
        }








        // POST: Account/Login
        [HttpPost]
        public async Task<IActionResult> Login(string login, string motDePasse)
        {
            // Validation simple
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(motDePasse))
            {
                ViewBag.Error = "Veuillez saisir le login et le mot de passe";
                return View();
            }

            try
            {
                // Chercher l'utilisateur dans la base de données
                var utilisateur = await _context.Utilisateurs
                    .FirstOrDefaultAsync(u => u.Login == login && u.MotDePasse == motDePasse);

                if (utilisateur == null)
                {
                    // Pour le développement, accepter un login de test
                    if (login == "lele" && motDePasse == "lele123")
                    {
                        // Créer un utilisateur temporaire pour le développement
                        HttpContext.Session.SetString("UserId", "999");
                        HttpContext.Session.SetString("UserName", "Administrateur (test)");
                        HttpContext.Session.SetString("UserRole", "admin");
                        return RedirectToAction("Index", "Home");
                    }

                    ViewBag.Error = "Login ou mot de passe incorrect";
                    return View();
                }

                // Gérer les valeurs NULL pour Nom et Role
                var nomAfficher = !string.IsNullOrEmpty(utilisateur.Nom)
                    ? utilisateur.Nom
                    : utilisateur.Login;

                var roleAfficher = !string.IsNullOrEmpty(utilisateur.Role)
                    ? utilisateur.Role
                    : "user";

                // Stocker dans la session
                HttpContext.Session.SetString("UserId", utilisateur.IdUtilisateur.ToString());
                HttpContext.Session.SetString("UserName", nomAfficher);
                HttpContext.Session.SetString("UserRole", roleAfficher);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                // En cas d'erreur, permettre un login de secours
                Console.WriteLine($"Erreur de connexion: {ex.Message}");

                // Mode développement : accepter n'importe quel login
                if (login == "lele" && motDePasse == "lele123")
                {
                    HttpContext.Session.SetString("UserId", "1");
                    HttpContext.Session.SetString("UserName", "Administrateur");
                    HttpContext.Session.SetString("UserRole", "admin");
                    return RedirectToAction("Index", "Home");
                }

                ViewBag.Error = $"Erreur technique. Utilisez 'lele' / 'lele123' pour tester. Détail: {ex.Message}";
                return View();
            }
        }

        // GET: Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // GET: Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([Bind("Nom,Login,MotDePasse,Role")] Utilisateur utilisateur)
        {
            if (ModelState.IsValid)
            {
                // Vérifier si le login existe déjà
                var existingUser = await _context.Utilisateurs
                    .FirstOrDefaultAsync(u => u.Login == utilisateur.Login);

                if (existingUser != null)
                {
                    ViewBag.Error = "Ce login est déjà utilisé";
                    return View(utilisateur);
                }

                // S'assurer que le rôle n'est pas null
                if (string.IsNullOrEmpty(utilisateur.Role))
                {
                    utilisateur.Role = "user";
                }

                _context.Utilisateurs.Add(utilisateur);
                await _context.SaveChangesAsync();

                // Connecter automatiquement après inscription
                HttpContext.Session.SetString("UserId", utilisateur.IdUtilisateur.ToString());
                HttpContext.Session.SetString("UserName", utilisateur.Nom ?? utilisateur.Login);
                HttpContext.Session.SetString("UserRole", utilisateur.Role);

                return RedirectToAction("Index", "Home");
            }
            return View(utilisateur);
        }

        // GET: Account/Users
        public async Task<IActionResult> Users()
        {
            // Vérifier que l'utilisateur est admin
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "admin")
            {
                return RedirectToAction("Login");
            }

            var users = await _context.Utilisateurs
                .OrderBy(u => u.Role)
                .ThenBy(u => u.Nom)
                .ToListAsync();
            return View(users);
        }

        // GET: Account/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            // Vérifier que l'utilisateur est admin
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "admin")
            {
                return RedirectToAction("Login");
            }

            if (id == null)
            {
                return NotFound();
            }

            var utilisateur = await _context.Utilisateurs
                .FirstOrDefaultAsync(m => m.IdUtilisateur == id);
            if (utilisateur == null)
            {
                return NotFound();
            }

            return View(utilisateur);
        }

        // POST: Account/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Vérifier que l'utilisateur est admin
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "admin")
            {
                return RedirectToAction("Login");
            }

            var utilisateur = await _context.Utilisateurs.FindAsync(id);
            if (utilisateur != null)
            {
                _context.Utilisateurs.Remove(utilisateur);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Users));
        }

        // GET: Account/InitDatabase (pour créer l'utilisateur par défaut)
        public async Task<IActionResult> InitDatabase()
        {
            try
            {
                // Vérifier si l'utilisateur admin existe
                var adminExists = await _context.Utilisateurs
                    .AnyAsync(u => u.Login == "lele");

                if (!adminExists)
                {
                    // Créer l'utilisateur admin
                    var adminUser = new Utilisateur
                    {
                        Login = "lele",
                        MotDePasse = "lele123",
                        Nom = "Administrateur",
                        Role = "admin"
                    };

                    _context.Utilisateurs.Add(adminUser);
                    await _context.SaveChangesAsync();

                    return Content("✅ Utilisateur admin créé avec succès !<br>" +
                                  "Login: <strong>lele</strong><br>" +
                                  "Mot de passe: <strong>lele123</strong><br>" +
                                  "<a href='/Account/Login'>Se connecter</a>", "text/html");
                }

                return Content("✅ L'utilisateur admin existe déjà.<br>" +
                              "<a href='/Account/Login'>Se connecter</a>", "text/html");
            }
            catch (Exception ex)
            {
                return Content($"❌ Erreur: {ex.Message}<br>" +
                              "Essayez de créer l'utilisateur directement dans phpMyAdmin.", "text/html");
            }
        }

        // GET: Account/ViewUsers (pour voir les utilisateurs)
        public async Task<IActionResult> ViewUsers()
        {
            try
            {
                var users = await _context.Utilisateurs.ToListAsync();

                var result = "<h2>Utilisateurs dans la base de données :</h2>";
                result += "<table border='1'><tr><th>ID</th><th>Nom</th><th>Login</th><th>Rôle</th></tr>";

                foreach (var user in users)
                {
                    result += $"<tr>" +
                              $"<td>{user.IdUtilisateur}</td>" +
                              $"<td>{user.Nom ?? "NULL"}</td>" +
                              $"<td>{user.Login}</td>" +
                              $"<td>{user.Role ?? "NULL"}</td>" +
                              $"</tr>";
                }

                result += "</table>";
                result += "<br><a href='/Account/InitDatabase'>Créer l'utilisateur admin</a> | ";
                result += "<a href='/Account/Login'>Page de connexion</a>";

                return Content(result, "text/html");
            }
            catch (Exception ex)
            {
                return Content($"❌ Erreur: {ex.Message}<br>Stack: {ex.StackTrace}", "text/html");
            }
        }

        // GET: Account/TestSession (pour tester les sessions)
        public IActionResult TestSession()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userName = HttpContext.Session.GetString("UserName");
            var userRole = HttpContext.Session.GetString("UserRole");

            var result = "<h2>État de la session :</h2>";
            result += $"<ul>" +
                      $"<li>User ID: {userId ?? "Non défini"}</li>" +
                      $"<li>User Name: {userName ?? "Non défini"}</li>" +
                      $"<li>User Role: {userRole ?? "Non défini"}</li>" +
                      $"</ul>";

            result += "<br><h3>Actions :</h3>";
            result += "<a href='/Account/SetSessionTest'>Définir session test</a> | ";
            result += "<a href='/Account/ClearSession'>Effacer session</a> | ";
            result += "<a href='/Account/Login'>Connexion</a> | ";
            result += "<a href='/Account/Logout'>Déconnexion</a>";

            return Content(result, "text/html");
        }

        // GET: Account/SetSessionTest
        public IActionResult SetSessionTest()
        {
            HttpContext.Session.SetString("UserId", "999");
            HttpContext.Session.SetString("UserName", "Utilisateur Test");
            HttpContext.Session.SetString("UserRole", "admin");

            return Content("✅ Session test définie.<br>" +
                          "<a href='/Account/TestSession'>Voir session</a> | " +
                          "<a href='/'>Aller à l'accueil</a>", "text/html");
        }

        // GET: Account/ClearSession
        public IActionResult ClearSession()
        {
            HttpContext.Session.Clear();
            return Content("✅ Session effacée.<br>" +
                          "<a href='/Account/Login'>Page de connexion</a>", "text/html");
        }

        // GET: Account/TestDatabase
        public async Task<IActionResult> TestDatabase()
        {
            try
            {
                // Tester la connexion
                var canConnect = await _context.Database.CanConnectAsync();

                // Tester la table utilisateur
                var userCount = await _context.Utilisateurs.CountAsync();

                var result = "<h2>Test de la base de données :</h2>";
                result += $"<ul>" +
                          $"<li>Connexion: {(canConnect ? "✅ OK" : "❌ Échec")}</li>" +
                          $"<li>Nombre d'utilisateurs: {userCount}</li>" +
                          $"</ul>";

                if (userCount > 0)
                {
                    result += "<br><h3>Utilisateurs trouvés :</h3><ul>";
                    var users = await _context.Utilisateurs.ToListAsync();
                    foreach (var user in users)
                    {
                        result += $"<li>{user.Login} (ID: {user.IdUtilisateur})</li>";
                    }
                    result += "</ul>";
                }

                result += "<br><a href='/Account/InitDatabase'>Créer utilisateur admin</a> | ";
                result += "<a href='/Account/Login'>Se connecter</a>";

                return Content(result, "text/html");
            }
            catch (Exception ex)
            {
                return Content($"❌ Erreur: {ex.Message}", "text/html");
            }
        }
    }
}