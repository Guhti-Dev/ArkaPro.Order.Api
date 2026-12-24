using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Datas de calendário (emissão e validade do orçamento): só o dia importa, sem hora
/// nem fuso. São gravadas como meia-noite UTC daquele dia.
/// </summary>
public static class CalendarDate
{
    /// <summary>
    /// Usa o DIA informado como veio, sem converter fuso. O front envia "AAAA-MM-DD"
    /// (Kind Unspecified); <c>ToUniversalTime()</c> aplicaria o fuso do servidor e
    /// poderia trocar o dia.
    /// </summary>
    public static DateTime From(DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

    private static readonly TimeZoneInfo Brasilia = ResolveBrasilia();

    /// <summary>
    /// Hoje no horário de Brasília, segundo o relógio do SERVIDOR. Use para a data de
    /// emissão: não depende do relógio (possivelmente errado) do computador do usuário.
    /// </summary>
    public static DateTime TodayInBrazil() =>
        From(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Brasilia));

    /// <summary>
    /// Dia em Brasília de um instante UTC (ex.: início de um filtro de período), no formato das
    /// datas de calendário. Para comparar com emissão, abertura e decisão do orçamento.
    /// </summary>
    public static DateTime DayInBrazil(DateTime utcInstant) =>
        From(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcInstant, DateTimeKind.Utc), Brasilia));

    /// <summary>Data de validade: emissão + validade na unidade informada (dias, meses ou anos).</summary>
    public static DateTime ValidUntil(DateTime issueDate, int validity, ValidityUnit unit) => From(unit switch
    {
        ValidityUnit.Months => issueDate.AddMonths(validity),
        ValidityUnit.Years  => issueDate.AddYears(validity),
        _                   => issueDate.AddDays(validity),
    });

    private static TimeZoneInfo ResolveBrasilia()
    {
        // IANA (Linux/macOS/Docker) e Windows; sem base de fusos, usa UTC-3 fixo
        // (o Brasil não tem horário de verão desde 2019).
        foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasília", "BRT");
    }
}
