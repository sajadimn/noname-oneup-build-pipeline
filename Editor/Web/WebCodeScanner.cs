using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public static class WebCodeScanner
{
    private static readonly (Regex pattern, string text)[] Patterns =
    {
        (new Regex(@"\bTask\s*\.\s*Delay\s*\("), "Task.Delay never finishes on the web. Use a coroutine."),
        (new Regex(@"\bTask\s*\.\s*Run\s*\("), "Task.Run never runs on the web: it has no threads."),
        (new Regex(@"\bThread\s*\.\s*Sleep\s*\("), "Thread.Sleep freezes the page. Use a coroutine."),
        (new Regex(@"\bnew\s+(System\.Threading\.)?Thread\s*\("), "Threads do not work on the web."),
        (new Regex(@"\.\s*WaitForCompletion\s*\("), "WaitForCompletion does not work on the web. Load asynchronously.")
    };

    private static readonly Regex Text = new Regex("@\"(\"\"|[^\"])*\"|\"(\\\\.|[^\"\\\\])*\"|'(\\\\.|[^'\\\\])+'");
    private static readonly Regex Directive = new Regex(@"^\s*#\s*(if|elif|else|endif)\b(.*)$");
    private static readonly Regex Token = new Regex(@"\|\||&&|==|!=|[!()]|\w+");

    public static List<WebCodeProblem> Find(IReadOnlyList<string> lines, ICollection<string> defines)
    {
        List<WebCodeProblem> problems = new List<WebCodeProblem>();
        Stack<(bool outer, bool wasTrue, bool isTrue)> blocks = new Stack<(bool, bool, bool)>();
        bool isComment = false;
        for (int i = 0; i < lines.Count; i++)
        {
            Match directive = isComment ? Match.Empty : Directive.Match(lines[i]);
            if (directive.Success)
            {
                Enter(blocks, directive.Groups[1].Value, directive.Groups[2].Value, defines);
                continue;
            }

            if (blocks.Count > 0 && !(blocks.Peek().outer && blocks.Peek().isTrue))
                continue;

            string code = RemoveComments(Text.Replace(lines[i], "\"\""), ref isComment);
            foreach ((Regex pattern, string text) in Patterns)
            {
                if (pattern.IsMatch(code))
                    problems.Add(new WebCodeProblem(i + 1, text));
            }
        }

        return problems;
    }

    public static bool IsTrue(string condition, ICollection<string> defines)
    {
        int comment = condition.IndexOf("//", System.StringComparison.Ordinal);
        string text = comment < 0 ? condition : condition.Substring(0, comment);
        Queue<string> tokens = new Queue<string>(Token.Matches(text).Cast<Match>().Select(x => x.Value));
        return ReadOr(tokens, defines);
    }

    private static void Enter(Stack<(bool outer, bool wasTrue, bool isTrue)> blocks, string word, string condition, ICollection<string> defines)
    {
        if (word == "if")
        {
            bool outer = blocks.Count == 0 || (blocks.Peek().outer && blocks.Peek().isTrue);
            bool isTrue = IsTrue(condition, defines);
            blocks.Push((outer, isTrue, isTrue));
            return;
        }

        if (blocks.Count == 0)
            return;

        (bool outer, bool wasTrue, bool isTrue) block = blocks.Pop();
        if (word == "endif")
            return;

        bool now = !block.wasTrue && (word == "else" || IsTrue(condition, defines));
        blocks.Push((block.outer, block.wasTrue || now, now));
    }

    private static string RemoveComments(string line, ref bool isComment)
    {
        string code = "";
        int position = 0;
        while (position < line.Length)
        {
            if (isComment)
            {
                int end = line.IndexOf("*/", position, System.StringComparison.Ordinal);
                if (end < 0)
                    return code;

                isComment = false;
                position = end + 2;
                continue;
            }

            int lineComment = line.IndexOf("//", position, System.StringComparison.Ordinal);
            int blockComment = line.IndexOf("/*", position, System.StringComparison.Ordinal);
            if (lineComment >= 0 && (blockComment < 0 || lineComment < blockComment))
                return code + line.Substring(position, lineComment - position);
            if (blockComment < 0)
                return code + line.Substring(position);

            code += line.Substring(position, blockComment - position);
            isComment = true;
            position = blockComment + 2;
        }

        return code;
    }

    private static bool ReadOr(Queue<string> tokens, ICollection<string> defines)
    {
        bool value = ReadAnd(tokens, defines);
        while (Take(tokens, "||"))
            value = ReadAnd(tokens, defines) || value;
        return value;
    }

    private static bool ReadAnd(Queue<string> tokens, ICollection<string> defines)
    {
        bool value = ReadEqual(tokens, defines);
        while (Take(tokens, "&&"))
            value = ReadEqual(tokens, defines) && value;
        return value;
    }

    private static bool ReadEqual(Queue<string> tokens, ICollection<string> defines)
    {
        bool value = ReadValue(tokens, defines);
        while (true)
        {
            if (Take(tokens, "=="))
                value = value == ReadValue(tokens, defines);
            else if (Take(tokens, "!="))
                value = value != ReadValue(tokens, defines);
            else
                return value;
        }
    }

    private static bool ReadValue(Queue<string> tokens, ICollection<string> defines)
    {
        if (tokens.Count == 0)
            return false;

        string token = tokens.Dequeue();
        if (token == "!")
            return !ReadValue(tokens, defines);
        if (token != "(")
            return token == "true" || defines.Contains(token);

        bool value = ReadOr(tokens, defines);
        Take(tokens, ")");
        return value;
    }

    private static bool Take(Queue<string> tokens, string token)
    {
        if (tokens.Count == 0 || tokens.Peek() != token)
            return false;

        tokens.Dequeue();
        return true;
    }
}
