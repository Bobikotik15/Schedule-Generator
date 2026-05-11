using System;

namespace Schedule_Generator .Models
{
    public class GenerationPreviewEntry
    {
        public int AssignmentId { get; set; }

        public string GroupName { get; set; }

        public int Semester { get; set; }

        public string SubjectIndex { get; set; }

        public string SubjectName { get; set; }

        public string TeacherName { get; set; }

        public string RoomNumber { get; set; }

        public decimal Hours { get; set; }

        public int LessonsCount { get; set; }

        public string PeriodInfo { get; set; }

        public string DisplayHours
        {
            get
            {
                return Hours .ToString("0.##");
            }
        }
    }
}