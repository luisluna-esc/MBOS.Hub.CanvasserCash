using CanvasserCash.Application.Services;
using CanvasserCash.core.Entities.Campaigns;

namespace CanvasserCash.Tests.Unit;

/// <summary>Fórmula "Billetes Ganados" de la hoja Reportes Diarios, sin base de datos.</summary>
public class CalculationTests
{
    private static readonly Campaign Excel = new()
    {
        HourValue = 10, PresentationValue = 15, BookValue = 50, BonusValue = 100,
    };

    [Theory]
    [InlineData(0, 0, 0, false, 0)]
    [InlineData(1, 0, 0, false, 10)]
    [InlineData(0, 1, 0, false, 15)]
    [InlineData(0, 0, 1, false, 50)]
    [InlineData(0, 0, 0, true, 100)]
    [InlineData(2, 3, 1, true, 215)]
    [InlineData(0.5, 0, 0, false, 5)]
    [InlineData(24, 100, 10, true, 2340)]
    public void Formula_del_excel(decimal hours, int presentations, int books, bool bonus, decimal expected) =>
        Assert.Equal(expected, DailyReportService.Calculate(Excel, hours, presentations, books, bonus));

    [Fact]
    public void Usa_los_valores_de_la_campaña_no_constantes()
    {
        var other = new Campaign { HourValue = 1, PresentationValue = 2, BookValue = 3, BonusValue = 4 };
        Assert.Equal(1 + 2 + 3 + 4, DailyReportService.Calculate(other, 1, 1, 1, true));
    }
}
