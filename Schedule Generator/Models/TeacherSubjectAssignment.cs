using System;

namespace Schedule_Generator .Models
{
    public class TeacherSubjectAssignment
    {
        public int Id { get; set; }

        public int TeacherId { get; set; }
        public string TeacherName { get; set; }

        public int GroupId { get; set; }
        public string GroupName { get; set; }

        public int? SubjectId { get; set; }

        public int CurriculumItemId { get; set; }
        public string SubjectName { get; set; }
        public string ItemIndex { get; set; }

        public int Semester { get; set; }

        public decimal Hours { get; set; }

        public int? RoomId { get; set; }
        public string RoomName { get; set; }

        public string SourceType { get; set; }
        public string Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public int PairsCount
        {
            get
            {
                return (int)(Hours / 2);
            }
        }
    }
}