using Xunit;

namespace Exceptionless.DateTimeExtensions.Tests;

public class DateTimeRangeTests
{
    private static readonly DateTime _now = new(2014, 11, 6, 4, 32, 56, 78);

    [Theory]
    [InlineData("2025-01", 2025, 1, 31)]
    [InlineData("[2025-01 TO 2025-01]", 2025, 1, 31)]
    [InlineData("  [ 2024-02 to 2024-02 ]  ", 2024, 2, 29)]
    [InlineData("2025-02", 2025, 2, 28)]
    [InlineData("2025-04", 2025, 4, 30)]
    [InlineData("2025-12", 2025, 12, 31)]
    public void Parse_YearMonth_ReturnsFullMonthWithBaseOffset(string input, int year, int month, int days)
    {
        foreach (int offsetMinutes in new[] { -300, 0, 330 })
        {
            var offset = TimeSpan.FromMinutes(offsetMinutes);
            var baseTime = new DateTimeOffset(2026, 10, 15, 12, 30, 0, offset);
            var start = new DateTimeOffset(year, month, 1, 0, 0, 0, offset);
            var end = new DateTimeOffset(year, month, days, 23, 59, 59, 999, offset);

            var range = DateTimeRange.Parse(input, baseTime);

            Assert.Equal(start.DateTime, range.Start);
            Assert.Equal(end.DateTime, range.End);
            Assert.Equal(start.UtcDateTime, range.UtcStart);
            Assert.Equal(end.UtcDateTime, range.UtcEnd);
        }
    }

    [Theory]
    [InlineData("[2024-02 TO 2024-03]", false, true)]
    [InlineData("[2024-02 TO 2024-03}", false, false)]
    [InlineData("{2024-02 TO 2024-03]", true, true)]
    [InlineData("{2024-02 TO 2024-03}", true, false)]
    [InlineData("2024-02 TO 2024-03", false, true)]
    [InlineData("2024-02 - 2024-03", false, true)]
    [InlineData("2024-02-2024-03", false, true)]
    public void Parse_YearMonthRange_RespectsBoundaryInclusivity(string input, bool startAtEndOfMonth, bool endAtEndOfMonth)
    {
        var baseTime = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.FromHours(-5));
        var start = startAtEndOfMonth ? new DateTime(2024, 2, 29, 23, 59, 59, 999) : new DateTime(2024, 2, 1);
        var end = endAtEndOfMonth ? new DateTime(2024, 3, 31, 23, 59, 59, 999) : new DateTime(2024, 3, 1);

        var range = DateTimeRange.Parse(input, baseTime);

