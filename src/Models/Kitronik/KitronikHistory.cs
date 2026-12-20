namespace CrafterBox.Models.Kitronik
{
    public sealed record KitronikHistory(List<KitronikReading> Readings, List<KitronikDailySnapshot> Snapshots);
}
