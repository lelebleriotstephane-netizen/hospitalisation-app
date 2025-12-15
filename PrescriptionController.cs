using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using PatientHospitalTracking.Services;
using System.Linq;
using System.Threading.Tasks;

namespace PatientHospitalTracking.Controllers
{
    public class PrescriptionController : Controller
    {
        private readonly DatabaseContext _context;
        private readonly IHospitalisationService _hospitalisationService;

        public PrescriptionController(DatabaseContext context, IHospitalisationService hospitalisationService)
        {
            _context = context;
            _hospitalisationService = hospitalisationService;
        }

        // GET: Prescription/ByAdmission/5
        public async Task<IActionResult> ByAdmission(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var admission = await _hospitalisationService.GetAdmissionByIdAsync(id.Value);
            if (admission == null)
            {
                return NotFound();
            }

            var prescriptions = await _hospitalisationService.GetPrescriptionsByAdmissionIdAsync(id.Value);

            ViewBag.Admission = admission;
            return View(prescriptions);
        }

        // GET: Prescription/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var prescription = await _context.Prescriptions
                .Include(p => p.Admission)
                .ThenInclude(a => a.Patient)
                .Include(p => p.Medecin)
                .FirstOrDefaultAsync(p => p.IdPrescription == id);

            if (prescription == null)
            {
                return NotFound();
            }

            return View(prescription);
        }

        // GET: Prescription/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var prescription = await _context.Prescriptions
                .Include(p => p.Admission)
                .ThenInclude(a => a.Patient)
                .Include(p => p.Medecin)
                .FirstOrDefaultAsync(m => m.IdPrescription == id);
            if (prescription == null)
            {
                return NotFound();
            }

            return View(prescription);
        }

        // POST: Prescription/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var prescription = await _context.Prescriptions.FindAsync(id);
            if (prescription != null)
            {
                _context.Prescriptions.Remove(prescription);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("ByAdmission", new { id = prescription.IdAdmission });
        }

        private bool PrescriptionExists(int id)
        {
            return _context.Prescriptions.Any(e => e.IdPrescription == id);
        }
    }
}