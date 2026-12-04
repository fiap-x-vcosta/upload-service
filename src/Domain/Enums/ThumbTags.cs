namespace Domain.Enums;

public static class ThumbTags
{
    public const int Count = 5;

    public static readonly IReadOnlyList<string> All =
    [
        "1s",
        "-1s",
        "1/2",
        "2/5",
        "4/5"
    ];

    public static string Tag(int index)
    {
        if (index is < 0 or >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Índice de thumb inválido.");
        }

        return All[index];
    }

    public static string ObjectKey(Guid userId, Guid videoId, int index)
    {
        _ = Tag(index);
        return $"{userId}/{videoId}/thumbs/{index}.jpg";
    }
}
