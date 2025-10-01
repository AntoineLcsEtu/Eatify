using System.ComponentModel.DataAnnotations;

namespace Eatify.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "L'email est requis.")]
        [Display(Name = "Email")]
        [EmailAddress(ErrorMessage = "Format d'email invalide.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Le mot de passe est requis.")]
        [Display(Name = "Mot de passe")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Le type d'utilisateur est requis.")]
        [Display(Name = "Type d'utilisateur")]
        public string UserType { get; set; } 
    }
}