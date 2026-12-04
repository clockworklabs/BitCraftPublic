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
                return $"{quantity / 1000}K";
            }

            return $"{quantity / 1000000}M";
        }

        public static string Format(long quantity)
        {
            if (quantity < 100000)
            {
                return $"{quantity}";
            }

            if (quantity < 10000000)
            {
                return $"{quantity / 1000}K";
            }

            if (quantity < 10000000000)
            {
                return $"{quantity / 1000000}M";
            }

            return $"{quantity / 1000000000}B";
        }

        public static string Format(ulong quantity)
        {
            if (quantity < 100000)
            {
                return $"{quantity}";
            }

            if (quantity < 10000000)
            {
                return $"{quantity / 1000}K";
            }

            if (quantity < 10000000000)
            {
                return $"{quantity / 1000000}M";
            }

            return $"{quantity / 1000000000}B";
        }
    }
}