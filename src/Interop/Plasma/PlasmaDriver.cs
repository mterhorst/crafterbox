using CrafterBox.Services;
using System.Device.Spi;

namespace CrafterBox.Interop.Plasma
{
    public sealed class PlasmaDriver : IDisposable
    {
        private const byte s_bitHigh = 0xF8;
        private const byte s_bitLow = 0xC0;

        // 800 kHz LED data rate * 8 SPI bits per LED bit.
        private const int s_spiSpeed = 800_000 * 8;
        private const int s_bytesPerLed = 24;

        // Trailing zero bytes (~375 µs low) to latch the frame.
        private const int s_resetBytes = 300;
        private readonly byte[] _rawData;
        private readonly LEDColor[] _ledState;
        private readonly SpiDevice? _spi;

        private readonly ConfigService _config;
        private readonly ILogger<PlasmaDriver> _logger;

        public readonly int NumLeds;

        /// <summary>Global brightness scale: 1 (darkest) to 255 (full brightness).</summary>
        public byte Brightness { get; set; } = 255;

        public PlasmaDriver(ConfigService config, ILogger<PlasmaDriver> logger)
        {
            _config = config;
            _logger = logger;

            NumLeds = config.PlasmaConfig.NumberOfLeds;

            _rawData = new byte[NumLeds * s_bytesPerLed + s_resetBytes];
            _ledState = new LEDColor[NumLeds];

            Array.Fill(_ledState, new LEDColor());

            var devicePath = _config.PlasmaConfig.SPIDevicePath;

            var suffix = devicePath[(devicePath.IndexOf("spidev", StringComparison.Ordinal) + 6)..];
            var parts = suffix.Split('.');
            var bus = int.Parse(parts[0]);
            var chipSelect = int.Parse(parts[1]);

            var settings = new SpiConnectionSettings(bus, chipSelect)
            {
                Mode = SpiMode.Mode0,
                DataBitLength = 8,
                ClockFrequency = s_spiSpeed,
                DataFlow = DataFlow.MsbFirst
            };

            _spi = SpiDevice.Create(settings);

            _logger.LogInformation("Opened SPI device: {DevicePath}", devicePath);

            Thread.Sleep(100);
            Clear();
            Update();
        }

        /// <summary>Transmit the raw bitstream buffer to the wire via SPI.</summary>
        public void SendSpiData() => _spi?.Write(_rawData);

        /// <summary>Encode a single byte value into 8 NeoPixel SPI timing bytes written into <paramref name="destination"/>.</summary>
        public void ByteToBitstream(int value, Span<byte> destination)
        {
            for (int i = 0; i < 8; i++)
                destination[i] = (value & (1 << (7 - i))) != 0 ? s_bitHigh : s_bitLow;
        }

        /// <summary>
        /// Convert colour channels to a full NeoPixel SPI bitstream, written into <paramref name="destination"/>.
        /// </summary>
        public void ColorToSpiBitstream(int red, int green, int blue, Span<byte> destination)
        {
            Span<byte> r = stackalloc byte[8];
            Span<byte> g = stackalloc byte[8];
            Span<byte> b = stackalloc byte[8];
            ByteToBitstream(red, r);
            ByteToBitstream(green, g);
            ByteToBitstream(blue, b);

            b.CopyTo(destination);
            g.CopyTo(destination[8..]);
            r.CopyTo(destination[16..]);
        }

        /// <summary>Turn off every LED (sets all channels to 0).</summary>
        public void Clear() => Fill();

        /// <summary>Set every LED on the wire to the same colour.</summary>
        public void Fill(int red = 0, int green = 0, int blue = 0)
        {
            Array.Fill(_ledState, new LEDColor(red, green, blue));
        }

        /// <summary>Set the colour of a single LED by index.</summary>
        public bool SetLedColor(int index, int red, int green, int blue)
        {
            if ((uint)index < (uint)NumLeds)
            {
                _ledState[index] = new LEDColor(red, green, blue);
                return true;
            }
            return false;
        }

        /// <summary>Set a single LED's colour using an <see cref="LEDColor"/> instance.</summary>
        public bool SetLedColor(int index, LEDColor color)
        {
            if ((uint)index < (uint)NumLeds)
            {
                _ledState[index] = new LEDColor(color.Red, color.Green, color.Blue);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Return the current <see cref="LEDColor"/> for <paramref name="index"/>,
        /// or <see langword="null"/> if out of range.
        /// </summary>
        public LEDColor? GetLedColor(int index)
        {
            if ((uint)index < (uint)NumLeds)
            {
                var c = _ledState[index];
                return new LEDColor(c.Red, c.Green, c.Blue);
            }
            return null;
        }

        /// <summary>
        /// Flush the current LED state to the SPI.
        /// </summary>
        /// <param name="sleepSeconds"> Seconds to wait after transmission. Pass <see langword="null"/> to skip the delay.
        /// </param>
        public void Update(double? sleepSeconds = 0.1)
        {
            int idx = 0;
            int scale = Brightness;
            foreach (var led in _ledState)
            {
                int r = (led.Red * scale) / 255;
                int g = (led.Green * scale) / 255;
                int b = (led.Blue * scale) / 255;
                ColorToSpiBitstream(r, g, b, _rawData.AsSpan(idx, s_bytesPerLed));
                idx += s_bytesPerLed;
            }

            SendSpiData();

            if (sleepSeconds is double secs)
                Thread.Sleep(TimeSpan.FromSeconds(secs));
        }

        /// <summary>Clears the wire, flushes the final frame, and closes the SPI device.</summary>
        public void Dispose()
        {
            Clear();
            Update(sleepSeconds: null);
            Close();
        }

        /// <summary>Close the SPI device and release resources.</summary>
        private void Close()
        {
            try { _spi?.Dispose(); } catch { }
        }
    }
}