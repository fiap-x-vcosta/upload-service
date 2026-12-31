namespace Domain.Services;

public static class MesCalendario
{
    public static DateTime InicioUtc(DateTime dataUtc) =>
        new(dataUtc.Year, dataUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
}
