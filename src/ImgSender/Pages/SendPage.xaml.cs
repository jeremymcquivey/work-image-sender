using ImgSender.Core.Contacts;
using ImgSender.Core.Messaging;
using ImgSender.Core.Photos;
using ImgSender.Services;

namespace ImgSender.Pages;

public sealed class RecipientRow(Coworker coworker, bool isPicked) : BindableObject
{
    private bool _isPicked = isPicked;

    public Coworker Coworker { get; } = coworker;

    public bool IsPicked
    {
        get => _isPicked;
        set
        {
            _isPicked = value;
            OnPropertyChanged();
        }
    }
}

public partial class SendPage : ContentPage
{
    private readonly Draft _draft;
    private readonly CoworkerStore _coworkers;
    private readonly IMessageSender _sender;
    private readonly List<RecipientRow> _rows;
    private IReadOnlyList<MessageDraft> _unsent = [];
    private bool _busy;

    public SendPage(Draft draft, CoworkerStore coworkers, IMessageSender sender)
    {
        InitializeComponent();
        (_draft, _coworkers, _sender) = (draft, coworkers, sender);

        Strip.ItemsSource = draft.Photos;
        _rows = coworkers.All.Select(c => new RecipientRow(c, coworkers.LastPicked.Contains(c.Id))).ToList();
        BindableLayout.SetItemsSource(Recipients, _rows);
        Recipients.IsVisible = !sender.PicksRecipients;
    }

    private void OnPhotoTapped(object? sender, TappedEventArgs e)
    {
        if (Form.IsEnabled && (sender as BindableObject)?.BindingContext is Photo photo)
            _draft.Photos.Remove(photo);
    }

    private void OnRecipientTapped(object? sender, TappedEventArgs e)
    {
        if (Form.IsEnabled && (sender as BindableObject)?.BindingContext is RecipientRow row)
            row.IsPicked = !row.IsPicked;
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        var drafts = _unsent;
        if (drafts.Count == 0)
        {
            var picked = _sender.PicksRecipients ? [] : _rows.Where(r => r.IsPicked).Select(r => r.Coworker).ToList();
            if (_draft.Photos.Count == 0 || (picked.Count == 0 && !_sender.PicksRecipients))
            {
                Status.Text = _draft.Photos.Count == 0 ? "There are no photos to send." : "Pick at least one person.";
                return;
            }

            if (!_sender.PicksRecipients)
                _coworkers.RememberPicked(picked.Select(c => c.Id));
            drafts = [new(
                MessageText.Compose(RepairOrder.Text, Description.Text),
                _draft.Photos.Select(p => p.Path).ToList(),
                picked)];
        }

        SetBusy(true);
        var progress = new Progress<string>(text => { if (_busy) Status.Text = text; });
        var errors = new List<string>();
        var unsent = new List<MessageDraft>();
        foreach (var draft in drafts)
        {
            try
            {
                var outcome = await _sender.SendAsync(draft, progress);
                if (outcome.Error is not null)
                    errors.Add(outcome.Error);
                unsent.AddRange(outcome.Unsent);
            }
            catch (Exception ex)
            {
                errors.Add(ex.Message);
                unsent.Add(draft);
            }
        }
        SetBusy(false);

        if (errors.Count > 0)
        {
            // The form stays locked: a retry resends exactly what's missing. Going back starts over.
            _unsent = unsent;
            Form.IsEnabled = false;
            Status.Text = string.Join("\n", errors);
            SendButton.Text = "Retry what didn't send";
            return;
        }

        _draft.Photos.Clear();
        _draft.Notice = _sender.PicksRecipients ? "" : "Sent.";
        await Shell.Current.GoToAsync("..");
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        SendButton.IsEnabled = Form.IsEnabled = !busy;
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { IsEnabled = !busy });
    }

    protected override bool OnBackButtonPressed() => _busy || base.OnBackButtonPressed();
}
