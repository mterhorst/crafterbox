namespace CrafterBox.Models.Kitronik
{
    public sealed record KitronikDailySnapshot(DateOnly Date, int Index, TimeOnly Time, KitronikMeasurement Measurement);
}
