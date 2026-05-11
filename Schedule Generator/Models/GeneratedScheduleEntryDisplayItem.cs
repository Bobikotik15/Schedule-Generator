using System;

namespace Schedule_Generator .Models
{
    public class GeneratedScheduleEntryDisplayItem
    {
        public int Id { get; set; }

        public DateTime ScheduleDate { get; set; }

        public int DayOfWeek { get; set; }

        public string DayName { get; set; } = string .Empty;

        public int LessonNumber { get; set; }

        public string WeekType { get; set; } = string .Empty;

        public string GroupName { get; set; } = string .Empty;

        public string SubjectIndex { get; set; } = string .Empty;

        public string SubjectName { get; set; } = string .Empty;

        public string ShortSubjectName { get; set; } = string .Empty;

        public string TeacherName { get; set; } = string .Empty;

        public string RoomNumber { get; set; } = string .Empty;

        public string EntryType { get; set; } = string .Empty;

        public string Notes { get; set; } = string .Empty;
    }
}