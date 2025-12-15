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
    public class ChambreController : Controller
    {
        private readonly DatabaseContext _context;
        private readonly IHospitalisationService _hospitalisationService;

        public ChambreController(DatabaseContext context, IHospitalisationService hospitalisationService)
        {
            _context = context;
            _hospitalisationService = hospitalisationService;
        }

        // GET: Chambre
        public async Task<IActionResult> Index()
        {
            try
            {
                var chambres = await _hospitalisationService.GetAllChambresAsync() ?? new List<Chambre>();

                // Calculer les statistiques pour chaque chambre
                foreach (var chambre in chambres)
                {
                    var lits = await _hospitalisationService.GetLitsByChambreIdAsync(chambre.IdChambre) ?? new List<Lit>();
                    chambre.LitsLibres = lits.Count(l => l.EtatLit == "libre");
                    chambre.LitsOccupes = lits.Count(l => l.EtatLit == "occupe");
                }

                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Index.cshtml", chambres);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Index: {ex.Message}");
                // Spécifier le chemin complet de la vue avec liste vide
                return View("~/Views/Chambre/Index.cshtml", new List<Chambre>());
            }
        }

        // GET: Chambre/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var chambre = await _context.Chambres
                    .Include(c => c.Service)
                    .Include(c => c.Lits)
                    .FirstOrDefaultAsync(c => c.IdChambre == id);

                if (chambre == null)
                {
                    return NotFound();
                }

                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Details.cshtml", chambre);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Details: {ex.Message}");
                return NotFound();
            }
        }

        // GET: Chambre/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                await PopulateViewData();
                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Create.cshtml");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Create GET: {ex.Message}");
                await PopulateViewData();
                return View("~/Views/Chambre/Create.cshtml");
            }
        }

        // POST: Chambre/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Numero,TypeChambre,Capacite,IdService")] Chambre chambre)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(chambre);
                    await _context.SaveChangesAsync();

                    // Créer les lits automatiquement
                    if (chambre.Capacite.HasValue)
                    {
                        for (int i = 1; i <= chambre.Capacite.Value; i++)
                        {
                            var lit = new Lit
                            {
                                CodeLit = $"{chambre.Numero}-{i:D2}",
                                EtatLit = "libre",
                                IdChambre = chambre.IdChambre
                            };
                            _context.Add(lit);
                        }
                        await _context.SaveChangesAsync();
                    }

                    TempData["SuccessMessage"] = "Chambre créée avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Erreur lors de la création: {ex.Message}");
                    TempData["ErrorMessage"] = $"Erreur: {ex.Message}";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Veuillez corriger les erreurs dans le formulaire.";
            }

            await PopulateViewData();
            // Spécifier le chemin complet de la vue
            return View("~/Views/Chambre/Create.cshtml", chambre);
        }

        // GET: Chambre/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var chambre = await _context.Chambres.FindAsync(id);
                if (chambre == null)
                {
                    return NotFound();
                }

                await PopulateViewData();
                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Edit.cshtml", chambre);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Edit GET: {ex.Message}");
                return NotFound();
            }
        }

        // POST: Chambre/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdChambre,Numero,TypeChambre,Capacite,IdService")] Chambre chambre)
        {
            if (id != chambre.IdChambre)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(chambre);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Chambre modifiée avec succès!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!ChambreExists(chambre.IdChambre))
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
            // Spécifier le chemin complet de la vue
            return View("~/Views/Chambre/Edit.cshtml", chambre);
        }

        // GET: Chambre/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var chambre = await _context.Chambres
                    .Include(c => c.Service)
                    .FirstOrDefaultAsync(m => m.IdChambre == id);

                if (chambre == null)
                {
                    return NotFound();
                }

                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Delete.cshtml", chambre);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Delete GET: {ex.Message}");
                return NotFound();
            }
        }

        // POST: Chambre/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var chambre = await _context.Chambres.FindAsync(id);
                if (chambre != null)
                {
                    // Vérifier si la chambre a des lits
                    var hasLits = await _context.Lits.AnyAsync(l => l.IdChambre == id);

                    if (hasLits)
                    {
                        TempData["ErrorMessage"] = "Impossible de supprimer la chambre car elle contient des lits.";
                        return RedirectToAction(nameof(Index));
                    }

                    _context.Chambres.Remove(chambre);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Chambre supprimée avec succès!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Erreur lors de la suppression: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Chambre/Lits/5
        public async Task<IActionResult> Lits(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var chambre = await _context.Chambres
                    .Include(c => c.Service)
                    .FirstOrDefaultAsync(c => c.IdChambre == id);

                if (chambre == null)
                {
                    return NotFound();
                }

                var lits = await _hospitalisationService.GetLitsByChambreIdAsync(id.Value) ?? new List<Lit>();
                ViewBag.Chambre = chambre;

                // Spécifier le chemin complet de la vue
                return View("~/Views/Chambre/Lits.cshtml", lits);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans Lits: {ex.Message}");
                return NotFound();
            }
        }

        // GET: Chambre/Test - Page de test pour vérifier le contrôleur
        [HttpGet]
        public IActionResult Test()
        {
            return Content(@"
                <div class='container mt-4'>
                    <h2>Test Chambre Controller</h2>
                    <div class='alert alert-success'>
                        <p>✅ Le contrôleur Chambre fonctionne correctement !</p>
                    </div>
                    <div class='list-group'>
                        <a href='/Chambre' class='list-group-item list-group-item-action'>
                            <i class='fas fa-list'></i> Liste des chambres
                        </a>
                        <a href='/Chambre/Create' class='list-group-item list-group-item-action'>
                            <i class='fas fa-plus'></i> Nouvelle chambre
                        </a>
                        <a href='/Chambre/DebugViews' class='list-group-item list-group-item-action'>
                            <i class='fas fa-bug'></i> Debug Views
                        </a>
                        <a href='/' class='list-group-item list-group-item-action'>
                            <i class='fas fa-home'></i> Retour à l'accueil
                        </a>
                    </div>
                </div>
            ", "text/html");
        }

        // GET: Chambre/DebugViews - Debug pour vérifier les vues
        [HttpGet]
        public IActionResult DebugViews()
        {
            var output = new System.Text.StringBuilder();
            output.AppendLine("<div class='container mt-4'>");
            output.AppendLine("<h2>Debug Views</h2>");
            output.AppendLine("<pre style='background: #f8f9fa; padding: 15px; border-radius: 5px;'>");

            var viewsPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Views");

            output.AppendLine($"Répertoire courant: {Directory.GetCurrentDirectory()}");
            output.AppendLine($"\nChemin des vues: {viewsPath}");

            if (Directory.Exists(viewsPath))
            {
                // Vérifiez le dossier Chambre
                var chambrePath = System.IO.Path.Combine(viewsPath, "Chambre");
                output.AppendLine($"\n=== Dossier Chambre ===");

                if (Directory.Exists(chambrePath))
                {
                    output.AppendLine($"EXISTE: {chambrePath}");
                    var files = Directory.GetFiles(chambrePath, "*.cshtml");

                    if (files.Any())
                    {
                        foreach (var file in files)
                        {
                            var fileName = System.IO.Path.GetFileName(file);
                            var fileInfo = new System.IO.FileInfo(file);
                            output.AppendLine($"  ✓ {fileName} ({fileInfo.Length} bytes, {fileInfo.LastWriteTime})");
                        }
                    }
                    else
                    {
                        output.AppendLine("  Aucun fichier .cshtml trouvé!");
                    }
                }
                else
                {
                    output.AppendLine($"N'EXISTE PAS: {chambrePath}");
                    output.AppendLine($"Tentative de création...");

                    try
                    {
                        Directory.CreateDirectory(chambrePath);
                        output.AppendLine($"✓ Dossier créé avec succès!");
                    }
                    catch (Exception ex)
                    {
                        output.AppendLine($"✗ Erreur: {ex.Message}");
                    }
                }

                // Vérifiez le dossier Shared
                var sharedPath = System.IO.Path.Combine(viewsPath, "Shared");
                output.AppendLine($"\n=== Dossier Shared ===");

                if (Directory.Exists(sharedPath))
                {
                    output.AppendLine($"EXISTE: {sharedPath}");
                    var files = Directory.GetFiles(sharedPath, "*.cshtml");

                    if (files.Any())
                    {
                        foreach (var file in files)
                        {
                            var fileName = System.IO.Path.GetFileName(file);
                            output.AppendLine($"  - {fileName}");
                        }
                    }
                    else
                    {
                        output.AppendLine("  Aucun fichier .cshtml trouvé!");
                    }
                }
                else
                {
                    output.AppendLine($"N'EXISTE PAS: {sharedPath}");
                }
            }
            else
            {
                output.AppendLine($"\n✗ ERREUR: Le dossier Views n'existe pas!");
                output.AppendLine($"Tentative de création...");

                try
                {
                    Directory.CreateDirectory(viewsPath);
                    Directory.CreateDirectory(System.IO.Path.Combine(viewsPath, "Chambre"));
                    Directory.CreateDirectory(System.IO.Path.Combine(viewsPath, "Shared"));
                    output.AppendLine($"✓ Dossiers créés avec succès!");
                }
                catch (Exception ex)
                {
                    output.AppendLine($"✗ Erreur: {ex.Message}");
                }
            }

            output.AppendLine("</pre>");

            output.AppendLine(@"
                <div class='mt-3'>
                    <h4>Actions disponibles:</h4>
                    <div class='btn-group'>
                        <a href='/Chambre' class='btn btn-primary'>Index</a>
                        <a href='/Chambre/Create' class='btn btn-success'>Create</a>
                        <a href='/Chambre/Test' class='btn btn-info'>Test</a>
                        <a href='/' class='btn btn-secondary'>Accueil</a>
                    </div>
                </div>");

            output.AppendLine("</div>");

            return Content(output.ToString(), "text/html");
        }

        private async Task PopulateViewData()
        {
            try
            {
                var services = await _context.Services
                    .OrderBy(s => s.Nom)
                    .ToListAsync();

                ViewBag.Services = new SelectList(services, "IdService", "Nom");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur dans PopulateViewData: {ex.Message}");
                ViewBag.Services = new SelectList(new List<object>(), "Id", "Nom");
            }
        }

        private bool ChambreExists(int id)
        {
            try
            {
                return _context.Chambres?.Any(e => e.IdChambre == id) ?? false;
            }
            catch
            {
                return false;
            }
        }
    }
}