using CrafterBox.ImageMagick;
using CrafterBox.Interop.ImageMagick;
using System.Device.Gpio;
using System.Device.Gpio.Drivers;
using System.Device.Spi;

namespace CrafterBox.Interop.Inky
{
    public sealed class InkyDriverConstants
    {
        // Default Pins for Inky Impression 13 (RPi Header)
        public const int RESET_PIN = 27;
        public const int BUSY_PIN = 17;
        public const int DC_PIN = 22;
        public const int MOSI_PIN = 10;
        public const int SCLK_PIN = 11;
        public const int CS0_PIN = 26; // Master / Left
        public const int CS1_PIN = 16; // Slave / Right

        // Controller Selection
        public const int CS0_SEL = 0b01;
        public const int CS1_SEL = 0b10;
        public const int CS_BOTH_SEL = 0b11;

        // Command EL133UF1_DTM (Data Transfer)
        public const byte EL133UF1_DTM = 0x10;
        // Command EL133UF1_PON (Power On)
        public const byte EL133UF1_PON = 0x04;
        // Command EL133UF1_DRF (Display Refresh)
        public const byte EL133UF1_DRF = 0x12;
        // Command EL133UF1_POF (Power Off)
        public const byte EL133UF1_POF = 0x02;

        // Spectra 6 Palette Codes
        public const byte BLACK = 0;
        public const byte WHITE = 1;
        public const byte YELLOW = 2;
        public const byte RED = 3;
        public const byte BLUE = 5;
        public const byte GREEN = 6;
        public const byte CLEAN = 7;
    }

    public sealed class InkyDriver : IDisposable
    {
        private readonly GpioController _gpio;
        private readonly SpiDevice _spi;

        // Corresponding hardware byte map
        private readonly byte[] _colorRemap =
        {
            InkyDriverConstants.BLACK,
            InkyDriverConstants.WHITE,
            InkyDriverConstants.YELLOW,
            InkyDriverConstants.RED,
            InkyDriverConstants.BLUE,
            InkyDriverConstants.GREEN
        };

        // Palettes
        private readonly MagickColor[] _desaturatedPalette =
        [
            MagickColor.Black,  // 0
            MagickColor.White,  // 1
            MagickColor.Yellow, // 2
            MagickColor.Red,    // 4
            MagickColor.Green,  // 5
            MagickColor.White   // 6 (Extra White)
        ];

        private readonly MagickColor[] _saturatedPalette =
        [
            MagickColor.Black,                    // 0
            MagickColor.FromRgb(161, 164, 165),   // 1
            MagickColor.FromRgb(208, 190, 71),    // 2
            MagickColor.FromRgb(156, 72, 75),     // 3
            MagickColor.FromRgb(61, 59, 94),      // 4
            MagickColor.FromRgb(58, 91, 70),      // 5
            MagickColor.White                     // 6
        ];

        private readonly ILogger<InkyDriver> _logger;
        private readonly EEPROM _eeprom;

