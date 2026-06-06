// tests/EveLogBrowser.Tests/Parsing/SessionDetectorTests.cs
using EveLogBrowser.Parsing;
using FluentAssertions;

namespace EveLogBrowser.Tests.Parsing;

public class SessionDetectorTests
{
    private static readonly string[] HeaderLines =
    [
        "------------------------------------------------------------",
        "  Gamelog",
        "  Listener: MyCharacter",
        "  Session Started: 2024.01.15 18:00:00",
        "------------------------------------------------------------"
    ];

    [Fact]
    public void TryExtractCharacterName_ValidHeader_ReturnsName()
    {
        SessionDetector.TryExtractCharacterName(HeaderLines, out var name).Should().BeTrue();
        name.Should().Be("MyCharacter");
    }

    [Fact]
    public void TryExtractCharacterName_NoListenerLine_ReturnsFalse()
    {
        var lines = new[] { "some random content", "no header here" };
        SessionDetector.TryExtractCharacterName(lines, out var name).Should().BeFalse();
        name.Should().BeNull();
    }

    [Fact]
    public void IsNewLoginBlock_ValidHeader_ReturnsTrue()
    {
        SessionDetector.IsNewLoginBlock(HeaderLines).Should().BeTrue();
    }

    [Fact]
    public void IsNewLoginBlock_RandomLines_ReturnsFalse()
    {
        var lines = new[] { "[ 2024.01.15 18:22:31 ] (combat) 450 to target - weapon" };
        SessionDetector.IsNewLoginBlock(lines).Should().BeFalse();
    }

    [Fact]
    public void TryExtractSessionStart_ValidHeader_ReturnsDateTime()
    {
        SessionDetector.TryExtractSessionStart(HeaderLines, out var dt).Should().BeTrue();
        dt.Should().Be(new DateTime(2024, 1, 15, 18, 0, 0));
    }
}
