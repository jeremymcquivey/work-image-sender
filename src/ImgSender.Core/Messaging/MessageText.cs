namespace ImgSender.Core.Messaging;

public static class MessageText
{
    public static string Compose(string? repairOrder, string? description)
    {
        var ro = repairOrder?.Trim().TrimStart('#') ?? "";
        var text = description?.Trim() ?? "";
        return (ro, text) switch
        {
            ("", _) => text,
            (_, "") => $"RO# {ro}",
            _ => $"RO# {ro}: {text}",
        };
    }
}
