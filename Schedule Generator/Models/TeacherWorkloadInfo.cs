namespace Schedule_Generator .Models
{
    public class TeacherWorkloadInfo
    {
        public int Id { get; set; }
        public string GroupName { get; set; }
        public string TeacherName { get; set; }
        public string SubjectFullName { get; set; }
        public decimal TotalHours { get; set; }
        public decimal Semester1Hours { get; set; }
        public decimal Semester2Hours { get; set; }
        public bool IsSelected { get; set; }
    }
}