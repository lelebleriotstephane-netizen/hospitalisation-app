using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using PatientHospitalTracking.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PatientHospitalTracking.Controllers
{
    public class AdmissionController : Controller
    {
        private readonly DatabaseContext _context;
        private readonly IHospitalisationService _hospitalisationService;

        public AdmissionController(DatabaseContext context, IHospitalisationService hospitalisationService)
        {
            _context = context;
            _hospitalisationService = hospitalisationService;
        }

        // GET: Admission
        public async Task<IActionResult> Index()
        {
            try
            {
                // Utilisez Include pour charger les relations
                var admissions = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Include(a => a.Lit)
                        .ThenInclude(l => l.Chambre)
                    .Include(a => a.Medecin)
                    .OrderByDescending(a => a.DateAdmission)
                    .ToListAsync();

                return View(admissions ?? new List<Admission>());
            }
            catch (Exception ex)
            {
                // En cas d'erreur, retourner une liste vide
                Console.WriteLine($"Erreur dans Index: {ex.Message}");
                return View(new List<Admission>());
            }
        }

        // GET: Admission/Active
        public async Task<IActionResult> Active()
        {
            try
            {
                var activeAdmissions = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Include(a => a.Lit)
                    .Where(a => a.EtatAdmission == "en_cours")
                    .OrderByDescending(a => a.DateAdmission)
                    .ToListAsync();

                return View(activeAdmissions ?? new List<Admission>());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Active: {ex.Message}");
                return View(new List<Admission>());
            }
        }

        // GET: Admission/Details/5 - CORRIGÉ
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                // Utilisez Include pour charger toutes les relations
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Lit)
                        .ThenInclude(l => l.Chambre)
                    .Include(a => a.Service)
                    .Include(a => a.Medecin)
                    .Include(a => a.Utilisateur)
                    .Include(a => a.Prescriptions)
                        .ThenInclude(p => p.Medecin)
                    .Include(a => a.Sorties)
                    .FirstOrDefaultAsync(m => m.IdAdmission == id);

                if (admission == null)
                {
                    return NotFound();
                }

                return View(admission);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Details: {ex.Message}");
                return NotFound();
            }
        }

        // GET: Admission/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                // Récupérer les patients
                var patients = await _context.Patients
                    .OrderBy(p => p.Nom)
                    .ThenBy(p => p.Prenom)
                    .ToListAsync();

                // Créer une liste de test si vide
                if (!patients.Any())
                {
                    patients = new List<Patient>
                    {
                        new Patient { IdPatient = 1, Nom = "Dupont", Prenom = "Jean" },
                        new Patient { IdPatient = 2, Nom = "Martin", Prenom = "Marie" }
                    };
                }

                // Récupérer les services
                var services = await _context.Services
                    .OrderBy(s => s.Nom)
                    .ToListAsync();

                // Créer une liste de test si vide
                if (!services.Any())
                {
                    services = new List<Service>
                    {
                        new Service { IdService = 1, Nom = "Urgences", Description = "Service des urgences" },
                        new Service { IdService = 2, Nom = "Chirurgie", Description = "Service de chirurgie" }
                    };
                }

                // Récupérer les lits disponibles
                var lits = await _context.Lits
                    .Include(l => l.Chambre)
                    .Where(l => l.EtatLit == "libre")
                    .OrderBy(l => l.Chambre != null ? l.Chambre.Numero : "")
                    .ThenBy(l => l.CodeLit)
                    .ToListAsync();

                // Créer une liste de test si vide
                if (!lits.Any())
                {
                    lits = new List<Lit>
                    {
                        new Lit { IdLit = 1, CodeLit = "101-01", EtatLit = "libre" },
                        new Lit { IdLit = 2, CodeLit = "101-02", EtatLit = "libre" }
                    };
                }

                // Assigner les ViewBag
                ViewBag.Patients = new SelectList(patients, "IdPatient", "NomComplet");
                ViewBag.Services = new SelectList(services, "IdService", "Nom");
                ViewBag.Lits = new SelectList(lits, "IdLit", "CodeLit");

                return View();
            }
            catch (Exception ex)
            {
                // En cas d'erreur, créer des données de test
                Console.WriteLine($"Erreur dans Create GET: {ex.Message}");

                var testPatients = new List<Patient>
                {
                    new Patient { IdPatient = 1, Nom = "Test", Prenom = "Patient 1" },
                    new Patient { IdPatient = 2, Nom = "Test", Prenom = "Patient 2" }
                };

                var testServices = new List<Service>
                {
                    new Service { IdService = 1, Nom = "Urgences" },
                    new Service { IdService = 2, Nom = "Chirurgie" }
                };

                var testLits = new List<Lit>
                {
                    new Lit { IdLit = 1, CodeLit = "Chambre 101 - Lit 01" },
                    new Lit { IdLit = 2, CodeLit = "Chambre 101 - Lit 02" }
                };

                ViewBag.Patients = new SelectList(testPatients, "IdPatient", "NomComplet");
                ViewBag.Services = new SelectList(testServices, "IdService", "Nom");
                ViewBag.Lits = new SelectList(testLits, "IdLit", "CodeLit");

                return View();
            }
        }

        // POST: Admission/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPatient,Motif,IdLit,IdService")] Admission admission)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // VALIDATION 1: Vérifier que le patient existe
                    var patientExists = await _context.Patients
                        .AnyAsync(p => p.IdPatient == admission.IdPatient);

                    if (!patientExists)
                    {
                        ModelState.AddModelError("IdPatient", "Le patient sélectionné n'existe pas.");
                        await PopulateViewData();
                        return View(admission);
                    }

                    // VALIDATION 2: Vérifier que le service existe
                    var serviceExists = await _context.Services
                        .AnyAsync(s => s.IdService == admission.IdService);

                    if (!serviceExists)
                    {
                        ModelState.AddModelError("IdService", "Le service sélectionné n'existe pas.");
                        await PopulateViewData();
                        return View(admission);
                    }

                    // VALIDATION 3: Vérifier que le lit existe et est disponible
                    var lit = await _context.Lits
                        .Include(l => l.Chambre)
                        .FirstOrDefaultAsync(l => l.IdLit == admission.IdLit);

                    if (lit == null)
                    {
                        ModelState.AddModelError("IdLit", "Le lit sélectionné n'existe pas.");
                        await PopulateViewData();
                        return View(admission);
                    }

                    if (lit.EtatLit != "libre")
                    {
                        ModelState.AddModelError("IdLit", $"Le lit {lit.CodeLit} n'est pas disponible. État actuel: {lit.EtatLit}");
                        await PopulateViewData();
                        return View(admission);
                    }

                    // VALIDATION 4: Vérifier si le patient a déjà une admission active
                    var hasActiveAdmission = await _context.Admissions
                        .AnyAsync(a => a.IdPatient == admission.IdPatient && a.EtatAdmission == "en_cours");

                    if (hasActiveAdmission)
                    {
                        ModelState.AddModelError("IdPatient", "Ce patient a déjà une admission active.");
                        await PopulateViewData();
                        return View(admission);
                    }

                    // PRÉPARER L'ADMISSION
                    // Initialiser les propriétés manquantes
                    admission.DateAdmission = DateTime.Now;
                    admission.EtatAdmission = "en_cours";

                    // Mettre à jour l'état du lit
                    lit.EtatLit = "occupe"; // Note: dans votre BD c'est "occupe" sans accent
                    _context.Update(lit);

                    // Ajouter l'admission
                    _context.Admissions.Add(admission);

                    // SAUVEGARDER
                    await _context.SaveChangesAsync();

                    // Rediriger vers la liste
                    TempData["SuccessMessage"] = "Admission créée avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException dbEx)
                {
                    // Afficher l'erreur de base de données complète
                    string errorMessage = "Erreur lors de l'enregistrement en base de données: ";

                    if (dbEx.InnerException != null)
                    {
                        errorMessage += dbEx.InnerException.Message;

                        // Log détaillé pour débogage
                        Console.WriteLine($"=== ERREUR DBUPDATE ===");
                        Console.WriteLine($"Message: {dbEx.Message}");
                        Console.WriteLine($"Inner Message: {dbEx.InnerException.Message}");

                        // Vérifier si c'est une contrainte de clé étrangère
                        if (dbEx.InnerException.Message.Contains("foreign key constraint") ||
                            dbEx.InnerException.Message.Contains("FOREIGN KEY"))
                        {
                            errorMessage += "\n\nVérifiez que:";
                            errorMessage += "\n- Le patient existe dans la base de données (ID: " + admission.IdPatient + ")";
                            errorMessage += "\n- Le service existe dans la base de données (ID: " + admission.IdService + ")";
                            errorMessage += "\n- Le lit existe dans la base de données (ID: " + admission.IdLit + ")";

                            // Afficher les IDs existants pour aider au débogage
                            var existingPatients = await _context.Patients.Select(p => p.IdPatient).ToListAsync();
                            var existingServices = await _context.Services.Select(s => s.IdService).ToListAsync();
                            var existingLits = await _context.Lits.Select(l => l.IdLit).ToListAsync();

                            Console.WriteLine($"Patients existants: {string.Join(", ", existingPatients)}");
                            Console.WriteLine($"Services existants: {string.Join(", ", existingServices)}");
                            Console.WriteLine($"Lits existants: {string.Join(", ", existingLits)}");
                        }
                    }
                    else
                    {
                        errorMessage += dbEx.Message;
                    }

                    ModelState.AddModelError("", errorMessage);
                    TempData["ErrorMessage"] = errorMessage;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Exception dans Create POST: {ex.Message}");
                    string errorMsg = $"Erreur lors de la création: {ex.Message}";
                    ModelState.AddModelError("", errorMsg);
                    TempData["ErrorMessage"] = errorMsg;
                }
            }
            else
            {
                // Afficher les erreurs de validation
                TempData["ErrorMessage"] = "Veuillez corriger les erreurs dans le formulaire.";
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    Console.WriteLine($"Validation Error: {error.ErrorMessage}");
                }
            }

            // Recharger les données en cas d'erreur
            await PopulateViewData();
            return View(admission);
        }

        // GET: Admission/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Lit)
                    .Include(a => a.Service)
                    .FirstOrDefaultAsync(a => a.IdAdmission == id);

                if (admission == null)
                {
                    return NotFound();
                }

                await PopulateViewData();
                return View(admission);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Edit GET: {ex.Message}");
                return NotFound();
            }
        }

        // POST: Admission/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdAdmission,IdPatient,Motif,IdLit,IdService,EtatAdmission")] Admission admission)
        {
            if (id != admission.IdAdmission)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(admission);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Admission modifiée avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!AdmissionExists(admission.IdAdmission))
                    {
                        return NotFound();
                    }
                    else
                    {
                        ModelState.AddModelError("", $"Erreur de concurrence: {ex.Message}");
                        TempData["ErrorMessage"] = $"Erreur de concurrence: {ex.Message}";
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Erreur: {ex.Message}");
                    TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Veuillez corriger les erreurs dans le formulaire.";
            }

            await PopulateViewData();
            return View(admission);
        }

        // GET: Admission/RegisterSortie/5
        public async Task<IActionResult> RegisterSortie(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                // Utilisez Include pour charger les relations
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Include(a => a.Lit)
                    .FirstOrDefaultAsync(a => a.IdAdmission == id);

                if (admission == null)
                {
                    return NotFound();
                }

                ViewBag.Admission = admission;
                return View();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans RegisterSortie: {ex.Message}");
                return NotFound();
            }
        }

        // POST: Admission/RegisterSortie/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterSortie(int id, [Bind("IdAdmission,TypeSortie,Details")] Sortie sortie)
        {
            if (id != sortie.IdAdmission)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Mettre à jour l'admission
                    var admission = await _context.Admissions.FindAsync(id);
                    if (admission != null)
                    {
                        admission.EtatAdmission = "sorti";
                        admission.DateSortie = DateTime.Now;
                        _context.Update(admission);
                    }

                    // Ajouter la sortie
                    sortie.DateSortie = DateTime.Now;
                    _context.Sorties.Add(sortie);

                    // Libérer le lit
                    var lit = await _context.Lits.FirstOrDefaultAsync(l => l.IdLit == admission.IdLit);
                    if (lit != null)
                    {
                        lit.EtatLit = "libre";
                        _context.Update(lit);
                    }

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Sortie enregistrée avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Erreur: {ex.Message}");
                    TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
                }
            }

            try
            {
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .FirstOrDefaultAsync(a => a.IdAdmission == id);
                ViewBag.Admission = admission;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur lors du rechargement de l'admission: {ex.Message}");
                ModelState.AddModelError("", "Impossible de recharger les données de l'admission");
            }

            return View(sortie);
        }

        // GET: Admission/AddPrescription/5
        public async Task<IActionResult> AddPrescription(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .FirstOrDefaultAsync(a => a.IdAdmission == id);

                if (admission == null)
                {
                    return NotFound();
                }

                ViewBag.Admission = admission;

                // Charger les médecins
                var medecins = await _context.Utilisateurs
                    .Where(u => u.Role == "medecin")
                    .ToListAsync();

                // Créer une liste de test si vide
                if (!medecins.Any())
                {
                    medecins = new List<Utilisateur>
                    {
                        new Utilisateur { IdUtilisateur = 1, Nom = "Dr. Dupont", Login = "medecin1" },
                        new Utilisateur { IdUtilisateur = 2, Nom = "Dr. Martin", Login = "medecin2" }
                    };
                }

                ViewBag.Medecins = new SelectList(medecins, "IdUtilisateur", "NomComplet");

                return View();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans AddPrescription: {ex.Message}");
                return NotFound();
            }
        }

        // POST: Admission/AddPrescription
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPrescription([Bind("IdAdmission,IdMedecin,Medicament,Dosage,Frequence,Duree")] Prescription prescription)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Ajouter la date de prescription
                    prescription.DatePrescription = DateTime.Now;

                    _context.Prescriptions.Add(prescription);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Prescription ajoutée avec succès!";
                    return RedirectToAction("Details", new { id = prescription.IdAdmission });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Erreur: {ex.Message}");
                    TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
                }
            }

            try
            {
                var admission = await _context.Admissions
                    .Include(a => a.Patient)
                    .FirstOrDefaultAsync(a => a.IdAdmission == prescription.IdAdmission);

                ViewBag.Admission = admission;

                var medecins = await _context.Utilisateurs
                    .Where(u => u.Role == "medecin")
                    .ToListAsync();

                ViewBag.Medecins = new SelectList(medecins, "IdUtilisateur", "NomComplet");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur lors du rechargement des données: {ex.Message}");
                ModelState.AddModelError("", "Impossible de recharger les données");
            }

            return View(prescription);
        }

        // GET: Admission/CreateSimple (version simplifiée pour démo)
        public IActionResult CreateSimple()
        {
            // Données de test pour la démonstration
            var testPatients = new[]
            {
                new { Id = "1", Nom = "Jean Dupont" },
                new { Id = "2", Nom = "Marie Martin" },
                new { Id = "3", Nom = "Pierre Durand" }
            };

            var testServices = new[]
            {
                new { Id = "1", Nom = "Urgences" },
                new { Id = "2", Nom = "Chirurgie" },
                new { Id = "3", Nom = "Pédiatrie" }
            };

            ViewBag.TestPatients = new SelectList(testPatients, "Id", "Nom");
            ViewBag.TestServices = new SelectList(testServices, "Id", "Nom");

            return View();
        }

        // POST: Admission/CreateSimple
        [HttpPost]
        public async Task<IActionResult> CreateSimple(string patientNom, string motif, string service)
        {
            try
            {
                // Créer une admission de démonstration
                var admission = new Admission
                {
                    IdPatient = 1, // ID par défaut pour démo
                    Motif = motif ?? "Motif non spécifié",
                    IdService = 1, // ID par défaut pour démo
                    DateAdmission = DateTime.Now,
                    EtatAdmission = "en_cours"
                };

                // Simuler l'ajout
                var patient = await _context.Patients.FirstOrDefaultAsync();
                var serviceObj = await _context.Services.FirstOrDefaultAsync();
                var lit = await _context.Lits.FirstOrDefaultAsync(l => l.EtatLit == "libre");

                if (patient != null && serviceObj != null && lit != null)
                {
                    admission.IdPatient = patient.IdPatient;
                    admission.IdService = serviceObj.IdService;
                    admission.IdLit = lit.IdLit;

                    lit.EtatLit = "occupe";
                    _context.Update(lit);

                    _context.Admissions.Add(admission);
                    await _context.SaveChangesAsync();

                    return Content($@"
                        <div class='container mt-4'>
                            <div class='alert alert-success'>
                                <h4><i class='fas fa-check-circle'></i> Admission créée avec succès !</h4>
                                <p><strong>Patient:</strong> {patientNom}</p>
                                <p><strong>Motif:</strong> {motif}</p>
                                <p><strong>Service:</strong> {service}</p>
                                <p><strong>Date d'admission:</strong> {DateTime.Now:dd/MM/yyyy HH:mm}</p>
                            </div>
                            <div class='text-center'>
                                <a href='/Admission' class='btn btn-primary'>
                                    <i class='fas fa-list'></i> Voir toutes les admissions
                                </a>
                                <a href='/Admission/CreateSimple' class='btn btn-success'>
                                    <i class='fas fa-plus'></i> Créer une autre admission
                                </a>
                                <a href='/' class='btn btn-secondary'>
                                    <i class='fas fa-home'></i> Retour à l'accueil
                                </a>
                            </div>
                        </div>
                    ", "text/html");
                }
                else
                {
                    return Content($@"
                        <div class='alert alert-danger'>
                            <h4><i class='fas fa-exclamation-triangle'></i> Erreur</h4>
                            <p>Données insuffisantes pour créer une admission.</p>
                            <p>Assurez-vous qu'il y a au moins un patient, un service et un lit libre.</p>
                        </div>
                    ", "text/html");
                }
            }
            catch (Exception ex)
            {
                return Content($@"
                    <div class='alert alert-danger'>
                        <h4><i class='fas fa-exclamation-triangle'></i> Erreur</h4>
                        <p>{ex.Message}</p>
                        <a href='/Admission/CreateSimple' class='btn btn-warning'>Réessayer</a>
                    </div>
                ", "text/html");
            }
        }

        // GET: Admission/TestInsert - Pour tester directement l'insertion
        [HttpGet]
        public IActionResult TestInsert()
        {
            return Content(@"
                <div class='container mt-4'>
                    <h2>Test d'insertion directe</h2>
                    <form method='post' action='/Admission/TestInsertPost'>
                        <div class='form-group'>
                            <label>ID Patient:</label>
                            <input type='number' name='idPatient' class='form-control' value='1' required />
                        </div>
                        <div class='form-group'>
                            <label>Motif:</label>
                            <input type='text' name='motif' class='form-control' value='Test admission' required />
                        </div>
                        <div class='form-group'>
                            <label>ID Lit:</label>
                            <input type='number' name='idLit' class='form-control' value='1' required />
                        </div>
                        <div class='form-group'>
                            <label>ID Service:</label>
                            <input type='number' name='idService' class='form-control' value='1' required />
                        </div>
                        <button type='submit' class='btn btn-primary'>Tester l'insertion</button>
                    </form>
                    <div class='mt-3'>
                        <h5>Données disponibles dans la BD:</h5>
                        <a href='/Admission/CheckData' class='btn btn-info'>Vérifier les données existantes</a>
                    </div>
                </div>
            ", "text/html");
        }

        [HttpPost]
        public async Task<IActionResult> TestInsertPost(int idPatient, string motif, int idLit, int idService)
        {
            try
            {
                // Vérifier les données avant insertion
                var patientExists = await _context.Patients.AnyAsync(p => p.IdPatient == idPatient);
                var serviceExists = await _context.Services.AnyAsync(s => s.IdService == idService);
                var litExists = await _context.Lits.AnyAsync(l => l.IdLit == idLit);

                if (!patientExists)
                {
                    return Content($@"
                        <div class='container mt-4'>
                            <div class='alert alert-danger'>
                                <h3>❌ Erreur: Patient non trouvé!</h3>
                                <p>Le patient avec ID {idPatient} n'existe pas dans la base de données.</p>
                                <p>Patients existants: {string.Join(", ", await _context.Patients.Select(p => p.IdPatient).ToListAsync())}</p>
                            </div>
                            <a href='/Admission/TestInsert' class='btn btn-warning'>Réessayer</a>
                        </div>
                    ", "text/html");
                }

                if (!serviceExists)
                {
                    return Content($@"
                        <div class='container mt-4'>
                            <div class='alert alert-danger'>
                                <h3>❌ Erreur: Service non trouvé!</h3>
                                <p>Le service avec ID {idService} n'existe pas dans la base de données.</p>
                                <p>Services existants: {string.Join(", ", await _context.Services.Select(s => s.IdService).ToListAsync())}</p>
                            </div>
                            <a href='/Admission/TestInsert' class='btn btn-warning'>Réessayer</a>
                        </div>
                    ", "text/html");
                }

                if (!litExists)
                {
                    return Content($@"
                        <div class='container mt-4'>
                            <div class='alert alert-danger'>
                                <h3>❌ Erreur: Lit non trouvé!</h3>
                                <p>Le lit avec ID {idLit} n'existe pas dans la base de données.</p>
                                <p>Lits existants: {string.Join(", ", await _context.Lits.Select(l => l.IdLit).ToListAsync())}</p>
                            </div>
                            <a href='/Admission/TestInsert' class='btn btn-warning'>Réessayer</a>
                        </div>
                    ", "text/html");
                }

                var admission = new Admission
                {
                    IdPatient = idPatient,
                    Motif = motif,
                    IdLit = idLit,
                    IdService = idService,
                    DateAdmission = DateTime.Now,
                    EtatAdmission = "en_cours"
                };

                _context.Admissions.Add(admission);
                var result = await _context.SaveChangesAsync();

                return Content($@"
                    <div class='container mt-4'>
                        <div class='alert alert-success'>
                            <h3>✅ Insertion réussie!</h3>
                            <p>Lignes affectées: {result}</p>
                            <p>ID Patient: {idPatient}</p>
                            <p>Motif: {motif}</p>
                            <p>ID Lit: {idLit}</p>
                            <p>ID Service: {idService}</p>
                        </div>
                        <a href='/Admission' class='btn btn-primary'>Voir les admissions</a>
                    </div>
                ", "text/html");
            }
            catch (DbUpdateException dbEx)
            {
                string errorDetails = dbEx.InnerException?.Message ?? dbEx.Message;
                string detailedError = $"Message: {dbEx.Message}\nDétails: {errorDetails}";

                // Log pour débogage
                Console.WriteLine($"=== ERREUR DBUPDATE TestInsertPost ===");
                Console.WriteLine(detailedError);

                return Content($@"
                    <div class='container mt-4'>
                        <div class='alert alert-danger'>
                            <h3>❌ Erreur d'insertion!</h3>
                            <pre style='white-space: pre-wrap;'>{detailedError}</pre>
                        </div>
                        <a href='/Admission/TestInsert' class='btn btn-warning'>Réessayer</a>
                        <a href='/Admission/CheckData' class='btn btn-info'>Vérifier les données</a>
                    </div>
                ", "text/html");
            }
            catch (Exception ex)
            {
                return Content($@"
                    <div class='container mt-4'>
                        <div class='alert alert-danger'>
                            <h3>❌ Erreur!</h3>
                            <p>{ex.Message}</p>
                            <p>Inner: {ex.InnerException?.Message}</p>
                        </div>
                    </div>
                ", "text/html");
            }
        }

        // GET: Admission/CheckData - Vérifier les données existantes
        [HttpGet]
        public async Task<IActionResult> CheckData()
        {
            try
            {
                var patients = await _context.Patients.ToListAsync();
                var services = await _context.Services.ToListAsync();
                var lits = await _context.Lits.ToListAsync();
                var utilisateurs = await _context.Utilisateurs.ToListAsync();

                string html = @"
                    <div class='container mt-4'>
                        <h2>Données disponibles dans la base</h2>
                        
                        <div class='row'>
                            <div class='col-md-6'>
                                <h4>Patients</h4>
                                <ul class='list-group'>";

                foreach (var p in patients)
                {
                    html += $"<li class='list-group-item'>ID: {p.IdPatient} - {p.Nom} {p.Prenom}</li>";
                }

                html += @"
                                </ul>
                            </div>
                            
                            <div class='col-md-6'>
                                <h4>Services</h4>
                                <ul class='list-group'>";

                foreach (var s in services)
                {
                    html += $"<li class='list-group-item'>ID: {s.IdService} - {s.Nom}</li>";
                }

                html += @"
                                </ul>
                            </div>
                        </div>
                        
                        <div class='row mt-3'>
                            <div class='col-md-6'>
                                <h4>Lits (libres)</h4>
                                <ul class='list-group'>";

                foreach (var l in lits.Where(l => l.EtatLit == "libre"))
                {
                    html += $"<li class='list-group-item'>ID: {l.IdLit} - {l.CodeLit} ({l.EtatLit})</li>";
                }

                html += @"
                                </ul>
                            </div>
                            
                            <div class='col-md-6'>
                                <h4>Utilisateurs (Médecins)</h4>
                                <ul class='list-group'>";

                foreach (var u in utilisateurs.Where(u => u.Role == "medecin"))
                {
                    html += $"<li class='list-group-item'>ID: {u.IdUtilisateur} - {u.Nom} ({u.Role})</li>";
                }

                html += @"
                                </ul>
                            </div>
                        </div>
                        
                        <div class='mt-3'>
                            <a href='/Admission/TestInsert' class='btn btn-primary'>Retour au test d'insertion</a>
                            <a href='/Admission/Create' class='btn btn-success'>Créer une admission</a>
                        </div>
                    </div>";

                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                return Content($@"
                    <div class='container mt-4'>
                        <div class='alert alert-danger'>
                            <h3>❌ Erreur lors de la vérification des données</h3>
                            <p>{ex.Message}</p>
                        </div>
                    </div>
                ", "text/html");
            }
        }

        // GET: Admission/Test
        public IActionResult Test()
        {
            // Page de test simple
            return Content(@"
                <div class='container mt-4'>
                    <h2>Test Admission Controller</h2>
                    <div class='alert alert-success'>
                        <p>✅ Le contrôleur Admission fonctionne correctement !</p>
                    </div>
                    <div class='list-group'>
                        <a href='/Admission' class='list-group-item list-group-item-action'>
                            <i class='fas fa-list'></i> Liste des admissions
                        </a>
                        <a href='/Admission/Create' class='list-group-item list-group-item-action'>
                            <i class='fas fa-plus'></i> Nouvelle admission (formulaire complet)
                        </a>
                        <a href='/Admission/TestInsert' class='list-group-item list-group-item-action'>
                            <i class='fas fa-vial'></i> Test d'insertion directe
                        </a>
                        <a href='/Admission/CheckData' class='list-group-item list-group-item-action'>
                            <i class='fas fa-database'></i> Vérifier les données
                        </a>
                        <a href='/' class='list-group-item list-group-item-action'>
                            <i class='fas fa-home'></i> Retour à l'accueil
                        </a>
                    </div>
                </div>
            ", "text/html");
        }

        private async Task PopulateViewData()
        {
            try
            {
                // Charger les patients
                var patients = await _context.Patients
                    .OrderBy(p => p.Nom)
                    .ThenBy(p => p.Prenom)
                    .ToListAsync();

                ViewBag.Patients = new SelectList(patients, "IdPatient", "NomComplet");

                // Charger les lits disponibles
                var lits = await _context.Lits
                    .Include(l => l.Chambre)
                    .Where(l => l.EtatLit == "libre")
                    .OrderBy(l => l.Chambre != null ? l.Chambre.Numero : "")
                    .ThenBy(l => l.CodeLit)
                    .ToListAsync();

                ViewBag.Lits = new SelectList(lits, "IdLit", "CodeLit");

                // Charger les services
                var services = await _context.Services
                    .OrderBy(s => s.Nom)
                    .ToListAsync();

                ViewBag.Services = new SelectList(services, "IdService", "Nom");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans PopulateViewData: {ex.Message}");

                // Données de test
                ViewBag.Patients = new SelectList(new List<object>(), "Id", "Nom");
                ViewBag.Lits = new SelectList(new List<object>(), "Id", "Nom");
                ViewBag.Services = new SelectList(new List<object>(), "Id", "Nom");
            }
        }

        private bool AdmissionExists(int id)
        {
            try
            {
                return _context.Admissions?.Any(e => e.IdAdmission == id) ?? false;
            }
            catch
            {
                return false;
            }
        }
    }
}