using System.Reflection;
using FracturedJson;

namespace Cli;

/// <summary>
/// Help text for the fracjson command. <c>--help</c> is a short screen. <c>--help-all</c> lists every option.
/// Property-name aliases keep working either way and are printed only on the full screen.
/// </summary>
public static class CliHelp
{
    public const string Description = "Reformats a JSON document to make it highly human-readable.";

    public static void WriteShort(TextWriter writer)
    {
        WriteIntro(writer);

        WriteGroup(writer, "Common options:",
        [
            Item("--config <file>", "File containing FracturedJsonOptions"),
            Item("--no-config", "Ignore config files; use flags and defaults"),
            Item("-o, --output-file <file>", "Write to this file (overwrites it)"),
            Item("--minify", "One-line JSON (overrides most formatting)"),
            Item("-l, --length <n>", "Max characters per line (incl. indent)"),
            Item("-i, --inline <n>", "Max nesting depth allowed inline on one line"),
            Item("-a, --array <n>", "Max nesting for compact array rows"),
            Item("-t, --table <n>", "Max nesting for table-style formatting"),
            Item("--indent <n>", "Spaces per indent level"),
            Item("-c, --comments <policy>", "Preserve, Remove, or TreatAsError"),
            Item("--number-align <align>", "Left, Right, Decimal, or Normalize"),
            Item("-?, -h, --help", "Show this summary"),
            Item("--help-all", "Show every option"),
            Item("--version", "Show version information"),
        ]);

        writer.WriteLine($"Full option list: fracjson --help-all");
        writer.WriteLine($"Docs: {_docsUrl}");
        writer.WriteLine();
        writer.WriteLine(LibraryVersionLine());
    }

