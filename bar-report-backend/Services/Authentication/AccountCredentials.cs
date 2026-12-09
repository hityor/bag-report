using System.Text;

namespace bar_report_backend.Services.Authentication;

public static class AccountCredentials
{
    public static string NormalizeLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login) || login.Length > 256)
            throw new ArgumentException("Укажите логин длиной до 256 символов.", nameof(login));
        return login.Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    }

    public static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 15 or > 1024)
            throw new ArgumentException("Пароль должен содержать от 15 до 1024 символов.", nameof(password));
    }
}
