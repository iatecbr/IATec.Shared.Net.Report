namespace IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Abstractions.Models;
/// <summary>Depth-first traversal of a logical block tree.</summary>
internal static class ReportBlockWalker
{
    public static IEnumerable<ReportBlock> Enumerate(IEnumerable<ReportBlock> blocks)
    {
        foreach (var block in blocks)
        {
            yield return block;
            if (block is StackBlock stack)
            {
                foreach (var child in Enumerate(stack.Children))
                {
                    yield return child;
                }
            }
        }
    }
}
