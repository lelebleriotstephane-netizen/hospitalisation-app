using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("chambre")]
    public class Chambre
    {
        [Key]
        [Column("idChambre")]
        [Display(Name = "ID Chambre")]
        public int IdChambre { get; set; }

        [Required]
        [Column("numero")]
        [StringLength(20)]
        [Display(Name = "Numéro")]
        public string Numero { get; set; }

        [Column("typeChambre")]
        [StringLength(50)]
        [Display(Name = "Type")]
        public string TypeChambre { get; set; }

        [Column("capacite")]
        [Display(Name = "Capacité")]
        public int? Capacite { get; set; }

        [Column("idService")]
        [Display(Name = "Service")]
        public int? IdService { get; set; }

        // Navigation properties
        [ForeignKey("IdService")]
        public virtual Service Service { get; set; }

        public virtual ICollection<Lit> Lits { get; set; }

        [Display(Name = "Lits libres")]
        [NotMapped]
        public int? LitsLibres { get; set; }

        [Display(Name = "Lits occupés")]
        [NotMapped]
        public int? LitsOccupes { get; set; }
    }
}