namespace CrafterBox.Models.Kitronik
{
    public sealed record KitronikMeasurement(double TemperatureC,
                                             double PressurePa,
                                             double HumidityPercent,
                                             double GasResistanceOhm,
                                             int IaqPercent,
                                             int Eco2Ppm);
}
