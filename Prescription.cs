using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("prescription")]
    public class Prescription
    {
        [Key]
        [Column("idPrescription")]
        [Display(Name = "ID Prescription")]
        public int IdPrescription { get; set; }

        [Column("medicament")]
        [Display(Name = "Médicament")]
        [Required(ErrorMessage = "Le médicament est requis")]
        [StringLength(100, ErrorMessage = "Le médicament ne peut dépasser 100 caractères")]
        public string Medicament { get; set; } = string.Empty;

        [Column("dosage")]
        [Display(Name = "Dosage")]
        [StringLength(50)]
        public string Dosage { get; set; } = string.Empty;

        [Column("frequence")]
        [Display(Name = "Fréquence")]
        [StringLength(50)]
        public string Frequence { get; set; } = string.Empty;

        [Column("duree")]
        [Display(Name = "Durée")]
        [StringLength(50)]
        public string Duree { get; set; } = string.Empty;

        [Column("datePrescription")]
        [Display(Name = "Date de prescription")]
        [DataType(DataType.DateTime)]
        public DateTime? DatePrescription { get; set; }

        [Column("idAdmission")]
        [Display(Name = "Admission")]
        [Required(ErrorMessage = "L'admission est requise")]
        public int IdAdmission { get; set; }

        [Column("idMedecin")]
        [Display(Name = "Médecin")]
        public int? IdMedecin { get; set; }

        // Propriétés de navigation
        [ForeignKey("IdAdmission")]
        public virtual Admission? Admission { get; set; }

        [ForeignKey("IdMedecin")]
        public virtual Utilisateur? Medecin { get; set; }
    }
}