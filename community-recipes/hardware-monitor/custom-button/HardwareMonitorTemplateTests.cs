using System.Text.Json;
using MacroDeck.Sdk.Actions;
using NUnit.Framework;

namespace Ziopuzzle.CustomButton.Tests;

// Copy into the upstream Custom Button 0.49.0 test directory and set HW_TEMPLATE_DIRECTORY.
public class HardwareMonitorTemplateTests
{
    private static string DirectoryPath => Environment.GetEnvironmentVariable("HW_TEMPLATE_DIRECTORY")
        ?? throw new InvalidOperationException("Set HW_TEMPLATE_DIRECTORY to the community template directory.");
    private static ButtonSettings Settings(string channel = "hardware-test") => new(channel,
        File.ReadAllText(Path.Combine(DirectoryPath, "hardware-monitor.xml")),
        File.ReadAllText(Path.Combine(DirectoryPath, "initial.json"))) { WholeButtonInteraction = false };

    private static async Task Update(DataHub hub, string channel, string json)
    {
        var result = await new UpdateValuesAction(hub).CreateExecutor().ExecuteAsync(new ActionExecutionContext
        {
            Parameters = new Dictionary<string, object> { ["channel"] = channel, ["json"] = json }
        });
        Assert.That(result.Status, Is.EqualTo(ActionResultStatus.Succeeded));
    }

    private static string Color(ButtonSession session, string suffix) => ButtonTests.Nodes(session.BuildTree().Root)
        .Single(node => node.Id.EndsWith(suffix, StringComparison.Ordinal)).Properties["color"].GetString()!;

    [Test]
    public async Task InitialDataShowsSixMissingReadingsWithoutInventingValues()
    {
        await using var session = new ButtonSession(ButtonTests.Surface(), Settings(), new DataHub());
        foreach (var key in new[] { "cpuLoad", "ramLoad", "cpuTemp", "gpuTemp", "ssd1Temp", "ssd2Temp" })
        {
            Assert.That(ButtonTests.Text(session.BuildTree(), "." + key + "Missing"), Is.EqualTo("—"));
            Assert.That(Color(session, "." + key + "Missing"), Is.EqualTo("#9ca3af"));
        }
    }

    [Test]
    public async Task LiveActionUpdatesAllSixAndAppliesIndependentThresholds()
    {
        var hub = new DataHub();
        await using var session = new ButtonSession(ButtonTests.Surface(), Settings(), hub);
        await Update(hub, "hardware-test", """{"cpuLoad":"0","ramLoad":"42","cpuTemp":"75","gpuTemp":"85","ssd1Temp":54,"ssd2Temp":65}""");
        session.Refresh();
        Assert.That(ButtonTests.Text(session.BuildTree(), ".cpuLoadValue"), Is.EqualTo("0 %"));
        Assert.That(ButtonTests.Text(session.BuildTree(), ".ramLoadValue"), Is.EqualTo("42 %"));
        Assert.That(ButtonTests.Text(session.BuildTree(), ".cpuTempValue"), Is.EqualTo("75 °C"));
        Assert.That(Color(session, ".cpuTempValue"), Is.EqualTo("#fcd34d"));
        Assert.That(Color(session, ".gpuTempValue"), Is.EqualTo("#fca5a5"));
        Assert.That(Color(session, ".ssd1TempValue"), Is.EqualTo("#86efac"));
        Assert.That(Color(session, ".ssd2TempValue"), Is.EqualTo("#fca5a5"));
        await Update(hub, "hardware-test", """{"cpuLoad":23,"ramLoad":45,"cpuTemp":90,"gpuTemp":70,"ssd1Temp":55,"ssd2Temp":null}""");
        session.Refresh();
        Assert.That(Color(session, ".cpuTempValue"), Is.EqualTo("#fca5a5"));
        Assert.That(Color(session, ".gpuTempValue"), Is.EqualTo("#fcd34d"));
        Assert.That(Color(session, ".ssd1TempValue"), Is.EqualTo("#fcd34d"));
        Assert.That(ButtonTests.Text(session.BuildTree(), ".ssd2TempMissing"), Is.EqualTo("—"));
    }

    [Test]
    public async Task MissingAndNonNumericValuesRecoverAndChannelsStayIndependent()
    {
        var hub = new DataHub();
        await using var first = new ButtonSession(ButtonTests.Surface(), Settings("first"), hub);
        await using var second = new ButtonSession(ButtonTests.Surface(), Settings("second"), hub);
        await Update(hub, "first", """{"cpuTemp":"unavailable","gpuTemp":null}""");
        first.Refresh(); second.Refresh();
        Assert.That(ButtonTests.Text(first.BuildTree(), ".cpuTempMissing"), Is.EqualTo("—"));
        Assert.That(ButtonTests.Text(first.BuildTree(), ".gpuTempMissing"), Is.EqualTo("—"));
        await Update(hub, "first", """{"cpuTemp":50,"gpuTemp":"65"}""");
        first.Refresh(); second.Refresh();
        Assert.That(ButtonTests.Text(first.BuildTree(), ".cpuTempValue"), Is.EqualTo("50 °C"));
        Assert.That(Color(first, ".cpuTempValue"), Is.EqualTo("#86efac"));
        Assert.That(ButtonTests.Text(second.BuildTree(), ".cpuTempMissing"), Is.EqualTo("—"));
    }
}

