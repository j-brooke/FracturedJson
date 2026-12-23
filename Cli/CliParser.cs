using System.CommandLine;
using System.CommandLine.Help;
using System.Security;
using System.Text.Json;
using FracturedJson;

namespace Cli;

/// <summary>
/// Class responsible for parsing commandline options and loading config files.  Also handles help and version switches.
/// </summary>
public static class CliParser
{
    public static CliSettings Parse(string[] args)
    {
        var parseResult = _rootCommand.Parse(args);

        // Write errors to StdErr if there are any, and then exit.
        if (parseResult.Errors.Count > 0)
        {
            foreach (var errorMsg in parseResult.Errors)
                Console.Error.WriteLine(errorMsg);
            return new CliSettings() { ImmediateExitReturnCode = CliReturn.UsageError };
        }

        // --help is a short screen. --help-all lists every option. Property-name aliases still
        // parse; they are printed only on the full screen. Bool options always produce a result
        // because they have a default, so Implicit distinguishes "typed by the user".
        var helpAllResult = parseResult.GetResult(_helpAllOpt);
        if (helpAllResult is { Implicit: false })
        {
            CliHelp.WriteFull(Console.Out);
            return new CliSettings() { ImmediateExitReturnCode = CliReturn.Success };
        }

        var helpOpt = (HelpOption?)_rootCommand.Options.FirstOrDefault(opt => opt is HelpOption);
        var hasHelp = helpOpt != null && parseResult.GetResult(helpOpt) != null;
        if (hasHelp)
        {
            CliHelp.WriteShort(Console.Out);
            return new CliSettings() { ImmediateExitReturnCode = CliReturn.Success };
        }

        var versionOpt = (VersionOption?)_rootCommand.Options.FirstOrDefault(opt => opt is VersionOption);
        var hasVersion = versionOpt != null && parseResult.GetResult(versionOpt) != null;
        if (hasVersion)
        {
            parseResult.Invoke();
            return new CliSettings() { ImmediateExitReturnCode = CliReturn.Success };
        }

        // Figure out the starting FracturedJsonOptions from config files, if any.  If a config file wasn't
        // explicitly given, we start searching from either the input file's location or the current working dir.
        var inputFile = parseResult.GetValue(_inFileArg);
        var fjOpts = GetFjOptionsDefaults(
            parseResult.GetRequiredValue(_noConfigFlagOpt),
            parseResult.GetValue(_configFileOpt),
            inputFile);

        // Override whatever settings were in the config file (or defaults) with the commandline switch values.
        ApplyFjOptsFromCommandline(fjOpts, parseResult);

        var settings = new CliSettings()
        {
            InputFile = inputFile,
            OutputFile = parseResult.GetValue(_outputFileOpt),
            Minify = parseResult.GetValue(_minifyOpt),
            EastAsianWideChars = parseResult.GetValue(_wideCharOpt),
            WritePerformanceInfo = parseResult.GetValue(_timeOpt),
            FjOptions = fjOpts,
        };

        return settings;
    }

    /// <summary>
    /// Expected names for a default config file.
    /// </summary>
    private static readonly string[] _implicitConfigFileNames =
    [
        ".fracturedjson",
        ".fracturedjson.jsonc",
        ".fracturedjson.json"
    ];


    /// <summary>
    /// Load settings from a config file or return defaults.
    /// </summary>
    private static FracturedJsonOptions GetFjOptionsDefaults(bool noConfigFlag, FileInfo? explicitConfigFile,
        FileInfo? inputFile)
    {
        if (noConfigFlag)
            return new FracturedJsonOptions();

        if (explicitConfigFile != null)
            return ReadConfigFile(explicitConfigFile) ?? new FracturedJsonOptions();

        return ScanForImplicitConfigFile(inputFile) ?? new FracturedJsonOptions();
    }

    /// <summary>
    /// Reads FracturedJsonOptions from the specified file.
    /// </summary>
    private static FracturedJsonOptions? ReadConfigFile(FileInfo file)
    {
        // Use AoT JSON deserialization info instead of reflection to appease make things easier for
        // MSBuild's trim option.
        var fileContent = File.ReadAllText(file.FullName);
        var fjOpts = JsonSerializer.Deserialize(fileContent,
            FjOptsSerializationContext.Default.FracturedJsonOptions);
        return fjOpts;
    }

