namespace ControleBancoHora.Services;

public static class TempoHelper
{
    public static string FormatarMinutos(int minutos)
    {
        var sinal = minutos < 0 ? "-" : minutos > 0 ? "+" : "";
        var absoluto = Math.Abs(minutos);
        var horas = absoluto / 60;
        var mins = absoluto % 60;
        return $"{sinal}{horas}h {mins:D2}min";
    }

    public static string FormatarDuracao(int minutos)
    {
        var absoluto = Math.Abs(minutos);
        var horas = absoluto / 60;
        var mins = absoluto % 60;
        return $"{horas}h {mins:D2}min";
    }
}
