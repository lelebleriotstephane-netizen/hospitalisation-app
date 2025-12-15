using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using Microsoft.EntityFrameworkCore;

namespace PatientHospitalTracking.Services
{
    public interface IHospitalisationService
    {
        Task<List<Patient>> GetAllPatientsAsync();
        Task<Patient> GetPatientByIdAsync(int id);
        Task AddPatientAsync(Patient patient);
        Task UpdatePatientAsync(Patient patient);
        Task DeletePatientAsync(int id);
        Task<List<Patient>> SearchPatientsAsync(string searchTerm);
        Task<List<Admission>> GetAllAdmissionsAsync();
        Task<List<Admission>> GetActiveAdmissionsAsync();
        Task<Admission> GetAdmissionByIdAsync(int id);
        Task AddAdmissionAsync(Admission admission);
        Task UpdateAdmissionAsync(Admission admission);
        Task<List<Admission>> GetAdmissionsByPatientIdAsync(int patientId);
        Task<List<Chambre>> GetAllChambresAsync();
        Task<List<Lit>> GetAvailableLitsAsync();
        Task<List<Lit>> GetLitsByChambreIdAsync(int chambreId);
        Task UpdateLitStatusAsync(int litId, string status);
        Task<List<Prescription>> GetPrescriptionsByAdmissionIdAsync(int admissionId);
        Task AddPrescriptionAsync(Prescription prescription);
        Task RegisterSortieAsync(Sortie sortie);
        Task<DashboardStats> GetDashboardStatsAsync();
    }

    public class DashboardStats
    {
        public int TotalPatients { get; set; }
        public int ActiveAdmissions { get; set; }
        public int AvailableLits { get; set; }
        public int TotalPrescriptionsToday { get; set; }
        public List<Admission> RecentAdmissions { get; set; }
    }

    public class HospitalisationService : IHospitalisationService
    {
        private readonly DatabaseContext _context;

        public HospitalisationService(DatabaseContext context)
        {
            _context = context;
        }

        // Patients
        public async Task<List<Patient>> GetAllPatientsAsync()
        {
            return await _context.Patients
                .OrderByDescending(p => p.IdPatient)
                .ToListAsync();
        }

        public async Task<Patient> GetPatientByIdAsync(int id)
        {
            return await _context.Patients
                .Include(p => p.Admissions)
                .FirstOrDefaultAsync(p => p.IdPatient == id);
        }

        public async Task AddPatientAsync(Patient patient)
        {
            await _context.Patients.AddAsync(patient);  // CORRIGÉ
            await _context.SaveChangesAsync();
        }

        public async Task UpdatePatientAsync(Patient patient)
        {
            _context.Patients.Update(patient);
            await _context.SaveChangesAsync();
        }

