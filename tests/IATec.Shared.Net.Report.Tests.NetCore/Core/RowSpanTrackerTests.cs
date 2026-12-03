namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using IATec.Shared.Net.Report.Core.Validation;

public sealed class RowSpanTrackerTests
{
    [Fact]
    public void RowSpanShouldReserveEveryRowBelowTheStartingRow()
    {
        var tracker = new RowSpanTracker(4);

        // A RowSpan of 3 covers the starting row and the next two rows. The
        // renderer calls AdvanceRow after processing the starting row.
        tracker.Reserve(startColumn: 1, columnSpan: 1, rows: 3);
        tracker.AdvanceRow();
        Assert.Equal(2, tracker.NextFreeColumn(1));

        tracker.AdvanceRow();
        Assert.Equal(2, tracker.NextFreeColumn(1));

        tracker.AdvanceRow();
        Assert.Equal(1, tracker.NextFreeColumn(1));
    }

    [Fact]
    public void ReservedRangeShouldRejectOverlappingColumnSpan()
    {
        var tracker = new RowSpanTracker(4);
        tracker.Reserve(startColumn: 2, columnSpan: 1, rows: 2);

        Assert.False(tracker.IsRangeFree(startColumn: 1, columnSpan: 2));
        Assert.True(tracker.IsRangeFree(startColumn: 3, columnSpan: 2));
    }

    [Fact]
    public void RangeArithmeticBeyondIntRangeShouldBeRejected()
    {
        var tracker = new RowSpanTracker(4);

        // startColumn + columnSpan would overflow and wrongly report the range as free.
        Assert.False(tracker.IsRangeFree(startColumn: 2, columnSpan: int.MaxValue));
        Assert.False(tracker.IsRangeFree(startColumn: int.MaxValue, columnSpan: 1));
        Assert.False(tracker.IsRangeFree(startColumn: int.MaxValue, columnSpan: int.MaxValue));
    }

    [Fact]
    public void HasActiveReservationsReflectsRowSpanCarryOver()
    {
        var tracker = new RowSpanTracker(3);

        // No span yet: the starting row of a group has nothing carried over.
        Assert.False(tracker.HasActiveReservations());

        // A RowSpan of 2 started on this row; after advancing, the next row is
        // a continuation and must report an active reservation.
        tracker.Reserve(startColumn: 1, columnSpan: 1, rows: 2);
        tracker.AdvanceRow();
        Assert.True(tracker.HasActiveReservations());

        // Once the span is over, the following row starts a fresh group again.
        tracker.AdvanceRow();
        Assert.False(tracker.HasActiveReservations());
    }
}
