namespace CrafterBox.Models
{
    public sealed record BlobResource(bool DataIsBlob, Guid Id, Uri ResourceUri);
}
