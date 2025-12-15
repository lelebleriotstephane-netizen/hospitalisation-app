using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("sortie")]
    public class Sortie
    {
        [Key]
        [Column("idSortie")]
        [Display(Name = "ID Sortie")]
        public int IdSortie { get; set; }

        [Column("dateSortie")]
        [Display(Name = "Date de sortie")]
        [DataType(DataType.DateTime)]
        public DateTime? DateSortie { get; set; }

        [Column("typeSortie")]
        [Display(Name = "Type de sortie")]
        [StringLength(50)]
        public string TypeSortie { get; set; } = string.Empty;

        [Column("details")]
        [Display(Name = "Détails")]
        [StringLength(255)]
        public string Details { get; set; } = string.Empty;

        [Column("idAdmission")]
        [Display(Name = "Admission")]
        public int IdAdmission { get; set; }

        // Propriété de navigation
        [ForeignKey("IdAdmission")]
        public virtual Admission? Admission { get; set; }
    }
}