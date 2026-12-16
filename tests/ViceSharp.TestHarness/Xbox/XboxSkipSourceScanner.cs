namespace ViceSharp.TestHarness.Xbox;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
/// <summary>TEST-TESTGATE-009: shared, unattributed in-memory scanner for unit controls and real repository inspection.</summary>
/// <remarks>2026-12-13: One physical scanner implementation retains every original pattern, timeout, branch and literal control. Host integration uses the existing Harness friend boundary.</remarks>
internal static class XboxSkipSourceScanner
{

    /// <summary>
    /// The environment-gated skip constructs banned inside the Category=Xbox scope.
    /// Each is matched against the comment/literal-stripped source so only real code
    /// usages count. <c>[ViceFact</c>/<c>[ViceTheory</c> catch the attribute with or
    /// without a trailing <c>Attribute</c>/argument list; <c>Assert.Skip</c> (no
    /// trailing boundary) catches <c>Assert.Skip</c>, <c>Assert.SkipUnless</c>, and
    /// <c>Assert.SkipWhen</c>, while the required <c>Assert.</c> prefix keeps benign
    /// LINQ <c>.Skip(</c> calls from matching.
    /// </summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002 (existing criteria: ac-01). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "BannedSkipConstructs: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly (Regex Pattern, string Name)[] BannedSkipConstructs =
    {
        (new Regex(@"\[\s*ViceFact", RegexOptions.Compiled), "[ViceFact] (native-gated skip)"),
        (new Regex(@"\[\s*ViceTheory", RegexOptions.Compiled), "[ViceTheory] (native-gated skip)"),
        (new Regex(@"\bAssert\s*\.\s*Skip", RegexOptions.Compiled), "Assert.Skip / Assert.SkipUnless / Assert.SkipWhen"),
    };


    internal static IReadOnlyList<string> ScanText(string source)
    {
        var code = StripCommentsAndLiterals(source);
        var hits = new List<string>();
        foreach (var (pattern, name) in BannedSkipConstructs)
        {
            if (pattern.IsMatch(code))
                hits.Add(name);
        }

        return hits;
    }


    /// <summary>
    /// Blanks out line/block comments and string/char/verbatim/raw/interpolated
    /// literals so pattern matching sees only real code tokens. Interpolated-string
    /// bodies are treated as opaque (a banned token inside an interpolation hole would
    /// be hidden - an accepted, documented limitation; no such case exists in the
    /// Category=Xbox scope). Mirrors the audited stripper in <see cref="XboxAotLinkTests"/>.
    /// </summary>
    private static string StripCommentsAndLiterals(string src)
    {
        var sb = new StringBuilder(src.Length);
        var i = 0;
        var n = src.Length;

        while (i < n)
        {
            var c = src[i];

            // Line comment: // ... EOL (also covers /// xml-doc).
            if (c == '/' && i + 1 < n && src[i + 1] == '/')
            {
                i += 2;
                while (i < n && src[i] != '\n')
                    i++;
                continue;
            }

            // Block comment: /* ... */
            if (c == '/' && i + 1 < n && src[i + 1] == '*')
            {
                ConsumeOriginalBlockComment(src, ref i, n, sb);
                continue;
            }

            // Raw string literal: """ ... """ (opening run of >= 3 quotes).
            if (c == '"' && i + 2 < n && src[i + 1] == '"' && src[i + 2] == '"')
            {
                ConsumeRawLiteral(src, ref i, n, sb);
                continue;
            }

            // Verbatim / verbatim-interpolated string: @"..."  $@"..."  @$"..." (with "" escapes).
            if (TryConsumeVerbatimString(src, ref i, n))
            {
                sb.Append(' ');
                continue;
            }

            // Regular / interpolated string: "..." and $"..." (with \ escapes).
            if (c == '"')
            {
                ConsumeOriginalQuotedString(src, ref i, n, sb);
                continue;
            }

            // Char literal: '...'
            if (c == '\'')
            {
                ConsumeOriginalCharLiteral(src, ref i, n, sb);
                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }


    /// <summary>
    /// If a verbatim string starts at <paramref name="i"/> (@"...", $@"...", @$"..."),
    /// advances <paramref name="i"/> past its closing quote and returns true.
    /// </summary>
    private static bool TryConsumeVerbatimString(string src, ref int i, int n)
    {
        var start = i;
        var c = src[i];

        int quote;
        if (c == '@' && i + 1 < n && src[i + 1] == '"')
            quote = i + 1;
        else if (c == '@' && i + 2 < n && src[i + 1] == '$' && src[i + 2] == '"')
            quote = i + 2;
        else if (c == '$' && i + 2 < n && src[i + 1] == '@' && src[i + 2] == '"')
            quote = i + 2;
        else
            return false;

        var j = quote + 1;
        while (j < n)
        {
            if (src[j] == '"')
            {
                if (j + 1 < n && src[j + 1] == '"')
                {
                    j += 2; // "" escape
                    continue;
                }

                j++; // closing quote
                break;
            }

            j++;
        }

        i = j;
        return i > start;
    }


    /// <summary>Consumes the same raw-string quote runs and closing delimiter before the original loop continues.</summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="src">Original src value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="sb">Original sb value, reference or alias supplied at the unchanged execution point.</param>
    private static void ConsumeRawLiteral(string src, ref int i, int n, StringBuilder sb)
    {
        var open = 0;
        while (i < n && src[i] == '"')
        {
            open++;
            i++;
        }

        while (i < n)
        {
            if (src[i] == '"')
            {
                var run = 0;
                while (i < n && src[i] == '"')
                {
                    run++;
                    i++;
                }

                if (run >= open)
                    break;
            }
            else
            {
                i++;
            }
        }

        sb.Append(' ');
    }


    /// <summary>Consumes the original escaped regular string characters before the unchanged outer continue.</summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="src">Original src value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="sb">Original sb value, reference or alias supplied at the unchanged execution point.</param>
    private static void ConsumeOriginalQuotedString(string src, ref int i, int n, StringBuilder sb)
    {
        i++;
        while (i < n)
        {
            if (src[i] == '\\')
            {
                i += 2;
                continue;
            }

            if (src[i] == '"')
            {
                i++;
                break;
            }

            i++;
        }

        sb.Append(' ');
    }


    /// <summary>Consumes the original escaped character literal before the unchanged outer continue.</summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="src">Original src value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="sb">Original sb value, reference or alias supplied at the unchanged execution point.</param>
    private static void ConsumeOriginalCharLiteral(string src, ref int i, int n, StringBuilder sb)
    {
        i++;
        while (i < n)
        {
            if (src[i] == '\\')
            {
                i += 2;
                continue;
            }

            if (src[i] == '\'')
            {
                i++;
                break;
            }

            i++;
        }

        sb.Append(' ');
    }


    /// <summary>Consumes the identical block-comment terminator and appends the original separator before outer-loop continuation.</summary>
    /// <remarks>2026-12-12: FR-TESTGATE-002/ac-01. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="src">Original src value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="sb">Original sb value, reference or alias supplied at the unchanged execution point.</param>
    private static void ConsumeOriginalBlockComment(string src, ref int i, int n, StringBuilder sb)
    {
        i += 2;
        while (i + 1 < n && !(src[i] == '*' && src[i + 1] == '/'))
            i++;
        i += 2;
        sb.Append(' ');
    }

}