        public InkyDriver(EEPROM eeprom, ILogger<InkyDriver> logger)
        {
            _eeprom = eeprom;
            _logger = logger;

            var chips = LibGpiodV2Driver.GetAvailableChips();
            var driver = new LibGpiodV2Driver(chips.ElementAt(0));

            _gpio = new GpioController(driver);

            _gpio.OpenPin(InkyDriverConstants.CS0_PIN, PinMode.Output);
            _gpio.OpenPin(InkyDriverConstants.CS1_PIN, PinMode.Output);
            _gpio.OpenPin(InkyDriverConstants.DC_PIN, PinMode.Output);
            _gpio.OpenPin(InkyDriverConstants.RESET_PIN, PinMode.Output);
            _gpio.OpenPin(InkyDriverConstants.BUSY_PIN, PinMode.Input);

            // Deselect CS pins
            _gpio.Write(InkyDriverConstants.CS0_PIN, PinValue.High);
            _gpio.Write(InkyDriverConstants.CS1_PIN, PinValue.High);

            var settings = new SpiConnectionSettings(busId: 0, chipSelectLine: 0)
            {
                Mode = SpiMode.Mode0,
                DataBitLength = 8,
                ClockFrequency = 10_000_000,
                DataFlow = DataFlow.MsbFirst
            };

            _spi = SpiDevice.Create(settings);

            // Reset Sequence
            _gpio.Write(InkyDriverConstants.RESET_PIN, PinValue.Low);
            Thread.Sleep(30);
            _gpio.Write(InkyDriverConstants.RESET_PIN, PinValue.High);
            Thread.Sleep(30);

            // EL133UF1_ANTM (0x74)
            SendCommand(0x74, InkyDriverConstants.CS0_SEL, [0xC0, 0x1C, 0x1C, 0xCC, 0xCC, 0xCC, 0x15, 0x15, 0x55]);

            // EL133UF1_CMD66 (0xF0)
            SendCommand(0xF0, InkyDriverConstants.CS_BOTH_SEL, [0x49, 0x55, 0x13, 0x5D, 0x05, 0x10]);
            // EL133UF1_PSR (0x00)
            SendCommand(0x00, InkyDriverConstants.CS_BOTH_SEL, [0xDF, 0x69]);
            // EL133UF1_PLL (0x30)
            SendCommand(0x30, InkyDriverConstants.CS_BOTH_SEL, [0x08]);
            // EL133UF1_CDI (0x50)
            SendCommand(0x50, InkyDriverConstants.CS_BOTH_SEL, [0xF7]);
            // EL133UF1_TCON (0x60)
            SendCommand(0x60, InkyDriverConstants.CS_BOTH_SEL, [0x03, 0x03]);
            // EL133UF1_AGID (0x86)
            SendCommand(0x86, InkyDriverConstants.CS_BOTH_SEL, [0x10]);
            // EL133UF1_PWS (0xE3)
            SendCommand(0xE3, InkyDriverConstants.CS_BOTH_SEL, [0x22]);
            // EL133UF1_CCSET (0xE0)
            SendCommand(0xE0, InkyDriverConstants.CS_BOTH_SEL, [0x01]);
            // EL133UF1_TRES (0x61) (Resolution)
            SendCommand(0x61, InkyDriverConstants.CS_BOTH_SEL, [0x04, 0xB0, 0x03, 0x20]); // 0x04B0 = 1200, 0x0320 = 800

            // EL133UF1_PWR (0x01)
            SendCommand(0x01, InkyDriverConstants.CS0_SEL, [0x0F, 0x00, 0x28, 0x2C, 0x28, 0x38]);
            // EL133UF1_EN_BUF (0xB6)
            SendCommand(0xB6, InkyDriverConstants.CS0_SEL, [0x07]);
            // EL133UF1_BTST_P (0x06)
            SendCommand(0x06, InkyDriverConstants.CS0_SEL, [0xD8, 0x18]);
            // EL133UF1_BOOST_VDDP_EN (0xB7)
            SendCommand(0xB7, InkyDriverConstants.CS0_SEL, [0x01]);
            // EL133UF1_BTST_N (0x05)
            SendCommand(0x05, InkyDriverConstants.CS0_SEL, [0xD8, 0x18]);
            // EL133UF1_BUCK_BOOST_VDDN (0xB0)
            SendCommand(0xB0, InkyDriverConstants.CS0_SEL, [0x01]);
            // EL133UF1_TFT_VCOM_POWER (0xB1)
            SendCommand(0xB1, InkyDriverConstants.CS0_SEL, [0x02]);
        }

        public void SetImage(ReadOnlySpan<byte> image)
        {
            using var magickImage = new MagickImage(image);
            SetImage(magickImage);
        }

