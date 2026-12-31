using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Http.Auth;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class CotaUploadTests(CustomWebApplicationFactory factory)
{
    private const long Mb = 1024 * 1024;

    [Fact]
    public async Task Sessao_VideoMaiorQueOPlano_422()
    {
        var userId = Guid.NewGuid();
        factory.Assinatura.Definir(userId, maxUploadMbMes: 100, maxVideoMb: 5);
        var client = CriarClient(userId);

        var noLimite = await CriarSessaoAsync(client, 5 * Mb);
        var acima = await CriarSessaoAsync(client, (5 * Mb) + 1);

        Assert.Equal(HttpStatusCode.Accepted, noLimite.StatusCode);
        Assert.Equal(
            (HttpStatusCode.UnprocessableEntity, "Limite do plano excedido", "O vídeo excede o tamanho máximo de 5 MB por vídeo do seu plano."),
            await LerProblemAsync(acima));
    }

    [Fact]
    public async Task Sessao_VolumeMensalExcedido_422_ECancelarLiberaAReserva()
    {
        var userId = Guid.NewGuid();
        factory.Assinatura.Definir(userId, maxUploadMbMes: 10, maxVideoMb: 10);
        var client = CriarClient(userId);
        var reservada = await CriarSessaoAsync(client, 6 * Mb);
        var videoId = await LerVideoIdAsync(reservada);

        var excedida = await CriarSessaoAsync(client, 5 * Mb);
        Assert.Equal(
            (HttpStatusCode.UnprocessableEntity, "Limite do plano excedido", "O envio ultrapassa o volume mensal de 10 MB do seu plano. Disponível: 4 MB."),
            await LerProblemAsync(excedida));

        await client.PostAsync($"/upload/videos/{videoId}/cancelamento", null);
        var aceita = await CriarSessaoAsync(client, 10 * Mb);
        Assert.Equal(HttpStatusCode.Accepted, aceita.StatusCode);
    }

    [Fact]
    public async Task Retomada_NaoContaAPropriaSessao_EMantemODeclaradoQuandoExcede()
    {
        var userId = Guid.NewGuid();
        factory.Assinatura.Definir(userId, maxUploadMbMes: 10, maxVideoMb: 20);
        var client = CriarClient(userId);
        var videoId = await LerVideoIdAsync(await CriarSessaoAsync(client, 6 * Mb));

        var aceita = await RetomarAsync(client, videoId, 10 * Mb);
        var excedida = await RetomarAsync(client, videoId, (10 * Mb) + 1);

        Assert.Equal(HttpStatusCode.OK, aceita.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, excedida.StatusCode);
        Assert.Equal(10 * Mb, (await ObterUsoAsync(userId))[0].Bytes);
    }

    [Fact]
    public async Task Sessao_AssinaturaIndisponivel_503()
    {
        var userId = Guid.NewGuid();
        factory.Assinatura.Indisponibilizar(userId);

        var response = await CriarSessaoAsync(CriarClient(userId), Mb);

        Assert.Equal(
            (HttpStatusCode.ServiceUnavailable, "Service Unavailable", "Não foi possível consultar os limites do plano. Tente novamente em instantes."),
            await LerProblemAsync(response));
        Assert.Equal(0, (await ObterUsoAsync(userId))[0].Bytes);
    }

    [Fact]
    public async Task Sessoes_Simultaneas_NaoUltrapassamOVolume()
    {
        var userId = Guid.NewGuid();
        factory.Assinatura.Definir(userId, maxUploadMbMes: 5, maxVideoMb: 5);
        var client = CriarClient(userId);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => CriarSessaoAsync(client, Mb)));

        Assert.Equal(5, respostas.Count(r => r.StatusCode == HttpStatusCode.Accepted));
        Assert.Equal(7, respostas.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(5 * Mb, (await ObterUsoAsync(userId))[0].Bytes);
    }

    [Fact]
    public async Task Uso_DevolveMesesDoMaisRecenteAoMaisAntigo()
    {
        var userId = Guid.NewGuid();
        await CriarSessaoAsync(CriarClient(userId), 3 * Mb);

        var meses = await ObterUsoAsync(userId, "?meses=12");

        Assert.Equal(12, meses.Count);
        Assert.Equal(3 * Mb, meses[0].Bytes);
        Assert.All(meses.Skip(1), m => Assert.Equal(0, m.Bytes));
        Assert.Equal(meses.OrderByDescending(m => m.Mes, StringComparer.Ordinal), meses);
        Assert.True(DateTime.TryParseExact(
            meses[0].Mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _));
    }

    [Theory]
    [InlineData("?meses=0", true, HttpStatusCode.BadRequest)]
    [InlineData("?meses=13", true, HttpStatusCode.BadRequest)]
    [InlineData("", false, HttpStatusCode.Unauthorized)]
    public async Task Uso_RequisicaoInvalida(string query, bool comChave, HttpStatusCode esperado)
    {
        using var request = CriarUsoRequest(Guid.NewGuid(), query, comChave);

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(esperado, response.StatusCode);
    }

    private HttpClient CriarClient(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.CreateToken(userId));
        return client;
    }

    private static Task<HttpResponseMessage> CriarSessaoAsync(HttpClient client, long tamanhoBytes) =>
        client.PostAsJsonAsync(
            "/upload/videos",
            new { nomeOriginal = "a.mp4", contentType = "video/mp4", tamanhoBytes });

    private static Task<HttpResponseMessage> RetomarAsync(HttpClient client, Guid videoId, long tamanhoBytes) =>
        client.PostAsJsonAsync(
            $"/upload/videos/{videoId}/retomada-upload",
            new { contentType = "video/mp4", tamanhoBytes });

    private static async Task<Guid> LerVideoIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("videoId").GetGuid();

    private async Task<List<(string Mes, long Bytes)>> ObterUsoAsync(Guid userId, string query = "")
    {
        using var request = CriarUsoRequest(userId, query, comChave: true);
        var response = await factory.CreateClient().SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(userId, body.GetProperty("userId").GetGuid());
        return body.GetProperty("meses")
            .EnumerateArray()
            .Select(m => (m.GetProperty("mes").GetString()!, m.GetProperty("bytesEnviados").GetInt64()))
            .ToList();
    }

    private static HttpRequestMessage CriarUsoRequest(Guid userId, string query, bool comChave)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/system/upload/usuarios/{userId}/uso{query}");
        if (comChave)
        {
            request.Headers.Add(ServiceKeyAuthorizeAttribute.HeaderName, "integration-service-auth-key");
        }

        return request;
    }

    private static async Task<(HttpStatusCode Status, string? Title, string? Detail)> LerProblemAsync(
        HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (
            response.StatusCode,
            problem.GetProperty("title").GetString(),
            problem.GetProperty("detail").GetString());
    }
}
