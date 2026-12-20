namespace CrafterBox.Models.Kitronik
{
    public sealed record KitronikReading(DateTime Timestamp, KitronikMeasurement Measurement);
}
