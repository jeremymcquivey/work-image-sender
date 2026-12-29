namespace ImgSender.Core.Contacts;

public static class PhoneNumber
{
    /// <summary>Converts typed input to +E.164 form, assuming US/Canada when there is no country code.</summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input.Trim();
        if (trimmed.Any(c => !char.IsAsciiDigit(c) && !"+-.() ".Contains(c)))
            return false;

        var digits = string.Concat(trimmed.Where(char.IsAsciiDigit));
        if (trimmed.StartsWith('+'))
        {
            if (digits.Length is < 8 or > 15)
                return false;
            normalized = "+" + digits;
            return true;
        }

        if (digits.Length == 11 && digits[0] == '1')
            digits = digits[1..];
        if (digits.Length != 10)
            return false;

        normalized = "+1" + digits;
        return true;
    }
}
