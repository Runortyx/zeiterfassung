using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class TimeInputTests
{
    [Theory]
    [InlineData("08:00", 8, 0)]
    [InlineData("8:30", 8, 30)]
    [InlineData("8.30", 8, 30)]
    [InlineData("0830", 8, 30)]
    [InlineData("830", 8, 30)]
    [InlineData("8", 8, 0)]
    [InlineData(" 17:05 ", 17, 5)]
    [InlineData("0", 0, 0)]
    [InlineData("23:59", 23, 59)]
    public void Gueltige_Eingaben(string text, int h, int m)
    {
        Assert.True(TimeInput.TryParse(text, out var t, out _));
        Assert.Equal(new TimeOnly(h, m), t);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("24:00")]
    [InlineData("12:60")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("12345")]
    [InlineData("8:5:0")]
    public void Ungueltige_Eingaben_liefern_Fehlertext(string text)
    {
        Assert.False(TimeInput.TryParse(text, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("25", "Stunde 25")]
    [InlineData("24:00", "Stunde 24")]
    [InlineData("2500", "Stunde 25")]
    [InlineData("12:60", "Minute 60")]
    [InlineData("875", "Minute 75")]
    [InlineData("abc", "keine Uhrzeit")]
    [InlineData("12345", "keine Uhrzeit")]
    [InlineData("-1", "keine Uhrzeit")]
    public void Fehlertext_nennt_die_Ursache(string text, string expected)
    {
        Assert.False(TimeInput.TryParse(text, out _, out var error));
        Assert.Contains(expected, error);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(45, "0:45")]
    [InlineData(480, "8:00")]
    [InlineData(-90, "-1:30")]
    [InlineData(6005, "100:05")]
    public void Dauer_formatieren(int minutes, string expected) =>
        Assert.Equal(expected, TimeInput.FormatDuration(minutes));
}
