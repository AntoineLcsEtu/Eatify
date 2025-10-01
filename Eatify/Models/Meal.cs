using Eatify.DAL.Interfaces;
using Eatify.Models;
using System.ComponentModel.DataAnnotations;
namespace Eatify.Models
{
    public abstract class Meal
    {
        private int id;
        private string name;
        private decimal price;
        private int restaurantId;


        public int Id
        {
            get { return id; }
            set { id = value; }
        }

        [Required(ErrorMessage = "L'identifiant du restaurant est requis.")]
        public int RestaurantId
        {
            get => restaurantId;
            set => restaurantId = value <= 0 ? throw new ArgumentException("L'identifiant du restaurant doit être supérieur à 0.") : value;
        }

        [Required(ErrorMessage = "Name is required.")]
        [Display(Name = "Name")]
        public string Name
        {
            get => name;
            set => name = value;
        }

        [Required(ErrorMessage = "Le prix est requis.")]
        [DataType(DataType.Currency)]
        [Display(Name = "Prix")]
        public decimal Price
        {
            get => price;
            set => price = value < 0 ? throw new ArgumentException("Le prix ne peut pas être négatif.") : value;
        }

        protected Meal()
        {
        }

        protected Meal(int id, int restaurantId, string name, decimal price)
        {
            Id = id;
            RestaurantId = restaurantId;
            Name = name;
            Price = price;
        }

        public override bool Equals(object obj)
        {
            if (obj == null || GetType() != obj.GetType())
                return false;

            Meal other = (Meal)obj;
            return Id == other.Id && RestaurantId == other.RestaurantId;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Id, RestaurantId);
        }

        public static async Task<Meal> GetMealByIdAsync(IMealDAL mealDAL, int mealId)
        {
            return await mealDAL.GetMealByIdAsync(mealId);
        }



    }
}