    public static void WriteFull(TextWriter writer)
    {
        WriteIntro(writer);

        writer.WriteLine("  Shorter names are listed first. Formatting options also accept the");
        writer.WriteLine("  FracturedJsonOptions property name, shown on the lines below.");
        writer.WriteLine("  Boolean options accept true or false. A bare flag means true");
        writer.WriteLine("  (--tabs, or --tabs true). Use --tabs false to turn a setting off.");
        writer.WriteLine("  An omitted option keeps the config-file value, or the built-in default.");
        writer.WriteLine();

        WriteGroup(writer, "Command:",
        [
            Item("--config <file>", "File containing FracturedJsonOptions"),
            Item("--no-config", "Ignore config files; use flags and defaults"),
            Item("-o, --output-file <file>", "Write to this file (overwrites it)"),
            Item("--minify", "One-line JSON (overrides most formatting)"),
            Item("--time", "Write elapsed formatting time to stdout"),
            Item("--wide", "Adjust display width for East Asian", "(CJK) wide characters"),
        ],
        [
            "Config files use FracturedJsonOptions property names, not the short flags.",
            "Comments are allowed. If --config is omitted, fracjson searches upward from",
            "the input file's directory, or the working directory when reading stdin, for",
            ".fracturedjson, .fracturedjson.jsonc, or .fracturedjson.json.",
        ]);

        WriteGroup(writer, "Length and Complexity:",
        [
            Setting("-l, --length <n>", "Max characters per line (incl. indent)",
                nameof(FracturedJsonOptions.MaxTotalLineLength), _defaults.MaxTotalLineLength),
            Setting("-i, --inline <n>", "Max nesting depth allowed inline on one line",
                nameof(FracturedJsonOptions.MaxInlineComplexity), _defaults.MaxInlineComplexity),
            Setting("-a, --array <n>", "Max nesting for compact arrays",
                nameof(FracturedJsonOptions.MaxCompactArrayComplexity), _defaults.MaxCompactArrayComplexity,
                "(multiple items per row)"),
            Setting("-t, --table <n>", "Max nesting for table-style formatting",
                nameof(FracturedJsonOptions.MaxTableRowComplexity), _defaults.MaxTableRowComplexity),
            Setting("--min-array-items <n>", "Minimum items per row for compact arrays",
                nameof(FracturedJsonOptions.MinCompactArrayRowItems), _defaults.MinCompactArrayRowItems),
            Setting("--always-expand <n>", "Force expansion from root down to this depth",
                nameof(FracturedJsonOptions.AlwaysExpandDepth), _defaults.AlwaysExpandDepth,
                "(-1 = no force)"),
        ]);

        WriteGroup(writer, "Table Layout:",
        [
            Setting("--table-segments", "Sections of containers can be",
                nameof(FracturedJsonOptions.AllowTableSegments), _defaults.AllowTableSegments,
                "table-formatted independently"),
            Setting("--split-blank", "Blank lines force separate table formatting",
                nameof(FracturedJsonOptions.SplitTableSegmentsAtBlankLines),
                _defaults.SplitTableSegmentsAtBlankLines),
            Setting("--split-comment", "Standalone comments force separate",
                nameof(FracturedJsonOptions.SplitTableSegmentsAtComments),
                _defaults.SplitTableSegmentsAtComments,
                "table formatting"),
            Setting("--table-comma <place>", "Comma position in table rows",
                nameof(FracturedJsonOptions.TableCommaPlacement), _defaults.TableCommaPlacement,
                "BeforePadding (BP), AfterPadding (AP),",
                "BeforePaddingExceptNumbers (BPEN)"),
            Setting("--number-align <align>", "Number column alignment",
                nameof(FracturedJsonOptions.NumberListAlignment), _defaults.NumberListAlignment,
                "Left (L), Right (R), Decimal (D),",
                "Normalize (N)"),
        ]);

        WriteGroup(writer, "Expanded Layout:",
        [
            Setting("--collapse-open", "Opening brackets don't require their own lines",
                nameof(FracturedJsonOptions.CollapseOpeningBrackets), _defaults.CollapseOpeningBrackets),
            Setting("--collapse-close", "Closing brackets don't require their own lines",
                nameof(FracturedJsonOptions.CollapseClosingBrackets), _defaults.CollapseClosingBrackets),
            Setting("--prop-padding <n>", "Max spaces used to line up property values",
                nameof(FracturedJsonOptions.MaxPropNamePadding), _defaults.MaxPropNamePadding),
            Setting("--colon-before", "Place colon before (instead of after)",
                nameof(FracturedJsonOptions.ColonBeforePropNamePadding), _defaults.ColonBeforePropNamePadding,
                "the property-name padding"),
        ]);

        WriteGroup(writer, "Padding and Indenting:",
        [
            Setting("--indent <n>", "Spaces per indent level",
                nameof(FracturedJsonOptions.IndentSpaces), _defaults.IndentSpaces),
            Setting("--tabs", "Use tabs instead of spaces for indent",
                nameof(FracturedJsonOptions.UseTabToIndent), _defaults.UseTabToIndent),
            Setting("--simple-pad", "Space inside []/{} for simple",
                nameof(FracturedJsonOptions.SimpleBracketPadding), _defaults.SimpleBracketPadding,
                "(primitive-only) containers"),
            Setting("--nested-pad", "Space inside []/{} for complex",
                nameof(FracturedJsonOptions.NestedBracketPadding), _defaults.NestedBracketPadding,
                "(nested) containers"),
            Setting("--colon-pad", "Space after colon",
                nameof(FracturedJsonOptions.ColonPadding), _defaults.ColonPadding),
            Setting("--comma-pad", "Space after comma",
                nameof(FracturedJsonOptions.CommaPadding), _defaults.CommaPadding),
            Setting("--comment-pad", "Space between comment and value",
                nameof(FracturedJsonOptions.CommentPadding), _defaults.CommentPadding),
            Setting("--eol <style>", "Line ending style",
                nameof(FracturedJsonOptions.JsonEolStyle), _defaults.JsonEolStyle,
                "Default (platform), Lf, Crlf"),
        ]);

        WriteGroup(writer, "Comments and Preservation:",
        [
            Setting("-c, --comments <policy>", "How to handle // or /* */ comments",
                nameof(FracturedJsonOptions.CommentPolicy), _defaults.CommentPolicy,
                "TreatAsError (E), Remove (R), Preserve (P)"),
            Setting("--blanks", "Keep blank lines from input",
                nameof(FracturedJsonOptions.PreserveBlankLines), _defaults.PreserveBlankLines),
            Setting("--trailing", "Permit trailing commas in arrays",
                nameof(FracturedJsonOptions.AllowTrailingCommas), _defaults.AllowTrailingCommas,
                "and objects from the input"),
            Setting("--prefix <text>", "Prefix every output line with this string",
                nameof(FracturedJsonOptions.PrefixString), _defaults.PrefixString,
                "Non-whitespace text makes",
                "the output invalid JSON."),
        ]);

        WriteGroup(writer, "Help:",
        [
            Item("-?, -h, --help", "Show a short summary and examples", "Also accepts /h and /?"),
            Item("--help-all", "Show every option"),
            Item("--version", "Show version information"),
        ]);

        writer.WriteLine($"Docs: {_docsUrl}");
        writer.WriteLine($"Option details: {_optionsUrl}");
        writer.WriteLine();
        writer.WriteLine(LibraryVersionLine());
    }

