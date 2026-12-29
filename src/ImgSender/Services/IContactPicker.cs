namespace ImgSender.Services;

public sealed record PickedContact(string Name, string PhoneNumber);

public interface IContactPicker
{
    /// <summary>Shows the phone's contact list. Null if nobody was picked.</summary>
    Task<PickedContact?> PickAsync();
}
