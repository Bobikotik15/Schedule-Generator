using System;

namespace Schedule_Generator .Models
{
    public class ScheduleEntry
    {
        public int Id { get; set; }

        public DateTime ScheduleDate { get; set; }

        public int DayOfWeek { get; set; }

        public int LessonNumber { get; set; }

        public string WeekType { get; set; }

        public int GroupId { get; set; }

        public int TeacherId { get; set; }

        public int SubjectId { get; set; }

        public int? RoomId { get; set; }

        public string EntryType { get; set; }

        public bool IsReplacement { get; set; }

        public bool IsGenerated { get; set; }

        public string Notes { get; set; }

        // Дополнительные свойства для отображения в интерфейсе
        public string GroupName { get; set; }

        public string TeacherName { get; set; }

        public string SubjectName { get; set; }

        public string RoomName { get; set; }
    }
}