        public async Task DeletePatientAsync(int id)
        {
            var patient = await GetPatientByIdAsync(id);
            if (patient != null)
            {
                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Patient>> SearchPatientsAsync(string searchTerm)
        {
            if (string.IsNullOrEmpty(searchTerm))
                return await GetAllPatientsAsync();

            return await _context.Patients
                .Where(p => p.Nom.Contains(searchTerm) ||
                           p.Prenom.Contains(searchTerm) ||
                           p.Telephone.Contains(searchTerm))
                .ToListAsync();
        }

        // Admissions
        public async Task<List<Admission>> GetAllAdmissionsAsync()
        {
            return await _context.Admissions
                .Include(a => a.Patient)
                .Include(a => a.Lit)
                .ThenInclude(l => l.Chambre)
                .Include(a => a.Service)
                .OrderByDescending(a => a.DateAdmission)
                .ToListAsync();
        }

        public async Task<List<Admission>> GetActiveAdmissionsAsync()
        {
            return await _context.Admissions
                .Include(a => a.Patient)
                .Include(a => a.Lit)
                .ThenInclude(l => l.Chambre)
                .Include(a => a.Service)
                .Where(a => a.EtatAdmission == "en_cours")
                .OrderByDescending(a => a.DateAdmission)
                .ToListAsync();
        }

        public async Task<Admission> GetAdmissionByIdAsync(int id)
        {
            return await _context.Admissions
                .Include(a => a.Patient)
                .Include(a => a.Lit)
                .ThenInclude(l => l.Chambre)
                .Include(a => a.Service)
                .Include(a => a.Prescriptions)
                .Include(a => a.Sorties)
                .Include(a => a.Mouvements)
                .FirstOrDefaultAsync(a => a.IdAdmission == id);
        }

        public async Task AddAdmissionAsync(Admission admission)
        {
            admission.DateAdmission = DateTime.Now;
            admission.EtatAdmission = "en_cours";

            await _context.Admissions.AddAsync(admission);  // CORRIGÉ

            if (admission.IdLit.HasValue)
            {
                var lit = await _context.Lits.FindAsync(admission.IdLit.Value);
                if (lit != null)
                {
                    lit.EtatLit = "occupe";
                    _context.Lits.Update(lit);
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task UpdateAdmissionAsync(Admission admission)
        {
            _context.Admissions.Update(admission);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Admission>> GetAdmissionsByPatientIdAsync(int patientId)
        {
            return await _context.Admissions
                .Include(a => a.Lit)
                .ThenInclude(l => l.Chambre)
                .Include(a => a.Service)
                .Where(a => a.IdPatient == patientId)
                .OrderByDescending(a => a.DateAdmission)
                .ToListAsync();
        }

        // Chambres et Lits
        public async Task<List<Chambre>> GetAllChambresAsync()
        {
            return await _context.Chambres
                .Include(c => c.Service)
                .Include(c => c.Lits)
                .OrderBy(c => c.Numero)
                .ToListAsync();
        }

        public async Task<List<Lit>> GetAvailableLitsAsync()
        {
            return await _context.Lits
                .Include(l => l.Chambre)
                .ThenInclude(c => c.Service)
                .Where(l => l.EtatLit == "libre")
                .OrderBy(l => l.Chambre.Numero)
                .ThenBy(l => l.CodeLit)
                .ToListAsync();
        }

        public async Task<List<Lit>> GetLitsByChambreIdAsync(int chambreId)
        {
            return await _context.Lits
                .Where(l => l.IdChambre == chambreId)
                .OrderBy(l => l.CodeLit)
                .ToListAsync();
        }

        public async Task UpdateLitStatusAsync(int litId, string status)
        {
            var lit = await _context.Lits.FindAsync(litId);
            if (lit != null)
            {
                lit.EtatLit = status;
                _context.Lits.Update(lit);
                await _context.SaveChangesAsync();
            }
        }

        // Prescriptions
        public async Task<List<Prescription>> GetPrescriptionsByAdmissionIdAsync(int admissionId)
        {
            return await _context.Prescriptions
                .Include(p => p.Medecin)
                .Where(p => p.IdAdmission == admissionId)
                .OrderByDescending(p => p.DatePrescription)
                .ToListAsync();
        }

        public async Task AddPrescriptionAsync(Prescription prescription)
        {
            prescription.DatePrescription = DateTime.Now;
            await _context.Prescriptions.AddAsync(prescription);  // CORRIGÉ
            await _context.SaveChangesAsync();
        }

        // Sorties
        public async Task RegisterSortieAsync(Sortie sortie)
        {
            sortie.DateSortie = DateTime.Now;
            await _context.Sorties.AddAsync(sortie);  // CORRIGÉ

            var admission = await _context.Admissions.FindAsync(sortie.IdAdmission);
            if (admission != null)
            {
                admission.EtatAdmission = sortie.TypeSortie == "deces" ? "decede" : "sorti";
                _context.Admissions.Update(admission);

                if (admission.IdLit.HasValue)
                {
                    var lit = await _context.Lits.FindAsync(admission.IdLit.Value);
                    if (lit != null)
                    {
                        lit.EtatLit = "libre";
                        _context.Lits.Update(lit);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        // Statistiques
        public async Task<DashboardStats> GetDashboardStatsAsync()
        {
            var today = DateTime.Today;

            var stats = new DashboardStats
            {
                TotalPatients = await _context.Patients.CountAsync(),
                ActiveAdmissions = await _context.Admissions
                    .Where(a => a.EtatAdmission == "en_cours")
                    .CountAsync(),
                AvailableLits = await _context.Lits
                    .Where(l => l.EtatLit == "libre")
                    .CountAsync(),
                TotalPrescriptionsToday = await _context.Prescriptions
                    .Where(p => p.DatePrescription.HasValue &&
                               p.DatePrescription.Value.Date == today)
                    .CountAsync(),
                RecentAdmissions = await _context.Admissions
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .Where(a => a.DateAdmission.HasValue &&
                               a.DateAdmission.Value.Date == today)
                    .OrderByDescending(a => a.DateAdmission)
                    .Take(5)
                    .ToListAsync()
            };

            return stats;
        }
    }
}