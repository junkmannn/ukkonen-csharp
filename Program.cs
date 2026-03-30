using System;
using System.Diagnostics;
using System.Text;
using static Ukkonen.Ukkonen;

namespace Ukkonen;

internal class Program {
    private struct Range {
        public int Begin { get; init; }
        public int End { get; init; }

        public Range(int begin, int end) {
            Begin = begin;
            End = end;
        }
    }

    static void Main(string[] args) {
        var answers = FindStrings(new() { "abc", "cde" }, new() { 1, 5, 20 });
        // var answers = FindStrings(new() { "aab", "aac" }, new() { 3, 8, 23 });

        foreach (var answer in answers) {
            Console.WriteLine(answer);
        }
    }

    private static List<string> FindStrings(List<string> words, List<int> queries)
    {
        var tree = new Ukkonen();

        foreach (var word in words) {
            tree.Append(word);
            tree.Append('$');
        }

        var rootEdge = tree.Navigate();
        var edgesRange = GetEdgesRange(rootEdge, tree.Text);
        var rootEdgeRange = edgesRange[rootEdge];
        var sb = new StringBuilder();
        var ans = new List<string>();

        foreach (var query in queries.Select(q => q - 1)) {
            if (query >= rootEdgeRange.End) {
                ans.Add("INVALID");
            } else {
                BuildString(rootEdge, 0, query, tree.Text, edgesRange, sb);
                ans.Add(sb.ToString());
                sb.Clear();
            }
        }

        return ans;
    }

    private static Dictionary<IReadOnlyEdge, Range> GetEdgesRange(
        IReadOnlyEdge rootEdge, IReadOnlyList<char> text
    ) {
        var equalityComparer = ReferenceEqualityComparer.Instance;
        var edgesRange = new Dictionary<IReadOnlyEdge, Range>(equalityComparer);

        FillEdgesRange(rootEdge, 0, text, edgesRange);

        return edgesRange;
    }

    private static int FillEdgesRange(
        IReadOnlyEdge edge, int begin, IReadOnlyList<char> text,
        Dictionary<IReadOnlyEdge, Range> edgesRange
    ) {
        var count = 0;

        if (edge.Node == null) {
            for (; text[edge.Begin + count] != '$'; ++count);
            edgesRange.Add(edge, new Range(begin, begin + count));
            return count;
        }

        for (; count < edge.Length; ++count) {
            if (text[edge.Begin + count] == '$') {
                edgesRange.Add(edge, new Range(begin, begin + count));
                return count;
            }
        }

        foreach (var kv in edge.Node.Edges.OrderBy(kv => kv.Key)) {
            count += FillEdgesRange(kv.Value, begin + count, text, edgesRange);
        }

        edgesRange.Add(edge, new Range(begin, begin + count));

        return count;
    }

    private static void BuildString(
        IReadOnlyEdge edge, int edgeRangeBegin, int index, IReadOnlyList<char> text,
        Dictionary<IReadOnlyEdge, Range> edgesRange, StringBuilder sb
    ) {
        if (index - edgeRangeBegin < edge.Length) {
            for (var i = 0; i <= index - edgeRangeBegin; ++i) {
                sb.Append(text[edge.Begin + i]);
            }

            return;
        }

        for (var i = 0; i < edge.Length; ++i) {
            sb.Append(text[edge.Begin + i]);
        }

        (edge, var range) = edge.Node.Edges
            .Select(kv => (Edge: kv.Value, Range: edgesRange[kv.Value]))
            .Single(p => p.Range.Begin <= index && index < p.Range.End);

        BuildString(edge, range.Begin, index, text, edgesRange, sb);
    }
}