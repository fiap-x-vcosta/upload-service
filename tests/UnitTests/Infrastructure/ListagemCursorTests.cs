using Infrastructure.Database;

namespace UnitTests.Infrastructure;

public sealed class ListagemCursorTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void EncodeDecode_RoundTrip(bool towardNext, bool ascending)
    {
        var criadoEm = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        var encoded = ListagemCursor.Encode(criadoEm, id, towardNext, ascending);
        Assert.True(ListagemCursor.TryDecode(encoded, out var decodedEm, out var decodedId, out var dir, out var asc));
        Assert.Equal(criadoEm, decodedEm);
        Assert.Equal(id, decodedId);
        Assert.Equal(towardNext, dir);
        Assert.Equal(ascending, asc);
    }

    [Fact]
    public void TryDecode_FormatoLegadoDuasPartes_AssumeNextDesc()
    {
        var criadoEm = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var id = Guid.NewGuid();
        var payload = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{criadoEm.Ticks:D}|{id:N}"))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        Assert.True(ListagemCursor.TryDecode(payload, out var em, out var decodedId, out var towardNext, out var ascending));
        Assert.Equal(criadoEm, em);
        Assert.Equal(id, decodedId);
        Assert.True(towardNext);
        Assert.False(ascending);
    }

    [Theory]
    [InlineData("")]
    [InlineData("%%%")]
    [InlineData("not-base64")]
    public void TryDecode_Invalido_RetornaFalse(string cursor)
    {
        Assert.False(ListagemCursor.TryDecode(cursor, out _, out _, out _, out _));
    }

    [Fact]
    public void TryDecode_DirecaoInvalida_RetornaFalse()
    {
        var criadoEm = DateTime.UtcNow;
        var id = Guid.NewGuid();
        var payload = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{criadoEm.Ticks:D}|{id:N}|x|d"))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        Assert.False(ListagemCursor.TryDecode(payload, out _, out _, out _, out _));
    }
}
