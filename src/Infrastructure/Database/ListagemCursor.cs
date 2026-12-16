using System.Text;

namespace Infrastructure.Database;

public static class ListagemCursor
{
    public static string Encode(DateTime criadoEm, Guid id, bool towardNext, bool ascending)
    {
        var dir = towardNext ? 'n' : 'p';
        var sort = ascending ? 'a' : 'd';
        var payload = $"{criadoEm.Ticks:D}|{id:N}|{dir}|{sort}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static bool TryDecode(
        string cursor,
        out DateTime criadoEm,
        out Guid id,
        out bool towardNext,
        out bool ascending)
    {
        criadoEm = default;
        id = default;
        towardNext = true;
        ascending = false;
        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2:
                    padded += "==";
                    break;
                case 3:
                    padded += "=";
                    break;
            }

            var raw = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            var parts = raw.Split('|');
            if (parts.Length is not (2 or 4))
            {
                return false;
            }

            criadoEm = new DateTime(long.Parse(parts[0]), DateTimeKind.Utc);
            id = Guid.Parse(parts[1]);
            if (parts.Length == 2)
            {
                towardNext = true;
                ascending = false;
                return true;
            }

            towardNext = parts[2] switch
            {
                "n" => true,
                "p" => false,
                _ => throw new FormatException()
            };
            ascending = parts[3] switch
            {
                "a" => true,
                "d" => false,
                _ => throw new FormatException()
            };
            return true;
        }
        catch
        {
            return false;
        }
    }
}
