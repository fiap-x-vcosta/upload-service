namespace Domain.Enums;

public static class ThumbTags
{
    public static readonly IReadOnlyList<string> All =
    [
        "1s",
        "-1s",
        "1/2",
        "2/5",
        "4/5"
    ];

    public static string ObjectKey(Guid userId, Guid videoId, string tagSlug) =>
        $"{userId}/{videoId}/thumbs/{tagSlug}.jpg";
}
