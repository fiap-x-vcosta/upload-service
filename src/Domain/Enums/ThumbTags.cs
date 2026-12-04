namespace Domain.Enums;

public static class ThumbTags
{
    public const int Count = 5;

    public static string ObjectKey(Guid userId, Guid videoId, int index)
    {
        if (index is < 0 or >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Índice de thumb inválido.");
        }

        return $"{userId}/{videoId}/thumbs/{index}.jpg";
    }
}
