using System.Device.I2c;
using System.Text;

namespace CrafterBox.Interop.Inky
{
    public sealed record EEPROM
    {
        public ushort Width { get; private set; }

        public ushort Height { get; private set; }

        public byte ColorIndex { get; private set; }

        public byte PcbVariant { get; private set; }

        public byte DisplayVariantIndex { get; private set; }

        public DateTime EepromWriteTime { get; private set; }

        public string Color => _validColors[ColorIndex];

        public string VariantName => _displayVariants[DisplayVariantIndex];

        private const int EEP_ADDRESS = 0x50;

        private const int TOTAL_BYTES = 29;

        private static readonly string[] _displayVariants =
        [
            null!,
            "Red pHAT (High-Temp)",
            "Yellow wHAT",
            "Black wHAT",
            "Black pHAT",
            "Yellow pHAT",
            "Red wHAT",
            "Red wHAT (High-Temp)",
            "Red wHAT",
            null!,
            "Black pHAT (SSD1608)",
            "Red pHAT (SSD1608)",
            "Yellow pHAT (SSD1608)",
            null!,
            "7-Colour (UC8159)",
            "7-Colour 640x400 (UC8159)",
            "7-Colour 640x400 (UC8159)",
            "Black wHAT (SSD1683)",
            "Red wHAT (SSD1683)",
            "Yellow wHAT (SSD1683)",
            "7-Colour 800x480 (AC073TC1A)",
            "Spectra 6 13.3 1600 x 1200 (EL133UF1)",
            "Spectra 6 7.3 800 x 480 (E673)",
            "Red/Yellow pHAT (JD79661)",
            "Red/Yellow wHAT (JD79668)"
        ];

        private static readonly string[] _validColors =
        [
            null!, "black", "red", "yellow", null!, "7colour", "spectra6", "red/yellow"
        ];

        public EEPROM()
        {
            int busId = 1; // replace later

            using var device = I2cDevice.Create(new I2cConnectionSettings(busId, EEP_ADDRESS));

            device.Write([0x00, 0x00]);
            Thread.Sleep(10);

            Span<byte> buffer = stackalloc byte[TOTAL_BYTES];
            device.WriteRead([0x00], buffer);

            ArgumentOutOfRangeException.ThrowIfLessThan(buffer.Length, TOTAL_BYTES);

            int offset = 0;

            ushort width = BitConverter.ToUInt16(buffer.Slice(offset, 2));
            offset += 2;

            ushort height = BitConverter.ToUInt16(buffer.Slice(offset, 2));
            offset += 2;

            byte color = buffer[offset++];
            byte pcb = buffer[offset++];
            byte display = buffer[offset++];

            byte strLen = buffer[offset++];

            int safeLen = Math.Min((int)strLen, 21);

            string writeTime = Encoding.ASCII.GetString(buffer.Slice(offset, safeLen));

            Width = width;
            Height = height;
            ColorIndex = color;
            PcbVariant = pcb;
            DisplayVariantIndex = display;
            EepromWriteTime = DateTime.Parse(writeTime);
        }
    }
}