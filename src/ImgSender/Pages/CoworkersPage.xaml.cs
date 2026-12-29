using ImgSender.Core.Contacts;
using ImgSender.Services;

namespace ImgSender.Pages;

public partial class CoworkersPage : ContentPage
{
    private readonly CoworkerStore _coworkers;
    private readonly IContactPicker _contacts;

    public CoworkersPage(CoworkerStore coworkers, IContactPicker contacts)
    {
        InitializeComponent();
        (_coworkers, _contacts) = (coworkers, contacts);
        List.ItemsSource = coworkers.All;
    }

    private async void OnFromContactsClicked(object? sender, EventArgs e)
    {
        try
        {
            if (await _contacts.PickAsync() is not { } picked)
                return;

            if (string.IsNullOrWhiteSpace(picked.Name) || !PhoneNumber.TryNormalize(picked.PhoneNumber, out var number))
            {
                // Let them fix whatever is missing or unusual, such as an extension.
                await EditAsync(new(Guid.NewGuid(), picked.Name, picked.PhoneNumber));
                return;
            }

            // Picking someone already on the list updates their name instead of adding them twice.
            var id = _coworkers.All.FirstOrDefault(c => c.PhoneNumber == number)?.Id ?? Guid.NewGuid();
            _coworkers.Save(new(id, picked.Name.Trim(), number));
            List.ItemsSource = _coworkers.All;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Couldn't add the contact", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, EventArgs e) => await EditAsync(new(Guid.NewGuid(), "", ""));

    private async void OnCoworkerTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not Coworker coworker)
            return;

        switch (await DisplayActionSheetAsync(coworker.Name, "Cancel", "Delete", "Edit"))
        {
            case "Edit":
                await EditAsync(coworker);
                break;
            case "Delete":
                _coworkers.Delete(coworker.Id);
                List.ItemsSource = _coworkers.All;
                break;
        }
    }

    private async Task EditAsync(Coworker coworker)
    {
        var name = await DisplayPromptAsync("Coworker", "Name", initialValue: coworker.Name);
        if (string.IsNullOrWhiteSpace(name))
            return;

        var typed = coworker.PhoneNumber;
        while (true)
        {
            typed = await DisplayPromptAsync(name, "Mobile number", keyboard: Keyboard.Telephone, initialValue: typed);
            if (typed is null)
                return;
            if (PhoneNumber.TryNormalize(typed, out var number))
            {
                _coworkers.Save(coworker with { Name = name.Trim(), PhoneNumber = number });
                List.ItemsSource = _coworkers.All;
                return;
            }
            await DisplayAlertAsync("Check the number", "Enter a 10-digit number, or start with + and the country code.", "OK");
        }
    }
}
