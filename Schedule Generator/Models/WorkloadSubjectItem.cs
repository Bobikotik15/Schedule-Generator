using Schedule_Generator .Core;

namespace Schedule_Generator .Models
{
    public class WorkloadSubjectItem : BaseViewModel
    {
        private decimal _assignedHours;
        private string _status;

        public int GroupId { get; set; }
        public string GroupName { get; set; }

        public int CurriculumItemId { get; set; }
        public string ItemIndex { get; set; }
        public string SubjectName { get; set; }

        public int Semester { get; set; }

        public decimal PlanHours { get; set; }
        public decimal TeacherHours { get; set; }
        public decimal ConsultationHours { get; set; }
        public decimal ExamHours { get; set; }

        public decimal AssignedHours
        {
            get { return _assignedHours; }
            set
            {
                if ( SetProperty(ref _assignedHours , value) )
                {
                    OnPropertyChanged(nameof(RemainingHours));
                    UpdateStatus();
                }
            }
        }

        public decimal RemainingHours
        {
            get
            {
                return TeacherHours - AssignedHours;
            }
        }

        public string Status
        {
            get { return _status; }
            set { SetProperty(ref _status , value); }
        }

        public WorkloadSubjectItem ( )
        {
            Status = "Не назначено";
        }

        public void UpdateStatus ( )
        {
            if ( TeacherHours <= 0 )
            {
                Status = "Нет часов";
                return;
            }

            if ( AssignedHours <= 0 )
            {
                Status = "Не назначено";
                return;
            }

            if ( AssignedHours < TeacherHours )
            {
                Status = "Частично";
                return;
            }

            if ( AssignedHours == TeacherHours )
            {
                Status = "Назначено";
                return;
            }

            Status = "Превышение";
        }
    }
}