    /// <summary>
    /// Looks for a config file in the starting file's directory, if any, or the current working directory.
    /// If not found there, that directory's parent is checked, etc., up to the file system root.
    /// </summary>
    private static FracturedJsonOptions? ScanForImplicitConfigFile(FileInfo? startingFileLoc)
    {
        var directory = (startingFileLoc != null)
            ? startingFileLoc.Directory
            : new DirectoryInfo(Directory.GetCurrentDirectory());

        while (directory != null && directory.Exists)
        {
            try
            {
                foreach (var fileName in _implicitConfigFileNames)
                {
                    var potentialConfigFile = new FileInfo(Path.Combine(directory.FullName, fileName));
                    if (potentialConfigFile.Exists)
                        return ReadConfigFile(potentialConfigFile)!;
                }
            }
            catch (Exception e) when (e is UnauthorizedAccessException or SecurityException)
            {
                // Do nothing - silently skip this directory if the user doesn't have access.  They might
                // still have access in the parent directory, though.
            }

            directory = directory.Parent;
        }

        return null;
    }

    /// <summary>
    /// Overwrite the given FracturedJsonOptions with values from the commandline.
    /// </summary>
    private static void ApplyFjOptsFromCommandline(FracturedJsonOptions fjOpts, ParseResult parseResult)
    {
        fjOpts.JsonEolStyle = parseResult.GetValue(_jsonEolStyleOpt) ?? fjOpts.JsonEolStyle;
        fjOpts.MaxTotalLineLength = parseResult.GetValue(_maxTotalLineLengthOpt) ?? fjOpts.MaxTotalLineLength;
        fjOpts.MaxInlineComplexity = parseResult.GetValue(_maxInlineComplexityOpt) ?? fjOpts.MaxInlineComplexity;
        fjOpts.MaxCompactArrayComplexity =
            parseResult.GetValue(_maxCompactArrayComplexityOpt) ?? fjOpts.MaxCompactArrayComplexity;
        fjOpts.MaxTableRowComplexity = parseResult.GetValue(_maxTableRowComplexityOpt) ?? fjOpts.MaxTableRowComplexity;
        fjOpts.MaxPropNamePadding = parseResult.GetValue(_maxPropNamePaddingOpt) ?? fjOpts.MaxPropNamePadding;
        fjOpts.ColonBeforePropNamePadding =
            parseResult.GetValue(_colonBeforePropNamePaddingOpt) ?? fjOpts.ColonBeforePropNamePadding;
        fjOpts.TableCommaPlacement = (TableCommaPlacement?)parseResult.GetValue(_tableCommaPlacementOpt) ??
                                     fjOpts.TableCommaPlacement;
        fjOpts.AllowTableSegments = parseResult.GetValue(_allowTableSegments) ?? fjOpts.AllowTableSegments;
        fjOpts.SplitTableSegmentsAtBlankLines = parseResult.GetValue(_splitTableSegmentsAtBlankLines) ??
                                                fjOpts.SplitTableSegmentsAtBlankLines;
        fjOpts.SplitTableSegmentsAtComments = parseResult.GetValue(_splitTableSegmentsAtComments) ??
                                              fjOpts.SplitTableSegmentsAtComments;
        fjOpts.MinCompactArrayRowItems =
            parseResult.GetValue(_minCompactArrayRowItemsOpt) ?? fjOpts.MinCompactArrayRowItems;
        fjOpts.AlwaysExpandDepth = parseResult.GetValue(_alwaysExpandDepthOpt) ?? fjOpts.AlwaysExpandDepth;
        fjOpts.NestedBracketPadding = parseResult.GetValue(_nestedBracketPaddingOpt) ?? fjOpts.NestedBracketPadding;
        fjOpts.SimpleBracketPadding = parseResult.GetValue(_simpleBracketPaddingOpt) ?? fjOpts.SimpleBracketPadding;
        fjOpts.CollapseOpeningBrackets =
            parseResult.GetValue(_collapseOpeningBrackets) ?? fjOpts.CollapseOpeningBrackets;
        fjOpts.CollapseClosingBrackets =
            parseResult.GetValue(_collapseClosingBrackets) ?? fjOpts.CollapseClosingBrackets;
        fjOpts.ColonPadding = parseResult.GetValue(_colonPaddingOpt) ?? fjOpts.ColonPadding;
        fjOpts.CommaPadding = parseResult.GetValue(_commaPaddingOpt) ?? fjOpts.CommaPadding;
        fjOpts.CommentPadding = parseResult.GetValue(_commentPaddingOpt) ?? fjOpts.CommentPadding;
        fjOpts.NumberListAlignment = (NumberListAlignment?)parseResult.GetValue(_numberListAlignmentOpt) ??
                                     fjOpts.NumberListAlignment;
        fjOpts.IndentSpaces = parseResult.GetValue(_indentSpacesOpt) ?? fjOpts.IndentSpaces;
        fjOpts.UseTabToIndent = parseResult.GetValue(_useTabToIndentOpt) ?? fjOpts.UseTabToIndent;
        fjOpts.PrefixString = parseResult.GetValue(_prefixStringOpt) ?? fjOpts.PrefixString;
        fjOpts.CommentPolicy = (CommentPolicy?)parseResult.GetValue(_commentPolicyOpt) ?? fjOpts.CommentPolicy;
        fjOpts.PreserveBlankLines = parseResult.GetValue(_preserveBlankLinesOpt) ?? fjOpts.PreserveBlankLines;
        fjOpts.AllowTrailingCommas = parseResult.GetValue(_allowTrailingCommasOpt) ?? fjOpts.AllowTrailingCommas;
    }

