namespace Employee.Application.Common.Utils
{
    public static class DateHelper
    {
        public static double CountWorkingDays(DateTime start, DateTime end)
        {
            double days = 0;
            // Iterate from start to end
            for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
            {
                // Exclude Saturday and Sunday
                if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                {
                    days++;
                }
            }
            return days > 0 ? days : 0; // Ensure non-negative
        }
    }
}
