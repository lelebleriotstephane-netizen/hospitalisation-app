using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatientHospitalTracking.Models
{
    [Table("utilisateur")]
    public class Utilisateur
    {
        [Key]
        [Column("idUtilisateur")]
        [Display(Name = "ID Utilisateur")]
        public int IdUtilisateur { get; set; }

        [Column("nom")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string Nom { get; set; } = string.Empty; // ← initialiser

        [Required]
        [Column("login")]
        [StringLength(50)]
        [Display(Name = "Login")]
        public string Login { get; set; } = string.Empty; // ← initialiser

        [Required]
        [Column("motDePasse")]
        [StringLength(255)]
        [Display(Name = "Mot de passe")]
        [DataType(DataType.Password)]
        public string MotDePasse { get; set; } = string.Empty; // ← initialiser

        [Column("role")]
        [Display(Name = "Rôle")]
        public string Role { get; set; } = string.Empty; // ← initialiser

        public string RoleText
        {
            get
            {
                return Role switch
                {
                    "admin" => "Administrateur",
                    "medecin" => "Médecin",
                    "infirmier" => "Infirmier",
                    "admission" => "Admission",
                    "superviseur" => "Superviseur",
                    _ => Role
                };
            }
        }

        [Display(Name = "Nom complet")]
        [NotMapped]
        public string NomComplet => string.IsNullOrEmpty(Nom) ? Login : Nom;
    }
}