        public void SetImage(MagickImage image)
        {
            if (image.Width != _eeprom.Width || image.Height != _eeprom.Height)
            {
                throw new NotSupportedException($"Image size {image.Width}x{image.Height} does not match display size {_eeprom.Width}x{_eeprom.Height}");
            }

            // Rotates counter-clockwise by k * 90 degrees. Negative values rotate clockwise.
            static byte[,] Rotate90(byte[,] src, int k)
            {
                int rows = src.GetLength(0);
                int cols = src.GetLength(1);

                // Normalize k to positive 0-3 range (CCW)
                k = k % 4;
                if (k < 0) k += 4;

                if (k == 0) return (byte[,])src.Clone();

                byte[,] result;

                if (k == 1) // 90 deg CCW
                {
                    result = new byte[cols, rows];
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            result[cols - 1 - c, r] = src[r, c];
                        }
                    }
                }
                else if (k == 2) // 180 deg
                {
                    result = new byte[rows, cols];
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            result[rows - 1 - r, cols - 1 - c] = src[r, c];
                        }
                    }
                }
                else // k == 3 (270 deg CCW or 90 deg CW)
                {
                    result = new byte[cols, rows];
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            result[c, rows - 1 - r] = src[r, c];
                        }
                    }
                }

                return result;
            }

            // Packs two 4-bit pixels into one byte (even index in the high nibble).
            // A trailing odd pixel is ignored; the display buffers have an even length.
            static List<byte> PackBuffer(List<byte> flatBuf)
            {
                List<byte> packed = new(flatBuf.Count / 2);

                for (int i = 0; i < flatBuf.Count - 1; i += 2)
                {
                    byte high = flatBuf[i];
                    byte low = flatBuf[i + 1];

                    packed.Add((byte)(((high << 4) & 0xF0) | (low & 0x0F)));
                }
                return packed;
            }

            var buf = ProcessImage(image, 0.0);

            // A 180 degree turn followed by a 90 degree clockwise turn is a 90 degree counter-clockwise turn.
            var region = Rotate90(buf, 1);

            List<byte> flatA = [];
            List<byte> flatB = [];

            int rows = region.GetLength(0);
            int cols = region.GetLength(1);

            // Flatten in row-major order, splitting at column 600 between the two controllers.
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (c < 600)
                    {
                        flatA.Add(region[r, c]);
                    }
                    else
                    {
                        flatB.Add(region[r, c]);
                    }
                }
            }

            var packedA = PackBuffer(flatA).ToArray();
            var packedB = PackBuffer(flatB).ToArray();

            // Send data to the display sections
            SendCommand(InkyDriverConstants.EL133UF1_DTM, InkyDriverConstants.CS0_SEL, packedA);
            SendCommand(InkyDriverConstants.EL133UF1_DTM, InkyDriverConstants.CS1_SEL, packedB);

            // Power On
            SendCommand(InkyDriverConstants.EL133UF1_PON, InkyDriverConstants.CS_BOTH_SEL, []);
            BusyWait(0.2);

            // Display Refresh (causes the actual visible update)
            SendCommand(InkyDriverConstants.EL133UF1_DRF, InkyDriverConstants.CS_BOTH_SEL, [0x00]);
            BusyWait(35.0); // Long wait for the refresh cycle

            // Power Off
            SendCommand(InkyDriverConstants.EL133UF1_POF, InkyDriverConstants.CS_BOTH_SEL, [0x00]);
            BusyWait(0.2);
        }

        private byte[,] ProcessImage(MagickImage image, double saturation = 0.5)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(saturation);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(saturation, 1);

            using var workImage = image.Clone();

            workImage.ColorSpace = ColorSpace.RGB;

            var width = workImage.Width;
            var height = workImage.Height;

            (int r, int g, int b)[] palette = new (int, int, int)[6];
            for (int i = 0; i < 6; i++)
            {
                var d = _desaturatedPalette[i];
                var s = _saturatedPalette[i];

                int pr = (int)Math.Round(d.R * (1.0 - saturation) + s.R * saturation);
                int pg = (int)Math.Round(d.G * (1.0 - saturation) + s.G * saturation);
                int pb = (int)Math.Round(d.B * (1.0 - saturation) + s.B * saturation);

                palette[i] = (pr, pg, pb);
            }

            float[,] rf = new float[height, width];
            float[,] gf = new float[height, width];
            float[,] bf = new float[height, width];

            var pixels = workImage.GetPixels();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    rf[y, x] = pixels[x, y, 0];
                    gf[y, x] = pixels[x, y, 1];
                    bf[y, x] = pixels[x, y, 2];
                }
            }

            byte[,] buffer = new byte[height, width];

            const double wRight = 7.0 / 16.0;
            const double wDownLeft = 3.0 / 16.0;
            const double wDown = 5.0 / 16.0;
            const double wDownRight = 1.0 / 16.0;

            static float ClampToQuantum(float v) => v < 0f ? 0f : (v > 65535f ? 65535f : v);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float oldR = rf[y, x];
                    float oldG = gf[y, x];
                    float oldB = bf[y, x];

                    // Find nearest palette entry (euclidean distance)
                    int bestIdx = 0;
                    double bestDist = double.MaxValue;
                    for (int i = 0; i < palette.Length; i++)
                    {
                        var (pr, pg, pb) = palette[i];
                        double dr = oldR - pr;
                        double dg = oldG - pg;
                        double db = oldB - pb;
                        double dist = dr * dr + dg * dg + db * db;
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestIdx = i;
                        }
                    }

                    buffer[y, x] = _colorRemap[bestIdx];

                    // Compute error (original - chosen)
                    var (r, g, b) = palette[bestIdx];
                    float errR = oldR - r;
                    float errG = oldG - g;
                    float errB = oldB - b;

                    if (x + 1 < width)
                    {
                        rf[y, x + 1] = ClampToQuantum((float)(rf[y, x + 1] + errR * wRight));
                        gf[y, x + 1] = ClampToQuantum((float)(gf[y, x + 1] + errG * wRight));
                        bf[y, x + 1] = ClampToQuantum((float)(bf[y, x + 1] + errB * wRight));
                    }

                    if (x - 1 >= 0 && y + 1 < height)
                    {
                        rf[y + 1, x - 1] = ClampToQuantum((float)(rf[y + 1, x - 1] + errR * wDownLeft));
                        gf[y + 1, x - 1] = ClampToQuantum((float)(gf[y + 1, x - 1] + errG * wDownLeft));
                        bf[y + 1, x - 1] = ClampToQuantum((float)(bf[y + 1, x - 1] + errB * wDownLeft));
                    }

                    if (y + 1 < height)
                    {
                        rf[y + 1, x] = ClampToQuantum((float)(rf[y + 1, x] + errR * wDown));
                        gf[y + 1, x] = ClampToQuantum((float)(gf[y + 1, x] + errG * wDown));
                        bf[y + 1, x] = ClampToQuantum((float)(bf[y + 1, x] + errB * wDown));
                    }

                    if (x + 1 < width && y + 1 < height)
                    {
                        rf[y + 1, x + 1] = ClampToQuantum((float)(rf[y + 1, x + 1] + errR * wDownRight));
                        gf[y + 1, x + 1] = ClampToQuantum((float)(gf[y + 1, x + 1] + errG * wDownRight));
                        bf[y + 1, x + 1] = ClampToQuantum((float)(bf[y + 1, x + 1] + errB * wDownRight));
                    }
                }
            }

            return buffer;
        }

        private void SendCommand(byte command, int csSel, ReadOnlySpan<byte> data)
        {
            // Select CS
            if ((csSel & InkyDriverConstants.CS0_SEL) != 0)
                _gpio.Write(InkyDriverConstants.CS0_PIN, PinValue.Low);

            if ((csSel & InkyDriverConstants.CS1_SEL) != 0)
                _gpio.Write(InkyDriverConstants.CS1_PIN, PinValue.Low);

            // Command Mode
            _gpio.Write(InkyDriverConstants.DC_PIN, PinValue.Low);
            Thread.Sleep(500);
            _spi.WriteByte(command);

            // Data Mode
            if (data.Length > 0)
            {
                _gpio.Write(InkyDriverConstants.DC_PIN, PinValue.High);
                int chunkSize = 4096;
                var readBuffer = new byte[chunkSize];
                int offset = 0;
                while (offset < data.Length)
                {
                    int len = Math.Min(chunkSize, data.Length - offset);
                    _spi.TransferFullDuplex(data.Slice(offset, len), readBuffer.AsSpan(0, len));
                    offset += len;
                }
            }

            // Deselect CS
            _gpio.Write(InkyDriverConstants.CS0_PIN, PinValue.High);
            _gpio.Write(InkyDriverConstants.CS1_PIN, PinValue.High);
            _gpio.Write(InkyDriverConstants.CS1_PIN, PinValue.Low);
        }

        private void BusyWait(double timeoutSeconds = 40.0)
        {
            if (_gpio.Read(InkyDriverConstants.BUSY_PIN) == PinValue.High)
            {
                var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
                while (_gpio.Read(InkyDriverConstants.BUSY_PIN) == PinValue.High)
                {
                    if (DateTime.UtcNow > deadline)
                    {
                        _logger.LogInformation("Busy Wait Timeout after {timeoutSeconds}s", timeoutSeconds);
                        return;
                    }
                    Thread.Sleep(100);
                }
            }
        }

        public void Dispose()
        {
            _gpio.Dispose();
            _spi.Dispose();
        }
    }
}