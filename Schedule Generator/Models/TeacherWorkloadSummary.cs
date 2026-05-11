namespace Schedule_Generator .Models
{
    public class TeacherWorkloadSummary
    {
        public int TeacherId { get; set; }
        public string TeacherName { get; set; }

        public decimal Semester1Hours { get; set; }
        public decimal Semester2Hours { get; set; }

        public decimal TotalHours
        {
            get { return Semester1Hours + Semester2Hours; }
        }
    }
}