using System;

namespace Schedule_Generator .Models
{
    public class AcademicCalendarDisplayItem
    {
        public int Id { get; set; }

        public bool IsSelected { get; set; }

        public string AcademicYear { get; set; }

        public string SourceFileName { get; set; }

        public DateTime ImportedAt { get; set; }

        public int GroupsCount { get; set; }

        public int PeriodsCount { get; set; }

        public string DisplayDate
        {
            get
            {
                return ImportedAt .ToString("dd.MM.yyyy HH:mm");
            }
        }
    }
}