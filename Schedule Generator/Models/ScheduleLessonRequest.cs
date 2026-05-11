using System;

namespace Schedule_Generator .Models
{
    public class ScheduleLessonRequest
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; }

        public int? AssignmentId { get; set; }

        public int CurriculumItemId { get; set; }
        public string ItemIndex { get; set; }

        public int? SubjectId { get; set; }
        public string SubjectName { get; set; }

        public int TeacherId { get; set; }
        public string TeacherName { get; set; }

        public int? RoomId { get; set; }
        public string RoomNumber { get; set; }

        public int Semester { get; set; }

        public string AcademicYear { get; set; }

        public int Hours { get; set; }

        public int LessonsCount { get; set; }

        public DateTime? ScheduleDate { get; set; }

        public int? DayOfWeek { get; set; }

        public int? LessonNumber { get; set; }

        public string WeekType { get; set; }

        public string Notes { get; set; }
    }
}