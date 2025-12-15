using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("mouvement")]
    public class Mouvement
    {
        [Key]
        [Column("idMouvement")]
        [Display(Name = "ID Mouvement")]
        public int IdMouvement { get; set; }

        [Column("dateMvt")]
        [Display(Name = "Date")]
        [DataType(DataType.DateTime)]
        public DateTime? DateMvt { get; set; }

        [Column("typeMvt")]
        [Display(Name = "Type de mouvement")]
        [StringLength(50)]
        public string TypeMvt { get; set; } = string.Empty;

        [Column("idAdmission")]
        [Display(Name = "Admission")]
        public int IdAdmission { get; set; }

        [Column("ancienLit")]
        [Display(Name = "Ancien lit")]
        public int? AncienLit { get; set; }

        [Column("nouveauLit")]
        [Display(Name = "Nouveau lit")]
        public int? NouveauLit { get; set; }

        // Propriétés de navigation
        [ForeignKey("IdAdmission")]
        public virtual Admission? Admission { get; set; }

        [ForeignKey("AncienLit")]
        public virtual Lit? AncienLitNavigation { get; set; }

        [ForeignKey("NouveauLit")]
        public virtual Lit? NouveauLitNavigation { get; set; }
    }
}