    // Option Declarations region: defines all commandline switches and their behavior.

    #region OptionsDeclarations

    private static readonly Argument<FileInfo> _inFileArg = MakeInFileArg();

    private static Argument<FileInfo> MakeInFileArg()
    {
        return new Argument<FileInfo>("inputFile")
            {
                Arity = ArgumentArity.ZeroOrOne,
                Description = "Input JSON file (reads from stdin if omitted)",
            }
            .AcceptExistingOnly();
    }

    private static readonly Option<FileInfo> _configFileOpt = MakeConfigFileOpt();

    private static Option<FileInfo> MakeConfigFileOpt()
    {
        return new Option<FileInfo>("--config")
            {
                Arity = ArgumentArity.ZeroOrOne,
                Description = "File containing FracturedJsonOptions",
            }
            .AcceptExistingOnly();
    }

    private static readonly Option<bool> _noConfigFlagOpt = new("--no-config")
    {
        Description = "Ignore any config file; use only CLI / defaults",
        Arity = ArgumentArity.ZeroOrOne,
        DefaultValueFactory = (_ => false),
    };

    private static readonly Option<FileInfo> _outputFileOpt = new("--output-file", "-o")
    {
        Description = "Write output to this file (overwrites if exists)",
        Arity = ArgumentArity.ZeroOrOne,
    };

    private static readonly Option<bool> _minifyOpt = new("--minify")
        { Description = "Output compact/minified JSON (overrides most formatting)", };

    private static readonly Option<bool> _timeOpt = new("--time")
        { Description = "Write elapsed formatting time to stdout", };

    private static readonly Option<bool> _wideCharOpt = new("--wide")
        { Description = "Adjust display width for East Asian (CJK) wide characters" };

    private static readonly Option<bool> _helpAllOpt = new("--help-all")
    {
        Description = "Show every option",
        Arity = ArgumentArity.Zero,
    };


    private static readonly Option<EolStyle?> _jsonEolStyleOpt = new("--eol", "--JsonEolStyle")
        { Description = "Line ending style", };

    private static readonly Option<int?> _maxTotalLineLengthOpt = new("--length", "--MaxTotalLineLength", "-l")
        { Description = "Max characters per line (incl. indent)", };

    private static readonly Option<int?> _maxInlineComplexityOpt = new("--inline", "--MaxInlineComplexity", "-i")
        { Description = "Max nesting depth allowed inline on one line", };

    private static readonly Option<int?> _maxCompactArrayComplexityOpt =
        new("--array", "--MaxCompactArrayComplexity", "-a")
            { Description = "Max nesting for compact arrays (multiple items/row)", };

    private static readonly Option<int?> _maxTableRowComplexityOpt = new("--table", "--MaxTableRowComplexity", "-t")
        { Description = "Max nesting for table-style formatting", };

    private static readonly Option<int?> _maxPropNamePaddingOpt = new("--prop-padding", "--MaxPropNamePadding")
        { Description = "Max number of spaces to line up property values", };

    private static readonly Option<bool?> _colonBeforePropNamePaddingOpt =
        new("--colon-before", "--ColonBeforePropNamePadding")
            { Description = "Place colon before (instead of after) property-name padding", };

    private static readonly Option<TableCommaPlacementCli?> _tableCommaPlacementOpt = new(
            "--table-comma", "--TableCommaPlacement")
        { Description = "Comma position in table rows", };

    private static readonly Option<bool?> _allowTableSegments = new("--table-segments", "--AllowTableSegments")
        { Description = "Sections of containers can be table-formatted independently" };

