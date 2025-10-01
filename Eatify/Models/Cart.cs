using System.Collections.Generic;
using System.Linq;

namespace Eatify.Models
{
    public class Cart
    {
        public Dictionary<int, int> Items { get; set; } = new Dictionary<int, int>();

        public void AddItem(int mealId, int quantity)
        {
            if (Items.ContainsKey(mealId))
            {
                Items[mealId] += quantity;
            }
            else
            {
                Items.Add(mealId, quantity);
            }
        }

        public void RemoveItem(int mealId)
        {
            if (Items.ContainsKey(mealId))
            {
                Items.Remove(mealId);
            }
        }

        public void Clear()
        {
            Items.Clear();
        }
    }
}