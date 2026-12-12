using System.Text;

namespace HyRest.OnBase.Core;

/// <summary>
/// An OnBase keyword mask: checks values against it and inserts its static characters.
/// </summary>
/// <remarks>
/// Mask characters: <c>A</c> a letter, <c>0</c> a digit, <c>9</c> a digit or one of <c>+ - . *</c>,
/// <c>X</c> any printable character that is not a symbol, and <c>S</c> the static character at the same
/// position in the static characters string (where OnBase writes a space as <c>\32</c>).
/// </remarks>
public class OnBaseKeywordMask
{
    private static readonly char[] AllowedFor9 = ['+', '-', '.', '*'];
    private readonly string _mask;
    private readonly string _staticCharacters;
    private readonly bool _fullFieldRequired;

    /// <summary>Creates the mask.</summary>
    /// <param name="mask">The mask string, for example <c>000S00S0000</c>.</param>
    /// <param name="staticCharacters">The static characters, aligned with <paramref name="mask"/>.</param>
    /// <param name="fullFieldRequired">Whether a value must fill the whole mask; otherwise a valid prefix is accepted.</param>
    public OnBaseKeywordMask(string mask, string? staticCharacters, bool fullFieldRequired = false)
    {
        _mask = mask.Trim();
        _staticCharacters = (staticCharacters ?? string.Empty).Replace("\\32", " ");
        _fullFieldRequired = fullFieldRequired;
    }

    /// <summary>The mask string.</summary>
    public string Mask => _mask;

    /// <summary>
    /// Fits <paramref name="value"/> to the mask, inserting static characters the value leaves out.
    /// </summary>
    /// <param name="value">The value, with or without the static characters.</param>
    /// <param name="result">The masked value on success; otherwise why the value does not fit.</param>
    /// <returns>Whether the value fits the mask.</returns>
    public bool TryApplyMask(string value, out string result)
    {
        if (ValidateMask(value))
        {
            result = value;
            return true;
        }

        var masked = new StringBuilder(_mask.Length);
        int position = 0;
        for (int i = 0; i < _mask.Length; i++)
        {
            char maskChar = _mask[i];
            if (position >= value.Length && !_fullFieldRequired && masked.Length > 0)
                break;
            if (maskChar == 'S')
            {
                if (!TryGetStatic(i, out char staticChar))
                {
                    result = $"The mask '{_mask}' has no static character at position {i}.";
                    return false;
                }
                if (position < value.Length && value[position] == staticChar)
                    position++;
                masked.Append(staticChar);
                continue;
            }
            if (position >= value.Length)
            {
                if (!_fullFieldRequired && masked.Length > 0)
                    break;
                result = $"The value '{value}' is shorter than the mask '{_mask}'.";
                return false;
            }
            char c = value[position];
            if (!Accepts(maskChar, c))
            {
                result = $"The character '{c}' at position {position} of '{value}' does not fit mask character '{maskChar}'.";
                return false;
            }
            masked.Append(c);
            position++;
        }
        if (position < value.Length)
        {
            result = $"The value '{value}' is longer than the mask '{_mask}'.";
            return false;
        }
        result = masked.ToString();
        return true;
    }

    /// <summary>Whether <paramref name="value"/> already matches the mask, static characters included.</summary>
    public bool ValidateMask(string value)
    {
        if (value.Length > _mask.Length || (_fullFieldRequired && value.Length != _mask.Length))
            return false;
        for (int i = 0; i < value.Length; i++)
        {
            char maskChar = _mask[i];
            bool ok = maskChar == 'S'
                ? TryGetStatic(i, out char staticChar) && staticChar == value[i]
                : Accepts(maskChar, value[i]);
            if (!ok)
                return false;
        }
        return true;
    }

    private bool TryGetStatic(int index, out char staticChar)
    {
        bool found = index < _staticCharacters.Length;
        staticChar = found ? _staticCharacters[index] : '\0';
        return found;
    }

    private static bool Accepts(char maskChar, char c) => maskChar switch
    {
        'A' => char.IsLetter(c),
        '0' => char.IsDigit(c),
        '9' => char.IsDigit(c) || AllowedFor9.Contains(c),
        'X' => !char.IsControl(c) && !char.IsWhiteSpace(c) && !char.IsSurrogate(c) && !char.IsSymbol(c),
        _ => false
    };
}
