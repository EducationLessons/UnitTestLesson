namespace M03.DataDriven;

/// <summary>
/// Roma rakamı dönüştürücü.
///
/// ÖZELLİK TABANLI (property-based) test için mükemmel bir aday:
/// "her n için Parse(ToRoman(n)) == n" gibi bir DEĞİŞMEZ (invariant) tanımlayıp
/// tüm girdi uzayını tarayabiliriz.
/// </summary>
public static class RomanNumeral
{
    private static readonly (int Value, string Symbol)[] Map =
    [
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
        (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
        (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
    ];

    /// <summary>1..3999 aralığındaki sayıyı Roma rakamına çevirir.</summary>
    public static string ToRoman(int value)
    {
        if (value is < 1 or > 3999)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value), value, "Roma rakamları yalnızca 1..3999 aralığını destekler.");
        }

        var result = new System.Text.StringBuilder();
        foreach (var (amount, symbol) in Map)
        {
            while (value >= amount)
            {
                result.Append(symbol);
                value -= amount;
            }
        }

        return result.ToString();
    }

    /// <summary>Roma rakamını sayıya çevirir.</summary>
    public static int Parse(string roman)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roman);

        var index = 0;
        var total = 0;

        foreach (var (amount, symbol) in Map)
        {
            while (index + symbol.Length <= roman.Length &&
                   roman.AsSpan(index, symbol.Length).SequenceEqual(symbol))
            {
                total += amount;
                index += symbol.Length;
            }
        }

        if (index != roman.Length)
        {
            throw new FormatException($"Geçersiz Roma rakamı: '{roman}'.");
        }

        return total;
    }
}
