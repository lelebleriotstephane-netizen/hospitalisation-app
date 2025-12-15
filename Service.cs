using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("service")]
    public class Service
    {
        [Key]
        [Column("idService")]
        [Display(Name = "ID Service")]
        public int IdService { get; set; }

        [Required]
        [Column("nom")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string Nom { get; set; }

        [Column("description")]
        [StringLength(255)]
        [Display(Name = "Description")]
        public string Description { get; set; }

        // Navigation properties
        public virtual ICollection<Admission> Admissions { get; set; }
        public virtual ICollection<Chambre> Chambres { get; set; }
    }
}