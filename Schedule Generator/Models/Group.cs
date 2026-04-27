namespace Schedule_Generator .Models
{
    public class Group
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public string Course { get; set; }
        public string Status { get; set; }
        public string CurriculumPlanStatus { get; set; }
        public int? ExternalScheduleNumber { get; set; }
    }
}