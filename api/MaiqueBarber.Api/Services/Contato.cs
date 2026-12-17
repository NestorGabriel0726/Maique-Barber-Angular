namespace MaiqueBarber.Api.Services;

internal static class Contato
{
    public static string NormalizarTelefone(string telefone)
    {
        var digits = new string(telefone.Where(char.IsDigit).ToArray());
        if (digits.Length < 10 || digits.Length > 11)
            throw new ApiException(StatusCodes.Status400BadRequest, "Informe um telefone válido com DDD.");
        return digits.Length == 11
            ? $"({digits[..2]}) {digits[2..7]}-{digits[7..]}"
            : $"({digits[..2]}) {digits[2..6]}-{digits[6..]}";
    }
}
