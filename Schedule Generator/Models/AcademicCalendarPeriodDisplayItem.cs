using System;

namespace Schedule_Generator .Models
{
    public class AcademicCalendarPeriodDisplayItem
    {
        public int Id { get; set; }

        public string GroupName { get; set; }

        public int StartWeek { get; set; }

        public int EndWeek { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public string PeriodType { get; set; }

        public string RawValue { get; set; }

        public string Comment { get; set; }

        public string WeeksText
        {
            get
            {
                return StartWeek + "-" + EndWeek;
            }
        }

        public string DatesText
        {
            get
            {
                return StartDate .ToString("dd.MM.yyyy") + " - " + EndDate .ToString("dd.MM.yyyy");
            }
        }
    }
}