    private static readonly Option<bool?> _splitTableSegmentsAtBlankLines = new("--split-blank",
            "--SplitTableSegmentsAtBlankLines")
        { Description = "Blank lines force separate table formatting" };

    private static readonly Option<bool?> _splitTableSegmentsAtComments = new("--split-comment",
            "--SplitTableSegmentsAtComments")
        { Description = "Standalone comments force separate table formatting" };

    private static readonly Option<int?> _minCompactArrayRowItemsOpt =
        new("--min-array-items", "--MinCompactArrayRowItems")
            { Description = "Minimum items per row for compact arrays", };

    private static readonly Option<int?> _alwaysExpandDepthOpt = new("--always-expand", "--AlwaysExpandDepth")
        { Description = "Force expansion from root down to this depth (-1=no force)", };

    private static readonly Option<bool?> _nestedBracketPaddingOpt = new("--nested-pad", "--NestedBracketPadding")
        { Description = "Space inside []/{} for complex (nested) containers", };

    private static readonly Option<bool?> _simpleBracketPaddingOpt = new("--simple-pad", "--SimpleBracketPadding")
        { Description = "Space inside []/{} for simple (primitive-only) containers", };

    private static readonly Option<bool?> _collapseOpeningBrackets = new("--collapse-open", "--CollapseOpeningBrackets")
        { Description = "Opening brackets don't require their own lines" };

    private static readonly Option<bool?> _collapseClosingBrackets = new("--collapse-close", "--CollapseClosingBrackets")
        { Description = "Closing brackets don't require their own lines" };

    private static readonly Option<bool?> _colonPaddingOpt = new("--colon-pad", "--ColonPadding")
        { Description = "Space after colon", };

    private static readonly Option<bool?> _commaPaddingOpt = new("--comma-pad", "--CommaPadding")
        { Description = "Space after comma", };

    private static readonly Option<bool?> _commentPaddingOpt = new("--comment-pad", "--CommentPadding")
        { Description = "Space between comment and value", };

    private static readonly Option<NumberListAlignmentCli?> _numberListAlignmentOpt =
        new("--number-align", "--NumberListAlignment")
            { Description = "Number column alignment", };

    private static readonly Option<int?> _indentSpacesOpt = new("--indent", "--IndentSpaces")
        { Description = "Spaces per indent level", };

    private static readonly Option<bool?> _useTabToIndentOpt = new("--tabs", "--UseTabToIndent")
        { Description = "Use tabs instead of spaces for indent", };

    private static readonly Option<string?> _prefixStringOpt = new("--prefix", "--PrefixString")
        { Description = "Prefix every output line with this string", };

    private static readonly Option<CommentPolicyCli?> _commentPolicyOpt = new("--comments", "--CommentPolicy", "-c")
        { Description = "How to handle // or /* */ comments", };

    private static readonly Option<bool?> _preserveBlankLinesOpt = new("--blanks", "--PreserveBlankLines")
        { Description = "Keep blank lines from input", };

    private static readonly Option<bool?> _allowTrailingCommasOpt = new("--trailing", "--AllowTrailingCommas")
        { Description = "Permit trailing commas in arrays/objects from input", };

    private static readonly RootCommand _rootCommand =
        new(CliHelp.Description)
        {
            _inFileArg,
            _configFileOpt,
            _noConfigFlagOpt,
            _outputFileOpt,
            _minifyOpt,
            _timeOpt,
            _wideCharOpt,

            _jsonEolStyleOpt,
            _maxTotalLineLengthOpt,
            _maxInlineComplexityOpt,
            _maxCompactArrayComplexityOpt,
            _maxTableRowComplexityOpt,
            _maxPropNamePaddingOpt,
            _colonBeforePropNamePaddingOpt,
            _tableCommaPlacementOpt,
            _allowTableSegments,
            _splitTableSegmentsAtBlankLines,
            _splitTableSegmentsAtComments,
            _minCompactArrayRowItemsOpt,
            _alwaysExpandDepthOpt,
            _nestedBracketPaddingOpt,
            _simpleBracketPaddingOpt,
            _collapseOpeningBrackets,
            _collapseClosingBrackets,
            _colonPaddingOpt,
            _commaPaddingOpt,
            _commentPaddingOpt,
            _numberListAlignmentOpt,
            _indentSpacesOpt,
            _useTabToIndentOpt,
            _prefixStringOpt,
            _commentPolicyOpt,
            _preserveBlankLinesOpt,
            _allowTrailingCommasOpt,
            _helpAllOpt,
        };
    #endregion
}
