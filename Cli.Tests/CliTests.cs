using System.Text.RegularExpressions;
using FracturedJson;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Cli.Tests;

/// <summary>
/// Tests for fracjson command-line parsing and help text.
/// </summary>
[TestClass]
public class CliTests
{
    [TestMethod]
    public void ShortHelpShowsExamplesAndHidesUncommonOptions()
    {
        var output = Render(CliHelp.WriteShort);

        StringAssert.Contains(output, "fracjson rawFile.json -o formattedFile.json");
        StringAssert.Contains(output, "echo '{\"a\":3,\"b\":false}' | fracjson > out.json");
        StringAssert.Contains(output, "fracjson --minify rawFile.json");
        StringAssert.Contains(output, "fracjson --help-all");
        StringAssert.Contains(output, "--length");
        StringAssert.Contains(output, "-a, --array");
        StringAssert.Contains(output, "-t, --table");
        StringAssert.Contains(output, "--comments");
        StringAssert.Contains(output, "--number-align");

        Assert.IsFalse(output.Contains("--MaxTotalLineLength"));
        Assert.IsFalse(output.Contains("--min-array-items"));
        Assert.IsFalse(output.Contains("--table-comma"));
        Assert.IsFalse(output.Contains("--collapse-open"));
        Assert.IsFalse(output.Contains("Alias:"));
        AssertLineLength(output, 80);
    }

    [TestMethod]
    public void FullHelpListsEveryOptionAndPropertyAlias()
    {
        var output = Render(CliHelp.WriteFull);

        var names = new[]
        {
            "--config", "--no-config", "--output-file", "--minify", "--time", "--wide",
            "--eol", "--length", "--inline", "--array", "--table", "--prop-padding",
            "--colon-before", "--table-comma", "--table-segments", "--split-blank", "--split-comment",
            "--min-array-items", "--always-expand", "--nested-pad", "--simple-pad",
            "--collapse-open", "--collapse-close", "--colon-pad", "--comma-pad", "--comment-pad",
            "--number-align", "--indent", "--tabs", "--prefix", "--comments", "--blanks", "--trailing",
            "-o,", "-l,", "-i,", "-a,", "-t,", "-c,",
            "--help-all", "--version",
            "Length and Complexity:", "Table Layout:", "Expanded Layout:",
            "Padding and Indenting:", "Comments and Preservation:",
            "BeforePaddingExceptNumbers (BPEN)", "TreatAsError (E)", "Normalize (N)",
        };
        foreach (var name in names)
            StringAssert.Contains(output, name, name);

        foreach (Match match in Regex.Matches(output, @"Alias: --([A-Za-z]+)"))
        {
            var propertyName = match.Groups[1].Value;
            var property = typeof(FracturedJsonOptions).GetProperty(propertyName);
            Assert.IsNotNull(property, propertyName);
        }

        AssertLineLength(output, 80);
    }

    [DataTestMethod]
    [DataRow("--help")]
    [DataRow("-h")]
    [DataRow("-?")]
    [DataRow("/h")]
    [DataRow("/?")]
    public void HelpSwitchExitsWithTheShortScreen(string flag)
    {
        var (settings, stdout, _) = Parse(flag);

        Assert.AreEqual(CliReturn.Success, settings.ImmediateExitReturnCode);
        StringAssert.Contains(stdout, "Common options:");
        Assert.IsFalse(stdout.Contains("--MaxTotalLineLength"));
    }

    [TestMethod]
    public void HelpAllExitsWithTheFullScreen()
    {
        var (settings, stdout, _) = Parse("--help-all");

        Assert.AreEqual(CliReturn.Success, settings.ImmediateExitReturnCode);
        StringAssert.Contains(stdout, "--MaxTotalLineLength");
        StringAssert.Contains(stdout, "Length and Complexity:");
        StringAssert.Contains(stdout, "Expanded Layout:");
    }

    [TestMethod]
    public void HelpAllWinsWhenCombinedWithHelp()
    {
        var (settings, stdout, _) = Parse("--help", "--help-all");

        Assert.AreEqual(CliReturn.Success, settings.ImmediateExitReturnCode);
        StringAssert.Contains(stdout, "--collapse-close");
    }

    [TestMethod]
    public void UnknownOptionIsAnErrorAndDoesNotShowHelp()
    {
        var (settings, stdout, stderr) = Parse("--not-a-real-option");

        Assert.AreEqual(CliReturn.UsageError, settings.ImmediateExitReturnCode);
        Assert.IsFalse(stdout.Contains("Examples:"));
        Assert.AreNotEqual(0, stderr.Length);
    }

    [TestMethod]
    public void HelpStillShowsWhenAnotherTokenIsUnknown()
    {
        var (settings, stdout, _) = Parse("--help", "--not-a-real-option");

        Assert.AreEqual(CliReturn.Success, settings.ImmediateExitReturnCode);
        StringAssert.Contains(stdout, "Common options:");
    }

    [TestMethod]
    public void PropertyNameAndShortAliasesOverrideDefaults()
    {
        var byProperty = CliParser.Parse(["--no-config", "--MaxTotalLineLength", "40"]);
        var byShort = CliParser.Parse(["--no-config", "-l", "40"]);
        var byWord = CliParser.Parse(["--no-config", "--length", "40"]);

        Assert.IsNull(byProperty.ImmediateExitReturnCode);
        Assert.AreEqual(40, byProperty.FjOptions.MaxTotalLineLength);
        Assert.AreEqual(40, byShort.FjOptions.MaxTotalLineLength);
        Assert.AreEqual(40, byWord.FjOptions.MaxTotalLineLength);
    }

    [TestMethod]
    public void EnumAliasesAndBooleanFalseAreAccepted()
    {
        var settings = CliParser.Parse(
        [
            "--no-config",
            "--comments", "P",
            "--table-comma", "BPEN",
            "--nested-pad", "false",
        ]);
        var byPropertyName = CliParser.Parse(["--no-config", "--CommentPolicy", "Remove"]);

        Assert.IsNull(settings.ImmediateExitReturnCode);
        Assert.AreEqual(CommentPolicy.Preserve, settings.FjOptions.CommentPolicy);
        Assert.AreEqual(TableCommaPlacement.BeforePaddingExceptNumbers, settings.FjOptions.TableCommaPlacement);
        Assert.IsFalse(settings.FjOptions.NestedBracketPadding);
        Assert.AreEqual(CommentPolicy.Remove, byPropertyName.FjOptions.CommentPolicy);
    }

    private static string Render(Action<TextWriter> write)
    {
        using var writer = new StringWriter();
        write(writer);
        return writer.ToString();
    }

    private static (CliSettings Settings, string Stdout, string Stderr) Parse(params string[] args)
    {
        var previousOut = Console.Out;
        var previousErr = Console.Error;
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        try
        {
            Console.SetOut(stdout);
            Console.SetError(stderr);
            var settings = CliParser.Parse(args);
            return (settings, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            Console.SetOut(previousOut);
            Console.SetError(previousErr);
        }
    }

    private static void AssertLineLength(string output, int max)
    {
        var lines = output.Split('\n');
        foreach (var line in lines)
        {
            var trimmed = line.TrimEnd('\r');
            Assert.IsTrue(trimmed.Length <= max, trimmed);
        }
    }
}
