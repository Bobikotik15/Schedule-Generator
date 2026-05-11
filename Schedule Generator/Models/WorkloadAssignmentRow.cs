using Schedule_Generator .Core;
using System;

namespace Schedule_Generator .Models
{
    public class WorkloadAssignmentRow : BaseViewModel
    {
        private int? _selectedTeacherId;
        private int? _selectedRoomId;
        private decimal _hours;
        private string _comment;

        public int AssignmentId { get; set; }

        public int GroupId { get; set; }
        public int CurriculumItemId { get; set; }
        public int Semester { get; set; }

        public string TeacherName { get; set; }
        public string RoomNumber { get; set; }

        public Action<WorkloadAssignmentRow> TeacherChangedAction { get; set; }

        public int? SelectedTeacherId
        {
            get { return _selectedTeacherId; }
            set
            {
                if ( SetProperty(ref _selectedTeacherId , value) )
                {
                    TeacherChangedAction?.Invoke(this);
                }
            }
        }

        public int? SelectedRoomId
        {
            get { return _selectedRoomId; }
            set { SetProperty(ref _selectedRoomId , value); }
        }

        public decimal Hours
        {
            get { return _hours; }
            set { SetProperty(ref _hours , value); }
        }

        public string Comment
        {
            get { return _comment; }
            set { SetProperty(ref _comment , value); }
        }

        public bool IsEmpty
        {
            get
            {
                return !SelectedTeacherId .HasValue &&
                       !SelectedRoomId .HasValue &&
                       Hours <= 0 &&
                       string .IsNullOrWhiteSpace(Comment);
            }
        }

        public bool IsValidForSave
        {
            get
            {
                return SelectedTeacherId .HasValue &&
                       SelectedTeacherId .Value > 0 &&
                       Hours > 0;
            }
        }

        public WorkloadAssignmentRow ( )
        {
            Comment = "";
        }
    }
}