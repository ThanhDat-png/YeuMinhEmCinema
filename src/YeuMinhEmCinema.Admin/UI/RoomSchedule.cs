namespace YeuMinhEmCinema.Admin;

internal sealed record RoomBooking(int Id, DateTime Start, DateTime Ready);
/// <summary>Khoảng chiếm phòng là [bắt đầu, kết thúc dọn phòng).</summary>
internal static class RoomSchedule
{
    /// <summary>
    /// Kiểm tra hai khoảng chiếm phòng giao nhau bằng so sánh nghiêm ngặt; hai khoảng chỉ chạm đầu, cuối được xem là không trùng.
    /// </summary>
    /// <param name="start">Thời điểm bắt đầu khoảng chiếm phòng mới hoặc mốc bắt đầu tìm giờ trống.</param>
    /// <param name="ready">Thời điểm kết thúc chiếm phòng mới, đã gồm thời gian dọn.</param>
    /// <param name="booking">Khoảng chiếm phòng của một suất đã có.</param>
    /// <returns>True khi khoảng mới giao với khoảng của suất đã có.</returns>
    internal static bool Overlaps(DateTime start, DateTime ready, RoomBooking booking)
    {
        return start < booking.Ready && booking.Start < ready;
    }

    /// <summary>
    /// Làm tròn thời điểm lên phút kế tiếp khi còn phần giây hoặc tick, phục vụ gợi ý giờ trống.
    /// </summary>
    /// <param name="value">Thời điểm cần làm tròn lên phút.</param>
    /// <returns>Thời điểm tròn phút không sớm hơn đầu vào.</returns>
    private static DateTime RoundUpMinute(DateTime value)
    {
        var remainder = value.Ticks % TimeSpan.TicksPerMinute;

        return remainder == 0 ? value : value.AddTicks(TimeSpan.TicksPerMinute - remainder);
    }

    /// <summary>
    /// Duyệt các suất theo giờ bắt đầu để tìm khoảng đủ dài từ thời điểm yêu cầu; đẩy giờ bắt đầu tới lúc phòng sẵn sàng nếu bị chiếm.
    /// </summary>
    /// <param name="bookings">Các khoảng phòng đã bị chiếm, gồm cả thời gian dọn.</param>
    /// <param name="start">Thời điểm bắt đầu khoảng chiếm phòng mới hoặc mốc bắt đầu tìm giờ trống.</param>
    /// <param name="duration">Độ dài khoảng chiếm phòng cần tìm, phải dương.</param>
    /// <returns>Thời điểm tròn phút sớm nhất tìm được; ném ngoại lệ nếu thời lượng không dương.</returns>
    internal static DateTime NextStart(IEnumerable<RoomBooking> bookings, DateTime start, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        var candidate = RoundUpMinute(start);

        foreach (var booking in bookings.OrderBy(item => item.Start))
        {
            if (booking.Ready <= candidate)
            {
                continue;
            }

            if (candidate.Add(duration) <= booking.Start)
            {
                return candidate;
            }

            if (booking.Start < candidate.Add(duration))
            {
                candidate = RoundUpMinute(booking.Ready);
            }
        }

        return candidate;
    }
}
