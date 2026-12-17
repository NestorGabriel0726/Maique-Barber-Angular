using Microsoft.EntityFrameworkCore;

namespace MaiqueBarber.Api.Data.Repositories;

internal sealed class ConflitoPersistenciaException(Exception causa)
    : Exception("Conflito de persistência na agenda.", causa);

internal static class ConflitoPersistencia
{
    public static bool EhConcorrencia(Exception ex)
    {
        for (var cur = ex; cur is not null; cur = cur.InnerException)
        {
            if (cur is ConflitoPersistenciaException or DbUpdateConcurrencyException)
                return true;

            var msg = cur.Message;
            if (msg.Contains("could not serialize", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("40001", StringComparison.Ordinal)
                || msg.Contains("deadlock", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
