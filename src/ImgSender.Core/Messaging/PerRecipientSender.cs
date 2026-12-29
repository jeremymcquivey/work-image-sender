using ImgSender.Core.Contacts;

namespace ImgSender.Core.Messaging;

/// <summary>
/// Sends each coworker their own messages (no group text), one photo per message so each
/// photo gets the carrier's whole size allowance. The text goes with the first photo.
/// </summary>
public abstract class PerRecipientSender : IMessageSender
{
    public bool PicksRecipients => false;

    public async Task<SendOutcome> SendAsync(MessageDraft draft, IProgress<string>? progress = null)
    {
        var errors = new List<string>();
        var unsent = new List<MessageDraft>();

        foreach (var recipient in draft.Recipients)
        {
            for (var i = 0; i < draft.PhotoPaths.Count; i++)
            {
                progress?.Report($"Sending to {recipient.Name} ({i + 1} of {draft.PhotoPaths.Count})…");
                var text = i == 0 ? draft.Text : "";
                try
                {
                    await SendOneAsync(recipient, text, draft.PhotoPaths[i]);
                }
                catch (Exception ex)
                {
                    // Skip this person's remaining photos: they'd likely fail too, and would arrive out of order.
                    errors.Add($"{recipient.Name}: {ex.Message}");
                    unsent.Add(new(text, draft.PhotoPaths.Skip(i).ToList(), [recipient]));
                    break;
                }
            }
        }

        return errors.Count == 0 ? SendOutcome.Success : new(string.Join("\n", errors), unsent);
    }

    /// <summary>Completes when the message has been accepted by the carrier; throws otherwise.</summary>
    protected abstract Task SendOneAsync(Coworker recipient, string text, string photoPath);
}
