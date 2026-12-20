namespace BitCraft.UI.Randy
{
    public static class QuantityFormat
    {
        public static string Format(int quantity)
        {
            if (quantity < 100000)
            {
                return $"{quantity}";
            }

            if (quantity < 10000000)
            {
                return $"{{0}}K|~{quantity / 1000}";
            }

            return $"{{0}}M|~{quantity / 1000000}";
        }

        public static string Format(long quantity)
        {
            if (quantity < 100000)
            {
                return $"{quantity}";
            }

            if (quantity < 10000000)
            {
                return $"{{0}}K|~{quantity / 1000}";
            }

            if (quantity < 10000000000)
            {
                return $"{{0}}M|~{quantity / 1000000}";
            }

            return $"{{0}}B|~{quantity / 1000000000}";
        }

        public static string Format(ulong quantity)
        {
            if (quantity < 100000)
            {
                return $"{quantity}";
            }

            if (quantity < 10000000)
            {
                return $"{{0}}K|~{quantity / 1000}";
            }

            if (quantity < 10000000000)
            {
                return $"{{0}}M|~{quantity / 1000000}";
            }

            return $"{{0}}B|~{quantity / 1000000000}";
        }
    }
}