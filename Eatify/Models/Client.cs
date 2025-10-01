using Eatify.DAL.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace Eatify.Models
{
    public class Client : Person
    {
        private string streetName;
        private string streetNumber;
        private string city;
        private string country;
        private string postalCode;
        private string phoneNumber;

        [Required(ErrorMessage = "Le nom de la rue est requis.")]
        [Display(Name = "Nom de la rue")]
        [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Le nom de la rue ne peut contenir que des lettres et des espaces.")]
        public string StreetName
        {
            get => streetName;
            set => streetName = value;
        }

        [Required(ErrorMessage = "Le numéro de la rue est requis.")]
        [Display(Name = "Numéro de la rue")]
        [RegularExpression(@"^[a-zA-Z0-9]+$", ErrorMessage = "Le numéro de la rue ne peut contenir que des chiffres et des lettres.")]
        public string StreetNumber
        {
            get => streetNumber;
            set => streetNumber = value;
        }

        [Required(ErrorMessage = "La ville est requise.")]
        [Display(Name = "Ville")]
        [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "La ville ne peut contenir que des lettres et des espaces.")]
        public string City
        {
            get => city;
            set => city = value;
        }

        [Required(ErrorMessage = "Le pays est requis.")]
        [Display(Name = "Pays")]
        [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Le pays ne peut contenir que des lettres et des espaces.")]
        public string Country
        {
            get => country;
            set => country = value;
        }

        [Required(ErrorMessage = "Le numéro de téléphone est requis.")]
        [DataType(DataType.PhoneNumber)]
        [Display(Name = "Numéro de téléphone")]
        public string PhoneNumber
        {
            get => phoneNumber;
            set => phoneNumber = value;
        }

        [Required(ErrorMessage = "Le code postal est requis.")]
        [Display(Name = "Code postal")]
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Le code postal doit être un nombre à 4 chiffres.")]
        public string PostalCode
        {
            get => postalCode;
            set => postalCode = value;
        }

        public string Address() => $"{StreetNumber} {StreetName}, {PostalCode} {City}, {Country}";

        public Client(int id, string firstName, string lastName, string password, string email, string phoneNumber, string streetName, string streetNumber, string postalCode, string city, string country)
            : base(id, firstName, lastName, password, email)
        {
            PhoneNumber = phoneNumber;
            StreetName = streetName;
            StreetNumber = streetNumber;
            PostalCode = postalCode;
            City = city;
            Country = country;
        }

        public Client() : base(0, "", "", "", "")
        {
            PhoneNumber = "";
            StreetName = "";
            StreetNumber = "";
            PostalCode = "";
            City = "";
            Country = "";
        }
        public static async Task<Client?> GetClientAsync(int userId, IAccountDAL accountDAL)
        {
            if (userId <= 0)
                throw new ArgumentException("L'ID de l'utilisateur doit être supérieur à 0.", nameof(userId));

            if (accountDAL == null)
                throw new ArgumentNullException(nameof(accountDAL), "L'accès à la base de données ne peut pas être nul.");

            return await accountDAL.GetClientAsync(userId);
        }

        public static async Task<(bool Success, string? ErrorMessage)> RegisterAsync(Client client, IAccountDAL accountDAL)
        {
            if (client == null)
                return (false, "Le client fourni est nul.");
            if (accountDAL == null)
                return (false, "L'accès à la base de données est nul.");

            var result = await accountDAL.CreateClientAsync(client);
            return (result.Success, result.ErrorMessage);
        }
    }
}