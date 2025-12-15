using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("lit")]
    public class Lit
    {
        [Key]
        [Column("idLit")]
        [Display(Name = "ID Lit")]
        public int IdLit { get; set; }

        [Column("codeLit")]
        [StringLength(20)]
        [Display(Name = "Code lit")]
        public string CodeLit { get; set; }

        [Column("etatLit")]
        [Display(Name = "État")]
        public string EtatLit { get; set; } = "libre";

        [Column("idChambre")]
        [Display(Name = "Chambre")]
        public int? IdChambre { get; set; }

        // Navigation properties
        [ForeignKey("IdChambre")]
        public virtual Chambre Chambre { get; set; }

        public virtual ICollection<Admission> Admissions { get; set; }

        [Display(Name = "État du lit")]
        [NotMapped]
        public string EtatLitText
        {
            get
            {
                return EtatLit switch
                {
                    "libre" => "Libre",
                    "occupe" => "Occupé",
                    "reserve" => "Réservé",
                    _ => EtatLit
                };
            }
        }
    }
}