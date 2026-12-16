namespace Application.UseCases.Video.Commands.RegistrarObjetoRecebido;

public static class ObjectKeyOriginalParser
{
    public static bool TryParse(string objectName, out Guid userId, out Guid videoId)
    {
        userId = default;
        videoId = default;
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return false;
        }

        var parts = objectName.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3 || !string.Equals(parts[2], "original", StringComparison.Ordinal))
        {
            return false;
        }

        return Guid.TryParse(parts[0], out userId) && Guid.TryParse(parts[1], out videoId);
    }
}
