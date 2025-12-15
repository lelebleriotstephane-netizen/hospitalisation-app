using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using System.Diagnostics;
using System.Linq;

namespace PatientHospitalTracking.Controllers
{
    public class PatientController : Controller
    {
        private readonly DatabaseContext _context;
        private readonly ILogger<PatientController> _logger;

        public PatientController(DatabaseContext context, ILogger<PatientController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Patient/Index - LISTE DES PATIENTS
        public async Task<IActionResult> Index()
        {
            try
            {
                var patients = await _context.Patients
                    .OrderByDescending(p => p.IdPatient)
                    .ToListAsync();

                return View(patients);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans Index");
                TempData["ErrorMessage"] = $"Erreur de chargement: {ex.Message}";
                return View(new List<Patient>());
            }
        }

        // GET: Patient/Details/5 - DÉTAILS D'UN PATIENT
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(m => m.IdPatient == id);

            if (patient == null)
            {
                return NotFound();
            }

            return View(patient);
        }

        // GET: Patient/Create - AFFICHER LE FORMULAIRE
        public IActionResult Create()
        {
            var model = new Patient
            {
                DateNaissance = DateTime.Now.AddYears(-30),
                Sexe = "M"
            };
            return View(model);
        }

        // POST: Patient/Create - ENREGISTRER LE PATIENT (CORRIGÉ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Patient patient)
        {
            try
            {
                // Journalisation
                _logger.LogInformation("Tentative création patient: {Nom} {Prenom}", patient.Nom, patient.Prenom);

                // Validation manuelle
                if (string.IsNullOrWhiteSpace(patient.Nom))
                {
                    ModelState.AddModelError("Nom", "Le nom est requis");
                }

                if (string.IsNullOrWhiteSpace(patient.Prenom))
                {
                    ModelState.AddModelError("Prenom", "Le prénom est requis");
                }

                if (patient.DateNaissance > DateTime.Now)
                {
                    ModelState.AddModelError("DateNaissance", "Date de naissance invalide");
                }

                if (ModelState.IsValid)
                {
                    // IMPORTANT: Ne pas définir DateCreation ici s'il n'existe pas dans la BD
                    // Si la colonne dateCreation existe dans la BD, décommentez la ligne suivante:
                     patient.DateCreation = DateTime.Now;

                    _context.Patients.Add(patient);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Patient créé avec ID: {Id}", patient.IdPatient);
                    TempData["SuccessMessage"] = $"Patient {patient.Nom} {patient.Prenom} créé avec succès!";

                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    // Afficher les erreurs de validation
                    foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                    {
                        _logger.LogWarning("Erreur validation: {ErrorMessage}", error.ErrorMessage);
                    }

                    TempData["ErrorMessage"] = "Veuillez corriger les erreurs dans le formulaire.";
                    return View(patient);
                }
            }
            catch (DbUpdateException dbEx)
            {
                string errorMessage = "Erreur d'enregistrement en base de données.";

                if (dbEx.InnerException != null)
                {
                    errorMessage += $" Détail: {dbEx.InnerException.Message}";

                    // Si c'est une erreur de colonne manquante
                    if (dbEx.InnerException.Message.Contains("dateCreation"))
                    {
                        errorMessage = "ERREUR: La colonne 'dateCreation' n'existe pas dans la table 'patient'. ";
                        errorMessage += "Exécutez cette commande SQL: ";
                        errorMessage += "ALTER TABLE patient ADD COLUMN dateCreation DATETIME DEFAULT CURRENT_TIMESTAMP;";
                    }
                }

                _logger.LogError(dbEx, "Erreur DbUpdateException");
                ModelState.AddModelError("", errorMessage);
                TempData["ErrorMessage"] = errorMessage;

                return View(patient);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur générale dans Create");
                ModelState.AddModelError("", $"Erreur: {ex.Message}");
                TempData["ErrorMessage"] = $"Erreur: {ex.Message}";

                return View(patient);
            }
        }

        // GET: Patient/Edit/5 - MODIFIER UN PATIENT
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients.FindAsync(id);
            if (patient == null)
            {
                return NotFound();
            }
            return View(patient);
        }

        // POST: Patient/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Patient patient)
        {
            if (id != patient.IdPatient)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(patient);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Patient modifié avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PatientExists(patient.IdPatient))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return View(patient);
        }

        // GET: Patient/Delete/5 - SUPPRIMER UN PATIENT
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var patient = await _context.Patients
                .FirstOrDefaultAsync(m => m.IdPatient == id);

            if (patient == null)
            {
                return NotFound();
            }

            return View(patient);
        }

        // POST: Patient/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var patient = await _context.Patients.FindAsync(id);
            if (patient != null)
            {
                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Patient supprimé avec succès!";
            }

            return RedirectToAction(nameof(Index));
        }

        // ACTION DE TEST SIMPLE
        public IActionResult TestSimple()
        {
            return Content(@"
                <html>
                <head>
                    <title>Test Simple</title>
                    <link href='https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css' rel='stylesheet'>
                </head>
                <body>
                    <div class='container mt-5'>
                        <h2>Test Simple - PatientController</h2>
                        <p>Si vous voyez cette page, le contrôleur fonctionne!</p>
                        
                        <div class='mt-3'>
                            <a href='/Patient' class='btn btn-primary'>Voir les patients</a>
                            <a href='/Patient/Create' class='btn btn-success'>Ajouter un patient</a>
                            <a href='/' class='btn btn-secondary'>Accueil</a>
                        </div>
                    </div>
                </body>
                </html>
            ", "text/html");
        }

        private bool PatientExists(int id)
        {
            return _context.Patients.Any(e => e.IdPatient == id);
        }

        // ENLEVEZ TOUTES LES AUTRES MÉTHODES DE TEST (TestSql, TestCreateDirect, DebugInfo, etc.)
        // Gardez seulement les méthodes CRUD de base ci-dessus
    }
}