using System;

namespace Schedule_Generator .Models
{
    public class Conflict
    {
        public string GroupName { get; set; }
        public string SubjectName { get; set; }
        public string TeacherName { get; set; }
        public string RoomNumber { get; set; }
        public DateTime? Date { get; set; }
        public int? LessonNumber { get; set; }
        public string ConflictType { get; set; }
        public string Severity { get; set; }
        public string Description { get; set; }
        public string Recommendation { get; set; }

        public string DateText
        {
            get { return Date .HasValue ? Date .Value .ToString("dd.MM.yyyy") : ""; }
        }
    }
}
