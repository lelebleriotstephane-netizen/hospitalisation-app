using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace PatientHospitalTracking.Controllers
{
    public class HomeController : Controller
    {
        private readonly DatabaseContext _context;

        public HomeController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: Home/Index (Tableau de bord)
        public async Task<IActionResult> Index()
        {
            try
            {
                // Vérifier si l'utilisateur est connecté
                var userRole = HttpContext.Session.GetString("UserRole");
                if (string.IsNullOrEmpty(userRole))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Calculer les statistiques
                var today = DateTime.Today;

                var viewModel = new DashboardViewModel
                {
                    // Patients
                    TotalPatients = await _context.Patients.CountAsync(),
                    PatientsAujourdhui = await _context.Patients
                        .Where(p => p.DateCreation.HasValue &&
                                   p.DateCreation.Value.Date == today)
                        .CountAsync(),

                    // Admissions
                    TotalAdmissions = await _context.Admissions.CountAsync(),
                    AdmissionsActives = await _context.Admissions
                        .Where(a => a.EtatAdmission == "en_cours")
                        .CountAsync(),
                    AdmissionsAujourdhui = await _context.Admissions
                        .Where(a => a.DateAdmission.HasValue &&
                                   a.DateAdmission.Value.Date == today)
                        .CountAsync(),

                    // Lits
                    TotalLits = await _context.Lits.CountAsync(),
                    LitsDisponibles = await _context.Lits
                        .Where(l => l.EtatLit == "libre")
                        .CountAsync(),
                    LitsOccupes = await _context.Lits
                        .Where(l => l.EtatLit == "occupe" || l.EtatLit == "en_cours")
                        .CountAsync(),

                    // Services
                    TotalServices = await _context.Services.CountAsync(),

                    // Dernières admissions
                    DernieresAdmissions = await _context.Admissions
                        .Include(a => a.Patient)
                        .Include(a => a.Service)
                        .Include(a => a.Lit)
                        .OrderByDescending(a => a.DateAdmission)
                        .Take(10)
                        .ToListAsync(),

                    // Derniers patients
                    DerniersPatients = await _context.Patients
                        .OrderByDescending(p => p.DateCreation)
                        .Take(10)
                        .ToListAsync()
                };

                // Log pour débogage (à retirer en production)
                Console.WriteLine($"Patients aujourd'hui: {viewModel.PatientsAujourdhui}");
                Console.WriteLine($"Total admissions: {viewModel.TotalAdmissions}");
                Console.WriteLine($"Admissions actives: {viewModel.AdmissionsActives}");

                return View(viewModel);
            }
            catch (Exception ex)
            {
                // En cas d'erreur, log plus détaillé
                Console.WriteLine($"Erreur dans Index: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                // Retourner un tableau de bord avec des valeurs par défaut
                var emptyModel = new DashboardViewModel();
                ViewBag.ErrorMessage = "Erreur lors du chargement des statistiques";
                return View(emptyModel);
            }
        }

        // Action pour obtenir des statistiques JSON (pour débogage)
        public async Task<IActionResult> GetStats()
        {
            try
            {
                var stats = new
                {
                    Patients = await _context.Patients.CountAsync(),
                    Admissions = await _context.Admissions.CountAsync(),
                    Lits = await _context.Lits.CountAsync(),
                    Services = await _context.Services.CountAsync(),
                    HasData = await _context.Patients.AnyAsync()
                };

                return Json(stats);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        // GET: Home/About
        public IActionResult About()
        {
            return View();
        }

        // GET: Home/Contact
        public IActionResult Contact()
        {
            return View();
        }

        // GET: Home/Privacy
        public IActionResult Privacy()
        {
            return View();
        }
    }

    // ViewModel pour le tableau de bord
    public class DashboardViewModel
    {
        // Patients
        public int TotalPatients { get; set; }
        public int PatientsAujourdhui { get; set; }

        // Admissions
        public int TotalAdmissions { get; set; }
        public int AdmissionsActives { get; set; }
        public int AdmissionsAujourdhui { get; set; }

        // Lits
        public int TotalLits { get; set; }
        public int LitsDisponibles { get; set; }
        public int LitsOccupes { get; set; }

        // Services
        public int TotalServices { get; set; }

        // Listes
        public List<Admission> DernieresAdmissions { get; set; } = new List<Admission>();
        public List<Patient> DerniersPatients { get; set; } = new List<Patient>();
    }
}