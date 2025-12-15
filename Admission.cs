using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("admission")]
    public class Admission
    {
        [Key]
        [Column("idAdmission")]
        [Display(Name = "ID Admission")]
        public int IdAdmission { get; set; }

        [Column("dateAdmission")]
        [Display(Name = "Date d'admission")]
        [DataType(DataType.DateTime)]
        public DateTime? DateAdmission { get; set; }

        [Column("motif")]
        [Display(Name = "Motif d'admission")]
        [Required(ErrorMessage = "Le motif est requis")]
        [StringLength(255, ErrorMessage = "Le motif ne peut dépasser 255 caractères")]
        public string Motif { get; set; } = string.Empty;

        [Column("etatAdmission")]
        [Display(Name = "État")]
        [StringLength(20)]
        public string EtatAdmission { get; set; } = "en_cours";

        [Column("idPatient")]
        [Display(Name = "Patient")]
        [Required(ErrorMessage = "Le patient est requis")]
        public int IdPatient { get; set; }

        [Column("idLit")]
        [Display(Name = "Lit")]
        [Required(ErrorMessage = "Le lit est requis")]
        public int IdLit { get; set; }

        [Column("idService")]
        [Display(Name = "Service")]
        [Required(ErrorMessage = "Le service est requis")]
        public int IdService { get; set; }

        [Column("idMedecin")]
        [Display(Name = "Médecin traitant")]
        public int? IdMedecin { get; set; }

        [Column("idUtilisateur")]
        [Display(Name = "Utilisateur")]
        public int? IdUtilisateur { get; set; }

        [Column("dateSortie")]
        [Display(Name = "Date de sortie")]
        [DataType(DataType.DateTime)]
        public DateTime? DateSortie { get; set; }

        // Propriétés de navigation
        [ForeignKey("IdPatient")]
        public virtual Patient? Patient { get; set; }

        [ForeignKey("IdLit")]
        public virtual Lit? Lit { get; set; }

        [ForeignKey("IdService")]
        public virtual Service? Service { get; set; }

        [ForeignKey("IdMedecin")]
        public virtual Utilisateur? Medecin { get; set; }

        [ForeignKey("IdUtilisateur")]
        public virtual Utilisateur? Utilisateur { get; set; }

        // Nouvelles propriétés de navigation
        public virtual ICollection<Prescription>? Prescriptions { get; set; }
        public virtual ICollection<Sortie>? Sorties { get; set; }
        public virtual ICollection<Mouvement>? Mouvements { get; set; }

        // Propriétés calculées
        [Display(Name = "Durée")]
        [NotMapped]
        public string DureeSejour
        {
            get
            {
                if (!DateAdmission.HasValue) return "N/A";

                var fin = DateSortie ?? DateTime.Now;
                var duree = fin - DateAdmission.Value;

                if (duree.TotalDays >= 1)
                    return $"{(int)duree.TotalDays} jour(s)";
                else if (duree.TotalHours >= 1)
                    return $"{(int)duree.TotalHours} heure(s)";
                else
                    return $"{(int)duree.TotalMinutes} minute(s)";
            }
        }

        [Display(Name = "Patient")]
        [NotMapped]
        public string? NomPatient => Patient?.NomComplet;

        [Display(Name = "Service")]
        [NotMapped]
        public string? NomService => Service?.Nom;

        [Display(Name = "Lit")]
        [NotMapped]
        public string? CodeLit => Lit?.CodeLit;

        [Display(Name = "Médecin")]
        [NotMapped]
        public string? NomMedecin => Medecin?.NomComplet;

        [Display(Name = "État")]
        [NotMapped]
        public string EtatAdmissionText
        {
            get
            {
                return EtatAdmission switch
                {
                    "en_cours" => "En cours",
                    "sorti" => "Sorti",
                    "transfere" => "Transféré",
                    "decede" => "Décédé",
                    _ => EtatAdmission
                };
            }
        }

        [Display(Name = "Date admission")]
        [NotMapped]
        public string DateAdmissionFormatted => DateAdmission?.ToString("dd/MM/yyyy HH:mm") ?? "N/A";

        [Display(Name = "Date sortie")]
        [NotMapped]
        public string DateSortieFormatted => DateSortie?.ToString("dd/MM/yyyy HH:mm") ?? "N/A";
    }
}