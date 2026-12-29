using ImgSender.Core.Contacts;

namespace ImgSender.Core.Messaging;

/// <summary>
/// A way to get photos to coworkers. To add one (Google Voice, say), implement this and
/// change the registration in MauiProgram.cs; the pages adapt to <see cref="PicksRecipients"/>.
/// </summary>
public interface IMessageSender
{
    /// <summary>
    /// True if another app takes over and asks who to send to. The send page then hides
    /// the coworker list, and drafts arrive with no recipients.
    /// </summary>
    bool PicksRecipients { get; }

    /// <summary>Delivery problems are reported in the outcome, not thrown.</summary>
    Task<SendOutcome> SendAsync(MessageDraft draft, IProgress<string>? progress = null);
}

public sealed record MessageDraft(
    string Text,
    IReadOnlyList<string> PhotoPaths,
    IReadOnlyList<Coworker> Recipients);

/// <param name="Error">What went wrong, for display. Null when everything was sent or handed off.</param>
/// <param name="Unsent">Only what still needs sending, so a retry doesn't repeat what got through.</param>
public sealed record SendOutcome(string? Error, IReadOnlyList<MessageDraft> Unsent)
{
    public static SendOutcome Success { get; } = new(null, []);
}
