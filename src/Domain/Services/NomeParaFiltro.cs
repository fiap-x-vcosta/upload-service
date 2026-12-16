using System.Text;

namespace Domain.Services;

public static class NomeParaFiltro
{
    public static string? Normalizar(string? raw)
    {
        if (raw is null)
        {
            return null;
        }

        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var sb = new StringBuilder(trimmed.Length);
        foreach (var c in trimmed.ToLowerInvariant())
        {
            if (char.IsWhiteSpace(c))
            {
                continue;
            }

            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
            }
        }

        return sb.Length == 0 ? null : sb.ToString();
    }
}
