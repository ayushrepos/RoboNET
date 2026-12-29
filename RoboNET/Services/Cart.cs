using System.Text.Json;

namespace RoboNET.Services
{
    public static class Cart
    {
        private const string SessionKey = "robonet_cart";

        public static Dictionary<int, int> Get(ISession session)
        {
            var json = session.GetString(SessionKey);
            if (string.IsNullOrEmpty(json))
            {
                return new Dictionary<int, int>();
            }

            try
            {
                return JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>();
            }
            catch (JsonException)
            {
                return new Dictionary<int, int>();
            }
        }

        public static int GetCount(ISession session)
        {
            return Get(session).Values.Sum();
        }

        public static void Add(ISession session, int productId, int quantity)
        {
            var cart = Get(session);
            cart.TryGetValue(productId, out var current);
            cart[productId] = current + Math.Max(1, quantity);
            Save(session, cart);
        }

        public static void SetQuantity(ISession session, int productId, int quantity)
        {
            var cart = Get(session);
            if (!cart.ContainsKey(productId))
            {
                return;
            }

            if (quantity <= 0)
            {
                cart.Remove(productId);
            }
            else
            {
                cart[productId] = quantity;
            }

            Save(session, cart);
        }

        public static void Remove(ISession session, int productId)
        {
            var cart = Get(session);
            if (cart.Remove(productId))
            {
                Save(session, cart);
            }
        }

        public static void Clear(ISession session)
        {
            session.Remove(SessionKey);
        }

        private static void Save(ISession session, Dictionary<int, int> cart)
        {
            session.SetString(SessionKey, JsonSerializer.Serialize(cart));
        }
    }
}
