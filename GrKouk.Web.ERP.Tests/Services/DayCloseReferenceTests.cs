using GrKouk.Web.ERP.Services;

namespace GrKouk.Web.ERP.Tests.Services;

/// <summary>The Z part of a day close reference: with the cash machine's code when the cashier sent one.</summary>
public class DayCloseReferenceTests
{
    [Theory]
    [InlineData("B", "450-B")]
    [InlineData(" b ", "450-B")]
    [InlineData(null, "450")]
    [InlineData("", "450")]
    [InlineData("  ", "450")]
    public void ZReference_adds_the_machine_only_when_there_is_one(string? machineCode, string expected) =>
        Assert.Equal(expected, DayCloseUploadService.ZReference(450, machineCode));
}
