using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("patient")]
    public class Patient
    {
        [Key]
        [Column("idPatient")]
        public int IdPatient { get; set; }

        [Required(ErrorMessage = "Le nom est requis")]
        [Column("nom")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        [Column("prenom")]
        [StringLength(100)]
        [Display(Name = "Prénom")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "La date de naissance est requise")]
        [Column("dateNaissance")]
        [DataType(DataType.Date)]
        [Display(Name = "Date de naissance")]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = "{0:yyyy-MM-dd}")]
        public DateTime DateNaissance { get; set; } = DateTime.Now.AddYears(-30);

        [Required(ErrorMessage = "Le sexe est requis")]
        [Column("sexe")]
        [StringLength(1)]
        [RegularExpression("^[MF]$", ErrorMessage = "Le sexe doit être M ou F")]
        [Display(Name = "Sexe")]
        public string Sexe { get; set; } = "M";

        [Column("telephone")]
        [StringLength(20)]
        [Phone(ErrorMessage = "Numéro de téléphone invalide")]
        [Display(Name = "Téléphone")]
        public string? Telephone { get; set; }

        [Column("adresse")]
        [StringLength(200)]
        [Display(Name = "Adresse")]
        public string? Adresse { get; set; }

        [Column("dateCreation")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Date de création")]
        public DateTime? DateCreation { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<Admission>? Admissions { get; set; }

        // Propriétés calculées (non mappées)
        [NotMapped]
        [Display(Name = "Nom complet")]
        public string NomComplet => $"{Nom} {Prenom}".Trim();

        [NotMapped]
        [Display(Name = "Âge")]
        public int Age
        {
            get
            {
                var today = DateTime.Today;
                var age = today.Year - DateNaissance.Year;
                if (DateNaissance.Date > today.AddYears(-age)) age--;
                return age;
            }
        }
    }
}