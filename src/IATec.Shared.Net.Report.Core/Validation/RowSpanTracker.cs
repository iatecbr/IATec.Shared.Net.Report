namespace IATec.Shared.Net.Report.Core.Validation;

/// <summary>
/// Tracks which columns of the current row are still covered by a RowSpan that
/// started in an earlier row, so the next cell is placed in the correct
/// (1-based) column. Column indices are 1-based to match QuestPDF.
/// Shared by the table layout validator (Core) and the QuestPDF table renderer so both place cells
/// with exactly the same algorithm. Custom renderers should use it to place cells identically.
/// </summary>
/// <param name="columnCount">Number of columns of the table.</param>
public sealed class RowSpanTracker(int columnCount)
{
    // remaining[c] = how many rows column (c+1) stays covered, including the
    // row currently being processed before AdvanceRow is called.
    private readonly int[] _remaining = new int[columnCount];

    /// <summary>
    /// Returns whether any column is still covered by a RowSpan started in an
    /// earlier row. Call this at the start of a row, before placing cells: a
    /// <see langword="true"/> result means the current row is a continuation of
    /// a span group rather than the row that started it.
    /// </summary>
    public bool HasActiveReservations()
    {
        foreach (var remaining in _remaining)
        {
            if (remaining > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns the first free column at or after <paramref name="from"/> (1-based).</summary>
    public int NextFreeColumn(int from)
    {
        var column = from;
        while (column <= _remaining.Length && _remaining[column - 1] > 0)
        {
            column++;
        }

        return column;
    }

    /// <summary>Returns whether every column in the requested range is free.</summary>
    public bool IsRangeFree(int startColumn, int columnSpan)
    {
        // Compare against the remaining columns instead of computing startColumn + columnSpan,
        // which overflows for untrusted spans such as int.MaxValue and would wrongly report
        // the range as free.
        if (startColumn < 1 || columnSpan < 1 || columnSpan > _remaining.Length - startColumn + 1)
        {
            return false;
        }

        for (var column = startColumn; column < startColumn + columnSpan; column++)
        {
            if (_remaining[column - 1] > 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reserves a consecutive column range for the requested number of rows.</summary>
    public void Reserve(int startColumn, int columnSpan, int rows)
    {
        for (var column = startColumn; column < startColumn + columnSpan && column <= _remaining.Length; column++)
        {
            _remaining[column - 1] = Math.Max(_remaining[column - 1], rows);
        }
    }

    /// <summary>Decrements every active reservation at the end of a row.</summary>
    public void AdvanceRow()
    {
        for (var index = 0; index < _remaining.Length; index++)
        {
            if (_remaining[index] > 0)
            {
                _remaining[index]--;
            }
        }
    }
}
