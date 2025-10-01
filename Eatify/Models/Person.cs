using Eatify.DAL.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace Eatify.Models
{
    public abstract class Person
    {
        private int id;
        private string lastName;
        private string firstName;
        private string password;
        private string email;
        public string Salt { get; set; } = string.Empty;

        public int Id
        {
            get { return id; }
            set { id = value; }
        }

        [Required(ErrorMessage = "Le nom est requis.")]
        [Display(Name = "Nom")]
        [RegularExpression(@"^[a-zA-ZÀ-ÖØ-öø-ÿ]+$", ErrorMessage = "Le nom ne peut contenir que des lettres.")]
        public string LastName
        {
            get { return lastName; }
            set { lastName = value; }
        }

        [Required(ErrorMessage = "Le prénom est requis.")]
        [Display(Name = "Prénom")]
        [RegularExpression(@"^[a-zA-ZÀ-ÖØ-öø-ÿ]+$", ErrorMessage = "Le prénom ne peut contenir que des lettres.")]
        public string FirstName
        {
            get { return firstName; }
            set { firstName = value; }
        }

        [Required(ErrorMessage = "Le mot de passe est requis.")]
        [Display(Name = "Mot de passe")]
        [DataType(DataType.Password)]
        public string Password
        {
            get { return password; }
            set { password = value; }
        }

        [Required(ErrorMessage = "L'email est requis.")]
        [Display(Name = "Email")]
        [EmailAddress(ErrorMessage = "Format d'email invalide.")]
        public string Email
        {
            get => email;
            set => email = value;
        }

        protected Person(int id, string firstName, string lastName, string password, string email)
        {
            Id = id;
            FirstName = firstName;
            LastName = lastName;
            Password = password;
            Email = email;
        }

        public static async Task<Person?> GetUserAsync(string email, string password, IAccountDAL accountDAL)
        {
            if (string.IsNullOrWhiteSpace(email))
                return null;
            if (string.IsNullOrWhiteSpace(password))
                return null;
            if (accountDAL == null)
                throw new ArgumentNullException(nameof(accountDAL), "L'accès à la base de données est requis.");

            Person user = await accountDAL.GetUserAsync(email, password);

            return user;
        }
    }
}