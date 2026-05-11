using Schedule_Generator .Core;
using System .Collections .ObjectModel;

namespace Schedule_Generator .Models
{
    public class WorkloadDistributionItem : BaseViewModel
    {
        private int? _selectedTeacherId;
        private int? _selectedRoomId;
        private decimal _assignedHours;
        private string _status;
        private string _comment;

        public int AssignmentId { get; set; }

        public int GroupId { get; set; }
        public string GroupName { get; set; }

        public int CurriculumItemId { get; set; }
        public string SubjectName { get; set; }
        public string ItemIndex { get; set; }

        public int Semester { get; set; }

        public decimal PlanHours { get; set; }
        public decimal TeacherHours { get; set; }
        public decimal ConsultationHours { get; set; }
        public decimal ExamHours { get; set; }

        public int? SelectedTeacherId
        {
            get { return _selectedTeacherId; }
            set
            {
                SetProperty(ref _selectedTeacherId , value);
                UpdateStatus();
            }
        }

        public int? SelectedRoomId
        {
            get { return _selectedRoomId; }
            set { SetProperty(ref _selectedRoomId , value); }
        }

        public decimal AssignedHours
        {
            get { return _assignedHours; }
            set
            {
                SetProperty(ref _assignedHours , value);
                UpdateStatus();
            }
        }

        public string Comment
        {
            get { return _comment; }
            set { SetProperty(ref _comment , value); }
        }

        public string Status
        {
            get { return _status; }
            set { SetProperty(ref _status , value); }
        }

        public ObservableCollection<Teacher> Teachers { get; set; }
        public ObservableCollection<Room> Rooms { get; set; }

        public WorkloadDistributionItem ( )
        {
            Teachers = new ObservableCollection<Teacher>();
            Rooms = new ObservableCollection<Room>();
            Status = "Не назначено";
        }

        public void UpdateStatus ( )
        {
            if ( !SelectedTeacherId .HasValue || SelectedTeacherId .Value <= 0 )
            {
                Status = "Не назначено";
                return;
            }

            if ( AssignedHours <= 0 )
            {
                Status = "Не указаны часы";
                return;
            }

            if ( TeacherHours > 0 && AssignedHours > TeacherHours )
            {
                Status = "Превышение часов";
                return;
            }

            Status = "Назначено";
        }
    }
}