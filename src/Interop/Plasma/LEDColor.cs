namespace CrafterBox.Interop.Plasma
{
    public readonly record struct LEDColor(int Red = 0, int Green = 0, int Blue = 0)
    {
        public static readonly LEDColor[] Colors =
        [
            // Reds & oranges
            new(255,   0,   0), // Red
            new(255,  64,   0), // Vermillion
            new(255, 127,   0), // Orange
            new(255, 200,   0), // Amber

            // Yellows & greens
            new(255, 255,   0), // Yellow
            new(128, 255,   0), // Lime
            new(  0, 255,   0), // Green
            new(  0, 255, 100), // Spring Green

            // Cyans & blues
            new(  0, 255, 200), // Mint
            new(  0, 255, 255), // Cyan
            new(  0, 160, 255), // Sky Blue
            new(  0,   0, 255), // Blue

            // Purples & magentas
            new( 80,   0, 255), // Indigo
            new(160,   0, 255), // Violet
            new(255,   0, 255), // Magenta
            new(255,   0, 128), // Hot Pink

            // Pinks & roses
            new(255,   0,  60), // Rose
            new(255,  60,  60), // Coral
            new(255,  40, 100), // Deep Pink

            // Warm & cool tones
            new(255, 200,   0), // Gold
            new(255, 180,  60), // Warm White
            new(  0, 180, 255), // Ice Blue
            new( 80, 255, 200), // Seafoam
            new(100,   0, 200), // Deep Purple
        ];

        public static LEDColor operator *(LEDColor color, double factor) =>
            new(ToComponent(color.Red * factor), ToComponent(color.Green * factor), ToComponent(color.Blue * factor));

        public static LEDColor Lerp(LEDColor from, LEDColor to, double t) =>
            new(ToComponent(from.Red + (to.Red - from.Red) * t), ToComponent(from.Green + (to.Green - from.Green) * t), ToComponent(from.Blue + (to.Blue - from.Blue) * t));

        /// <summary>
        /// Returns a random color from the animation palette.
        /// </summary>
        public static LEDColor Random() => Colors[System.Random.Shared.Next(Colors.Length)];

        /// <summary>
        /// Returns a random animation palette color that differs from <paramref name="exclude"/>.
        /// </summary>
        public static LEDColor Random(LEDColor exclude)
        {
            LEDColor next;
            do
            {
                next = Random();
            }
            while (next.Equals(exclude));

            return next;
        }

        /// <summary>
        /// Parses a hex color string.
        /// </summary>
        public static bool TryParseHex(string? hex, out LEDColor color)
        {
            color = default;

            if (hex is not { Length: 7 } || hex[0] != '#' ||
                !int.TryParse(hex.AsSpan(1), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out var rgb))
            {
                return false;
            }

            color = new LEDColor((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
            return true;
        }

        private static int ToComponent(double value) => (int)Math.Clamp(Math.Round(value), 0, 255);
    }
}