namespace M03.DataDriven;

/// <summary>Parola gücü seviyeleri.</summary>
public enum PasswordStrength
{
    Weak = 0,
    Medium = 1,
    Strong = 2,
}

/// <summary>
/// Parola gücünü puanlar. Çok sayıda sınır durumu olduğu için
/// MemberData / ClassData ile beslenen testler için iyi bir örnektir.
/// </summary>
public static class PasswordPolicy
{
    public static PasswordStrength Evaluate(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return PasswordStrength.Weak;
        }

        var score = 0;
        if (password.Any(char.IsLower)) score++;
        if (password.Any(char.IsUpper)) score++;
        if (password.Any(char.IsDigit)) score++;
        if (password.Any(ch => !char.IsLetterOrDigit(ch))) score++;
        if (password.Length >= 12) score++;

        return score switch
        {
            >= 5 => PasswordStrength.Strong,
            >= 3 => PasswordStrength.Medium,
            _ => PasswordStrength.Weak,
        };
    }
}