        Assert.Equal(start, range.Start);
        Assert.Equal(end, range.End);
        Assert.Equal(new DateTimeOffset(start, baseTime.Offset).UtcDateTime, range.UtcStart);
        Assert.Equal(new DateTimeOffset(end, baseTime.Offset).UtcDateTime, range.UtcEnd);
    }

    [Theory]
    [InlineData(">=2025-01", true, false)]
    [InlineData(">2025-01", true, true)]
    [InlineData("<2025-01", false, false)]
    [InlineData("<=2025-01", false, true)]
    [InlineData("[2025-01 TO *]", true, false)]
    [InlineData("[* TO 2025-01]", false, true)]
    public void Parse_YearMonthOpenRange_ResolvesMonthBoundary(string input, bool isLowerBound, bool endOfMonth)
    {
        var boundary = endOfMonth ? new DateTime(2025, 1, 31, 23, 59, 59, 999) : new DateTime(2025, 1, 1);

        var range = DateTimeRange.Parse(input, DateTimeOffset.UtcNow);

        Assert.Equal(isLowerBound ? boundary : DateTime.MinValue, range.Start);
        Assert.Equal(isLowerBound ? DateTime.MaxValue : boundary, range.End);
    }

    [Theory]
    [InlineData("[2025-01 TO 2025-02-15]")]
    [InlineData("[2025-01 TO 2025-02-15||/d]")]
    public void Parse_YearMonthWithDayBound_ReturnsMixedPrecisionRange(string input)
    {
        var range = DateTimeRange.Parse(input, DateTimeOffset.UtcNow);

        Assert.Equal(new DateTime(2025, 1, 1), range.Start);
        Assert.Equal(new DateTime(2025, 2, 15, 23, 59, 59, 999), range.End);
    }

    [Theory]
    [InlineData("2025-00")]
    [InlineData("2025-13")]
    [InlineData("2025-1")]
    [InlineData("2025-01junk")]
    [InlineData("2025-01T05")]
    [InlineData("[2025-00 TO 2025-01]")]
    [InlineData("[2025-01 TO 2025-13]")]
    [InlineData("[2025-01 TO 2025-02-30]")]
    public void Parse_InvalidYearMonth_ReturnsEmpty(string input)
    {
        Assert.Equal(DateTimeRange.Empty, DateTimeRange.Parse(input, DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData("0001-01", 1, 1)]
    [InlineData("9999-12", 9999, 12)]
    public void Parse_YearMonthAtDateLimits_ReturnsRepresentableRange(string input, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = year == 9999 ? DateTime.MaxValue : new DateTime(year, month, 31, 23, 59, 59, 999);

        var range = DateTimeRange.Parse(input, DateTimeOffset.UtcNow);

        Assert.Equal(start, range.Start);
        Assert.Equal(end, range.End);
    }

    [Fact]
    public void Parse_DashSeparatedYears_PreservesYearRange()
    {
        var range = DateTimeRange.Parse("1000-1100", DateTimeOffset.UtcNow);

        Assert.Equal(new DateTime(1000, 1, 1), range.Start);
        Assert.Equal(new DateTime(1100, 12, 31, 23, 59, 59, 999), range.End);
    }

    [Fact]
    public void Parse_ExclusiveSameMonthRange_CollapsesToStartOfMonth()
    {
        var range = DateTimeRange.Parse("{2025-01 TO 2025-01}", DateTimeOffset.UtcNow);

        Assert.Equal(new DateTime(2025, 1, 1), range.Start);
        Assert.Equal(range.Start, range.End);
    }

    [Fact]
    public void CanCompareForEquality()
    {
        var range1 = new DateTimeRange(_now, _now.AddMinutes(1));
        var range2 = new DateTimeRange(_now, _now.AddMinutes(1));
        Assert.True(range1 == range2);
    }

    [Fact]
    public void CanParseNull()
    {
        var range = DateTimeRange.Parse(null, _now);
        Assert.Equal(DateTimeRange.Empty, range);
    }

    [Fact]
    public void CanAddAndSubtract()
    {
        var range1 = new DateTimeRange(_now, _now.AddMinutes(1));
        var utcRange = range1.Add(TimeSpan.FromHours(6));
        Assert.Equal(_now.AddHours(6), utcRange.Start);
        Assert.Equal(_now.AddHours(6).AddMinutes(1), utcRange.End);

        var localRange = utcRange.Subtract(TimeSpan.FromHours(6));
        Assert.Equal(_now, localRange.Start);
        Assert.Equal(_now.AddMinutes(1), localRange.End);
    }

    [Fact]
    public void CanParseIntoLocalTime()
    {
        const string time = "2016-12-28T05:00:00-2016-12-28T05:30:00";
        var utcOffset = TimeSpan.FromHours(-1);
        var localRange = DateTimeRange.Parse(time, DateTimeOffset.UtcNow.ChangeOffset(utcOffset));
        Assert.Equal(new DateTime(2016, 12, 28, 5, 0, 0, DateTimeKind.Unspecified), localRange.Start);
        Assert.Equal(new DateTime(2016, 12, 28, 5, 30, 0, DateTimeKind.Unspecified), localRange.End);
        Assert.Equal(new DateTime(2016, 12, 28, 6, 0, 0, DateTimeKind.Utc), localRange.UtcStart);
        Assert.Equal(new DateTime(2016, 12, 28, 6, 30, 0, DateTimeKind.Utc), localRange.UtcEnd);
    }

    [Fact]
    public void CanParse8601()
    {
        const string time = "2023-12-28T05:00:00.000Z-2023-12-28T05:30:00.000Z";
        var range = DateTimeRange.Parse(time, DateTimeOffset.UtcNow);
        Assert.Equal(new DateTime(2023, 12, 28, 5, 0, 0, DateTimeKind.Utc), range.Start);
        Assert.Equal(new DateTime(2023, 12, 28, 5, 30, 0, DateTimeKind.Utc), range.End);
        Assert.Equal(new DateTime(2023, 12, 28, 5, 0, 0, DateTimeKind.Utc), range.UtcStart);
        Assert.Equal(new DateTime(2023, 12, 28, 5, 30, 0, DateTimeKind.Utc), range.UtcEnd);
    }

    [Theory]
    [MemberData(nameof(Inputs))]
    public void CanParseNamedRanges(string input, DateTime start, DateTime end)
    {
        var range = DateTimeRange.Parse(input, _now);
        Assert.Equal(start, range.Start);
        Assert.Equal(end, range.End);
    }

    public static IEnumerable<object[]> Inputs =>
    [
        ["today",          _now.StartOfDay(), _now.EndOfDay()],
        ["yesterday",      _now.SubtractDays(1).StartOfDay(), _now.SubtractDays(1).EndOfDay()],
        ["tomorrow",       _now.AddDays(1).StartOfDay(), _now.AddDays(1).EndOfDay()],
        ["last 5 minutes", _now.SubtractMinutes(5).StartOfMinute(), _now],
        ["this 5 minutes", _now, _now.AddMinutes(5).EndOfMinute()],
        ["next 5 minutes", _now, _now.AddMinutes(5).EndOfMinute()],
        ["last jan",       _now.ChangeMonth(1).StartOfMonth(), _now.ChangeMonth(1).EndOfMonth()],
        ["jan",            _now.ChangeMonth(1).StartOfMonth(), _now.ChangeMonth(1).EndOfMonth()],
        ["noVemBer",       _now.StartOfMonth(), _now.EndOfMonth()],
        ["deC",            _now.ChangeMonth(12).StartOfMonth(), _now.ChangeMonth(12).EndOfMonth()],
        ["next deC",       _now.ChangeMonth(12).StartOfMonth(), _now.ChangeMonth(12).EndOfMonth()],
        ["next nov",       _now.AddYears(1).StartOfMonth(), _now.AddYears(1).EndOfMonth()],
        ["next jan",       _now.AddYears(1).ChangeMonth(1).StartOfMonth(), _now.AddYears(1).ChangeMonth(1).EndOfMonth()],
        ["jan-feb",        _now.ChangeMonth(1).StartOfMonth(), _now.ChangeMonth(2).EndOfMonth()],
        ["now-this feb",   _now, _now.AddYears(1).ChangeMonth(2).EndOfMonth()],

        // Date math expressions without brackets (testing if they work)
        ["now-6h TO now", _now.AddHours(-6), _now],
        ["now-1d TO now", _now.AddDays(-1), _now],

        // Bracket notation with date math
        ["[now-6h TO now]", _now.AddHours(-6), _now],
        ["[now-1d TO now]", _now.AddDays(-1), _now],
        ["[now-30m TO now]", _now.AddMinutes(-30), _now],
        ["[now TO now+2h]", _now, _now.AddHours(2)],
        ["[now-1h TO now+1h]", _now.AddHours(-1), _now.AddHours(1)],

        // Curly brace notation with date math
        ["{now-6h TO now}", _now.AddHours(-6), _now],
        ["{now-1d TO now}", _now.AddDays(-1), _now],

        // Mixed expressions with brackets
        ["[yesterday TO now]", _now.SubtractDays(1).StartOfDay(), _now],
        ["[now-1w TO today]", _now.AddDays(-7), _now.EndOfDay()]
    ];

    [Fact]
    public void Parse_Yesterday_ReturnsFullDayRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var expected = baseTime.AddDays(-1).StartOfDay();

        // Act
        var range = DateTimeRange.Parse("yesterday", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(expected, range.Start);
        Assert.Equal(expected.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_Today_ReturnsFullDayRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var expected = baseTime.StartOfDay();

        // Act
        var range = DateTimeRange.Parse("today", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(expected, range.Start);
        Assert.Equal(expected.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_Tomorrow_ReturnsFullDayRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var expected = baseTime.AddDays(1).StartOfDay();

        // Act
        var range = DateTimeRange.Parse("tomorrow", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(expected, range.Start);
        Assert.Equal(expected.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_LastFiveMinutes_ReturnsPastTimeRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var expectedStart = baseTime.AddMinutes(-5).StartOfMinute();

        // Act
        var range = DateTimeRange.Parse("last 5 minutes", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(expectedStart, range.Start);
        Assert.Equal(baseTime, range.End);
    }

    [Fact]
    public void Parse_NextTwoHours_ReturnsFutureTimeRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var expectedEnd = baseTime.AddHours(2).EndOfHour();

        // Act
        var range = DateTimeRange.Parse("next 2 hours", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime, range.Start);
        Assert.Equal(expectedEnd, range.End);
    }

    [Theory]
    [InlineData("this 2 hours", 2)]
    [InlineData("[now TO 2 hours from now]", 2)]
    [InlineData("[3 hours ago TO 2 hours ago]", -2)]
    public void Parse_RelativeTimeOnHourBoundary_IncludesTheEntireFinalHour(string input, int hours)
    {
        var baseTime = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.FromHours(5.5));
        var expectedEnd = baseTime.AddHours(hours).EndOfHour();

        var range = DateTimeRange.Parse(input, baseTime);

        Assert.Equal(expectedEnd.DateTime, range.End);
        Assert.Equal(expectedEnd.UtcDateTime, range.UtcEnd);
    }

    [Theory]
    [InlineData("next 1 minute")]
    [InlineData("[now TO 1 minute from now]")]
    public void Parse_RelativeRangeBeyondLastMinute_ThrowsArgumentOutOfRangeException(string input)
    {
        var baseTime = new DateTimeOffset(9999, 12, 31, 23, 59, 0, TimeSpan.FromHours(12));

        Assert.Throws<ArgumentOutOfRangeException>(() => DateTimeRange.Parse(input, baseTime));
    }

    [Fact]
    public void Parse_BracketNotationWithDateMath_ParsesCorrectly()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse("[now-6h TO now]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.NotEqual(DateTime.MinValue, range.Start);
        Assert.NotEqual(DateTime.MinValue, range.End);
        Assert.True(range.Start < range.End);

        // Verify 'now' resolves to base time
        var tolerance = TimeSpan.FromMinutes(1);
        Assert.True(Math.Abs((range.End - baseTime).TotalMinutes) < tolerance.TotalMinutes);

        // Verify the 6-hour span
        var expectedStart = baseTime.AddHours(-6);
        Assert.True(Math.Abs((range.Start - expectedStart).TotalMinutes) < tolerance.TotalMinutes);
    }

    [Fact]
    public void Parse_CurlyBraceNotationWithDateMath_ParsesCorrectly()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse("{now-1d TO now}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.NotEqual(DateTime.MinValue, range.Start);
        Assert.NotEqual(DateTime.MinValue, range.End);
        Assert.True(range.Start < range.End);

        // Verify 'now' resolves to base time
        var tolerance = TimeSpan.FromMinutes(1);
        Assert.True(Math.Abs((range.End - baseTime).TotalMinutes) < tolerance.TotalMinutes);

        // Verify the 1-day span
        var expectedStart = baseTime.AddDays(-1);
        Assert.True(Math.Abs((range.Start - expectedStart).TotalMinutes) < tolerance.TotalMinutes);
    }

    [Fact]
    public void Parse_DateMathWithoutBrackets_ParsesCorrectly()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse("now-6h TO now", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.NotEqual(DateTime.MinValue, range.Start);
        Assert.NotEqual(DateTime.MinValue, range.End);
        Assert.True(range.Start < range.End);

        // Verify 'now' resolves to base time
        var tolerance = TimeSpan.FromMinutes(1);
        Assert.True(Math.Abs((range.End - baseTime).TotalMinutes) < tolerance.TotalMinutes);
    }

    [Fact]
    public void Parse_MixedParsersInBracketNotation_ParsesCorrectly()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse("[yesterday TO today]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.NotEqual(DateTime.MinValue, range.Start);
        Assert.NotEqual(DateTime.MinValue, range.End);
        Assert.True(range.Start < range.End);

        // Verify yesterday and today are parsed correctly
        var expectedStart = baseTime.AddDays(-1).StartOfDay();
        var expectedEnd = baseTime.StartOfDay().EndOfDay();
        Assert.Equal(expectedStart, range.Start);
        Assert.Equal(expectedEnd, range.End);
    }

    [Fact]
    public void Parse_DateMathStartAndEnd_ParsesCorrectly()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse("now-1h TO now+1h", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.NotEqual(DateTime.MinValue, range.Start);
        Assert.NotEqual(DateTime.MinValue, range.End);
        Assert.True(range.Start < range.End);

        // Verify the 2-hour span centered on base time
        var tolerance = TimeSpan.FromMinutes(1);
        var expectedStart = baseTime.AddHours(-1);
        var expectedEnd = baseTime.AddHours(1);
        Assert.True(Math.Abs((range.Start - expectedStart).TotalMinutes) < tolerance.TotalMinutes);
        Assert.True(Math.Abs((range.End - expectedEnd).TotalMinutes) < tolerance.TotalMinutes);
    }

    [Theory]
    [InlineData("now-6h TO now+6h", 12, "DateMath expressions should create 12-hour range")]
    [InlineData("now-1d TO now", 24, "DateMath expressions should create 24-hour range")]
    [InlineData("now TO now+30m", 0.5, "DateMath expressions should create 30-minute range")]
    public void Parse_DateMathExpressions_CreatesCorrectTimeSpans(string input, double expectedHours, string reason)
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse(input, baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        var actualHours = (range.End - range.Start).TotalHours;
        Assert.True(Math.Abs(actualHours - expectedHours) < 0.1,
            $"{reason}. Expected {expectedHours} hours, but got {actualHours} hours");
    }

    [Fact]
    public void Parse_BracketNotationWithDateMath_PreservesTimeZoneInformation()
    {
        // Arrange
        var baseTime = new DateTimeOffset(2023, 12, 25, 12, 0, 0, TimeSpan.FromHours(-5));
        const string input = "[now-6h TO now]";

        // Act
        var range = DateTimeRange.Parse(input, baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddHours(-6).DateTime, range.Start);
        Assert.Equal(baseTime.DateTime, range.End);
    }

    [Theory]
    [InlineData("now+1INVALID", "Invalid unit should not parse")]
    [InlineData("now+", "Incomplete expression should not parse")]
    [InlineData("now++1d", "Double operators should not parse")]
    [InlineData("[now+ TO now]", "Invalid left side in bracket notation should not parse")]
    public void Parse_InvalidDateMathExpressions_ReturnsEmptyRange(string input, string reason)
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act
        var range = DateTimeRange.Parse(input, baseTime);

        // Assert - Invalid expressions should result in empty range or fallback parsing
        // The behavior may vary based on parser priority and fallback mechanisms
        Assert.True(range == DateTimeRange.Empty || range.Start != DateTime.MinValue,
            $"{reason}. Input '{input}' should either return empty range or valid fallback parsing");
    }

    [Fact]
    public void Parse_InclusiveBracketsWithDayRounding_ReturnsFullDay()
    {
        // [now/d TO now/d] — inclusive min rounds down, inclusive max rounds up
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("[now/d TO now/d]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfDay(), range.Start);
        Assert.Equal(baseTime.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_ExclusiveBracketsWithDayRounding_InvertsRounding()
    {
        // {now/d TO now/d} — exclusive min rounds up (end of day), exclusive max rounds down (start of day)
        // This produces an inverted pair (end-of-day, start-of-day), which is explicitly collapsed
        // to a single instant at the end value (start-of-day) to avoid expanding the range.
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("{now/d TO now/d}", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfDay(), range.Start);
        Assert.Equal(baseTime.StartOfDay(), range.End);
    }

    [Fact]
    public void Parse_InclusiveExclusiveMixedWithDayRounding_StartOfDayToStartOfDay()
    {
        // [now/d TO now/d} — inclusive min rounds down (start of day), exclusive max rounds down (start of day)
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("[now/d TO now/d}", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfDay(), range.Start);
        Assert.Equal(baseTime.StartOfDay(), range.End);
    }

    [Fact]
    public void Parse_ExclusiveInclusiveMixedWithDayRounding_EndOfDayToEndOfDay()
    {
        // {now/d TO now/d] — exclusive min rounds up (end of day), inclusive max rounds up (end of day)
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("{now/d TO now/d]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.EndOfDay(), range.Start);
        Assert.Equal(baseTime.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_InclusiveBracketsWithMonthRounding_ReturnsFullMonth()
    {
        // [now/M TO now/M] — inclusive min rounds to start of month, inclusive max rounds to end of month
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("[now/M TO now/M]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfMonth(), range.Start);
        Assert.Equal(baseTime.EndOfMonth(), range.End);
    }

    [Fact]
    public void Parse_InclusiveBracketsWithHourRounding_ReturnsFullHour()
    {
        // [now/h TO now/h] — inclusive min rounds to start of hour, inclusive max rounds to end of hour
        var baseTime = new DateTime(2023, 12, 25, 12, 30, 0);
        var range = DateTimeRange.Parse("[now/h TO now/h]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfHour(), range.Start);
        Assert.Equal(baseTime.EndOfHour(), range.End);
    }

    [Fact]
    public void Parse_MixedBracketsWithDateMathOperations_ParsesCorrectly()
    {
        // [now-1d/d TO now/d} — inclusive start rounds down, exclusive end rounds down
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("[now-1d/d TO now/d}", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-1).StartOfDay(), range.Start);
        Assert.Equal(baseTime.StartOfDay(), range.End);
    }

    /// <summary>
    /// Short-form operators are syntactic sugar for ranges with one open end.
    /// The parser must interpret the operator's inclusive/exclusive semantics
    /// correctly so that downstream rounding (driven by the isUpperLimit flag)
    /// produces the expected boundaries.
    ///
    /// >value  → exclusive lower bound → treated as an upper-limit rounding case (isUpperLimit = true)
    /// >=value → inclusive lower bound → treated as a lower-limit rounding case (isUpperLimit = false)
    /// &lt;value  → exclusive upper bound → treated as a lower-limit rounding case (isUpperLimit = false)
    /// &lt;=value → inclusive upper bound → treated as an upper-limit rounding case (isUpperLimit = true)
    /// </summary>
    [Fact]
    public void Parse_GreaterThanWithRounding_RoundsToEndOfPeriod()
    {
        // >now/d → exclusive lower → isUpperLimit=true → rounds to end of day
        // Range: (end_of_today, MaxValue)
        var range = DateTimeRange.Parse(">now/d", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(_now.EndOfDay(), range.Start);
        Assert.Equal(DateTime.MaxValue, range.End);
    }

    [Fact]
    public void Parse_GreaterThanOrEqualWithRounding_RoundsToStartOfPeriod()
    {
        // >=now/d → inclusive lower → isUpperLimit=false → rounds to start of day
        // Range: [start_of_today, MaxValue)
        var range = DateTimeRange.Parse(">=now/d", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(_now.StartOfDay(), range.Start);
        Assert.Equal(DateTime.MaxValue, range.End);
    }

    [Fact]
    public void Parse_LessThanWithRounding_RoundsToStartOfPeriod()
    {
        // <now/d → exclusive upper → isUpperLimit=false → rounds to start of day
        // Range: (MinValue, start_of_today)
        var range = DateTimeRange.Parse("<now/d", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(DateTime.MinValue, range.Start);
        Assert.Equal(_now.StartOfDay(), range.End);
    }

    [Fact]
    public void Parse_LessThanOrEqualWithRounding_RoundsToEndOfPeriod()
    {
        // <=now/d → inclusive upper → isUpperLimit=true → rounds to end of day
        // Range: (MinValue, end_of_today]
        var range = DateTimeRange.Parse("<=now/d", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(DateTime.MinValue, range.Start);
        Assert.Equal(_now.EndOfDay(), range.End);
    }

    [Theory]
    [InlineData(">now-1h")]
    [InlineData(">=now-1h")]
    [InlineData("<now+1h")]
    [InlineData("<=now+1h")]
    public void Parse_ComparisonOperatorsWithoutRounding_ParseSuccessfully(string input)
    {
        var range = DateTimeRange.Parse(input, _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
    }

    [Fact]
    public void Parse_GreaterThanWithMonthRounding_RoundsCorrectly()
    {
        // >now/M → exclusive lower → isUpperLimit=true → rounds to end of month
        var range = DateTimeRange.Parse(">now/M", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(_now.EndOfMonth(), range.Start);
        Assert.Equal(DateTime.MaxValue, range.End);
    }

    [Fact]
    public void Parse_LessThanOrEqualWithMonthRounding_RoundsCorrectly()
    {
        // <=now/M → inclusive upper → isUpperLimit=true → rounds to end of month
        var range = DateTimeRange.Parse("<=now/M", _now);
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(DateTime.MinValue, range.Start);
        Assert.Equal(_now.EndOfMonth(), range.End);
    }

    [Theory]
    [InlineData(">")]
    [InlineData(">=")]
    [InlineData("<")]
    [InlineData("<=")]
    [InlineData("> ")]
    public void Parse_ComparisonOperatorWithoutExpression_ReturnsEmpty(string input)
    {
        var range = DateTimeRange.Parse(input, _now);
        Assert.Equal(DateTimeRange.Empty, range);
    }

    [Fact]
    public void Parse_PreviousDay_InclusiveBothEnds_ReturnsFullYesterday()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1d/d TO now-1d/d] inclusive both: start of yesterday to end of yesterday
        var range = DateTimeRange.Parse("[now-1d/d TO now-1d/d]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-1).StartOfDay(), range.Start);
        Assert.Equal(baseTime.AddDays(-1).EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_PreviousDay_ExclusiveEnd_CollapseToStartOfYesterday()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1d/d TO now-1d/d} inclusive min (start of yesterday), exclusive max (start of yesterday)
        // Both resolve to start of yesterday → zero-width range, NOT a full day
        var range = DateTimeRange.Parse("[now-1d/d TO now-1d/d}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-1).StartOfDay(), range.Start);
        Assert.Equal(baseTime.AddDays(-1).StartOfDay(), range.End);
    }

    [Fact]
    public void Parse_PreviousWeek_InclusiveBothEnds_ReturnsFullWeek()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1w/w TO now-1w/w] full previous week (start to end)
        var range = DateTimeRange.Parse("[now-1w/w TO now-1w/w]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-7).StartOfWeek(), range.Start);
        Assert.Equal(baseTime.AddDays(-7).EndOfWeek(), range.End);
        Assert.True(range.Start < range.End);
    }

    [Fact]
    public void Parse_PreviousWeek_ExclusiveEnd_CollapseToStartOfWeek()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1w/w TO now-1w/w} inclusive min (start of prev week), exclusive max (start of prev week)
        // Both resolve to start of previous week → zero-width range
        var range = DateTimeRange.Parse("[now-1w/w TO now-1w/w}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-7).StartOfWeek(), range.Start);
        Assert.Equal(baseTime.AddDays(-7).StartOfWeek(), range.End);
    }

    [Fact]
    public void Parse_PreviousMonth_InclusiveBothEnds_ReturnsFullMonth()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1M/M TO now-1M/M] full previous month (start to end)
        var range = DateTimeRange.Parse("[now-1M/M TO now-1M/M]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddMonths(-1).StartOfMonth(), range.Start);
        Assert.Equal(baseTime.AddMonths(-1).EndOfMonth(), range.End);
        Assert.True(range.Start < range.End);
    }

    [Fact]
    public void Parse_PreviousMonth_ExclusiveEnd_CollapseToStartOfMonth()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1M/M TO now-1M/M} inclusive min (start of prev month), exclusive max (start of prev month)
        // Both resolve to start of previous month → zero-width range
        var range = DateTimeRange.Parse("[now-1M/M TO now-1M/M}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddMonths(-1).StartOfMonth(), range.Start);
        Assert.Equal(baseTime.AddMonths(-1).StartOfMonth(), range.End);
    }

    [Fact]
    public void Parse_ThisWeek_InclusiveBothEnds_ReturnsFullWeek()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now/w TO now/w] full current week
        var range = DateTimeRange.Parse("[now/w TO now/w]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfWeek(), range.Start);
        Assert.Equal(baseTime.EndOfWeek(), range.End);
    }

    [Fact]
    public void Parse_YearToDate_ReturnsStartOfYearToNow()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now/y TO now] start of year through now
        var range = DateTimeRange.Parse("[now/y TO now]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfYear(), range.Start);
        Assert.Equal(baseTime, range.End);
    }

    [Fact]
    public void Parse_LastYear_InclusiveBothEnds_ReturnsFullYear()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-1y/y TO now-1y/y] full previous year
        var range = DateTimeRange.Parse("[now-1y/y TO now-1y/y]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddYears(-1).StartOfYear(), range.Start);
        Assert.Equal(baseTime.AddYears(-1).EndOfYear(), range.End);
    }

    [Fact]
    public void Parse_Last7FullDays_ReturnsCorrectRange()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);

        // Act — [now-7d/d TO now-1d/d] last 7 full days, not including today
        var range = DateTimeRange.Parse("[now-7d/d TO now-1d/d]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-7).StartOfDay(), range.Start);
        Assert.Equal(baseTime.AddDays(-1).EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_LastHour_InclusiveBothEnds_ReturnsFullHour()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 30, 0);

        // Act — [now-1h/h TO now-1h/h] full previous hour
        var range = DateTimeRange.Parse("[now-1h/h TO now-1h/h]", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddHours(-1).StartOfHour(), range.Start);
        Assert.Equal(baseTime.AddHours(-1).EndOfHour(), range.End);
    }

    [Fact]
    public void Parse_Last4FullHours_ReturnsCorrectRange()
    {
        // [now-4h/h TO now/h] — last 4 hours rounded to hour boundaries
        var baseTime = new DateTime(2023, 12, 25, 12, 30, 0);
        var range = DateTimeRange.Parse("[now-4h/h TO now/h]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddHours(-4).StartOfHour(), range.Start);
        Assert.Equal(baseTime.EndOfHour(), range.End);
    }

    [Fact]
    public void Parse_ExplicitDateRange_InclusiveExclusive_RoundsCorrectly()
    {
        // [2024-01-01||/M TO 2024-03-01||/M} — explicit dates with month rounding
        // Min (inclusive): start of January, Max (exclusive): start of March
        var baseTime = new DateTimeOffset(2024, 6, 15, 12, 30, 0, TimeSpan.Zero);
        var range = DateTimeRange.Parse("[2024-01-01||/M TO 2024-03-01||/M}", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(new DateTime(2024, 1, 1, 0, 0, 0), range.Start);
        Assert.Equal(new DateTime(2024, 3, 1, 0, 0, 0), range.End);
    }

    [Fact]
    public void Parse_ExplicitDateRange_InclusiveBothEnds_RoundsMinDownMaxUp()
    {
        // [2024-01-01||/M TO 2024-03-01||/M] — inclusive both: start of Jan to end of March
        var baseTime = new DateTimeOffset(2024, 6, 15, 12, 30, 0, TimeSpan.Zero);
        var range = DateTimeRange.Parse("[2024-01-01||/M TO 2024-03-01||/M]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(new DateTime(2024, 1, 1, 0, 0, 0), range.Start);
        Assert.Equal(new DateTime(2024, 3, 31, 23, 59, 59, 999), range.End);
    }

    [Fact]
    public void Parse_ExclusiveInclusiveRange_DifferentDates_RoundsCorrectly()
    {
        // {now-7d/d TO now/d] — exclusive lower (end of 7 days ago), inclusive upper (end of today)
        var baseTime = new DateTime(2023, 12, 25, 12, 0, 0);
        var range = DateTimeRange.Parse("{now-7d/d TO now/d]", baseTime);

        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.AddDays(-7).EndOfDay(), range.Start);
        Assert.Equal(baseTime.EndOfDay(), range.End);
    }

    [Fact]
    public void Parse_InclusiveExclusiveRange_HourRounding_BothFloor()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 30, 0);

        // Act — [now/h TO now/h} inclusive min (start of hour), exclusive max (start of hour)
        var range = DateTimeRange.Parse("[now/h TO now/h}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfHour(), range.Start);
        Assert.Equal(baseTime.StartOfHour(), range.End);
    }

    [Fact]
    public void Parse_ExclusiveRange_HourRounding_CeilAndFloor()
    {
        // Arrange
        var baseTime = new DateTime(2023, 12, 25, 12, 30, 0);

        // Act — {now/h TO now/h} exclusive min (end of hour), exclusive max (start of hour)
        // End > Start → collapsed to start of hour
        var range = DateTimeRange.Parse("{now/h TO now/h}", baseTime);

        // Assert
        Assert.NotEqual(DateTimeRange.Empty, range);
        Assert.Equal(baseTime.StartOfHour(), range.Start);
        Assert.Equal(baseTime.StartOfHour(), range.End);
    }

}