    private const string _docsUrl = "https://github.com/j-brooke/FracturedJson/wiki/fracjson-CLI";
    private const string _optionsUrl = "https://github.com/j-brooke/FracturedJson/wiki/Options";

    /// <summary>
    /// Column where description text starts. Wide enough for the longest usage label.
    /// </summary>
    private const int _textColumn = 34;

    /// <summary>
    /// Detail lines (aliases, allowed values, defaults) stay near a typical terminal width.
    /// </summary>
    private const int _maxDetailLength = 46;

    private static readonly FracturedJsonOptions _defaults = new();

    private readonly record struct Entry(string Usage, string[] Text);

    private static Entry Item(string usage, params string[] text)
    {
        return new Entry(usage, text);
    }

    private static Entry Setting(string usage, string summary, string propertyName, object defaultValue,
        params string[] extra)
    {
        var aliasLines = AliasLines(propertyName, defaultValue);
        var text = new string[1 + extra.Length + aliasLines.Length];
        text[0] = summary;
        extra.CopyTo(text, 1);
        aliasLines.CopyTo(text, 1 + extra.Length);
        return new Entry(usage, text);
    }

    private static string[] AliasLines(string propertyName, object defaultValue)
    {
        var combined = $"Alias: --{propertyName}. Default: {FormatDefault(defaultValue)}.";
        if (combined.Length <= _maxDetailLength)
            return [combined];

        return
        [
            $"Alias: --{propertyName}.",
            $"Default: {FormatDefault(defaultValue)}.",
        ];
    }

    private static string FormatDefault(object value)
    {
        if (value is bool boolean)
            return boolean ? "true" : "false";

        if (value is EolStyle.Default)
            return "platform";

        if (value is string text)
            return text.Length == 0 ? "empty" : text;

        return value.ToString() ?? "";
    }

    private static void WriteIntro(TextWriter writer)
    {
        writer.WriteLine("Description:");
        writer.WriteLine($"  {Description}");
        writer.WriteLine();
        writer.WriteLine("Usage:");
        writer.WriteLine("  fracjson [<inputFile>] [options]");
        writer.WriteLine();
        writer.WriteLine("Examples:");
        writer.WriteLine("  fracjson rawFile.json -o formattedFile.json");
        writer.WriteLine("  echo '{\"a\":3,\"b\":false}' | fracjson > out.json");
        writer.WriteLine("  fracjson --minify rawFile.json");
        writer.WriteLine();
        writer.WriteLine("Arguments:");
        writer.WriteLine("  <inputFile>    Input JSON file (reads from stdin if omitted)");
        writer.WriteLine();
    }

    private static void WriteGroup(TextWriter writer, string heading, Entry[] entries, string[]? notes = null)
    {
        writer.WriteLine(heading);
        foreach (var entry in entries)
            WriteEntry(writer, entry);

        if (notes != null)
        {
            writer.WriteLine();
            foreach (var note in notes)
                writer.WriteLine("  " + note);
        }

        writer.WriteLine();
    }

    private static void WriteEntry(TextWriter writer, Entry entry)
    {
        writer.Write("  ");
        writer.Write(entry.Usage);

        var column = 2 + entry.Usage.Length;
        var firstOnSameLine = _textColumn - column >= 2;
        if (firstOnSameLine)
            writer.Write(new string(' ', _textColumn - column));
        else
            writer.WriteLine();

        var hang = new string(' ', _textColumn);
        for (var i = 0; i < entry.Text.Length; i++)
        {
            if (i == 0 && firstOnSameLine)
                writer.WriteLine(entry.Text[i]);
            else
                writer.WriteLine(hang + entry.Text[i]);
        }
    }

    private static string LibraryVersionLine()
    {
        var version = Assembly.GetAssembly(typeof(Formatter))?.GetName().Version?.ToString() ?? "unknown";
        return $"FracturedJson library version: {version}";
    }
}
