namespace Schedule_Generator .Models
{
    public class WorkloadSubjectDisplayItem
    {
        public int CurriculumItemId { get; set; }
        public int? SemesterItemId { get; set; }

        public string SubjectIndex { get; set; }
        public string SubjectName { get; set; }

        public int Semester { get; set; }
        public double PlanHours { get; set; }
        public double AssignedHours { get; set; }

        public string AssignedTeacherName { get; set; }

        public bool IsExam { get; set; }
        public bool HasTeacher { get; set; }
        public bool IsVacancy { get; set; }

        public double RemainingHours
        {
            get { return PlanHours - AssignedHours; }
        }

        public string Status
        {
            get
            {
                if ( HasTeacher && AssignedHours >= PlanHours )
                    return "Assigned";

                if ( IsVacancy )
                    return "Vacancy";

                if ( HasTeacher && AssignedHours < PlanHours )
                    return "Partial";

                return "Empty";
            }
        }

        public string StatusText
        {
            get
            {
                if ( Status == "Assigned" )
                    return "Назначено";

                if ( Status == "Vacancy" )
                    return "Вакансия";

                if ( Status == "Partial" )
                    return "Частично";

                return "Не заполнено";
            }
        }
    }
}