using Eatify.Models;
using System.Text.Json;

namespace Eatify.Utilities
{
    public static class SessionHelper
    {
        private const string CartKey = "Cart";

        public static Cart GetCart(ISession session)
        {
            var cartData = session.GetString(CartKey);
            return cartData == null
                ? new Cart()
                : JsonSerializer.Deserialize<Cart>(cartData) ?? new Cart();
        }

        public static void SetCart(ISession session, Cart cart)
        {
            var serializedCart = JsonSerializer.Serialize(cart);
            session.SetString(CartKey, serializedCart);
        }

        public static void ClearCart(ISession session)
        {
            session.Remove(CartKey);
        }
    }
}