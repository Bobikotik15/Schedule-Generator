using System;
using System .Collections .ObjectModel;

namespace Schedule_Generator .Models
{
    public class PlannerAssignmentItem
    {
        public int AssignmentId { get; set; }
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int Semester { get; set; }
        public int TeacherId { get; set; }
        public string TeacherName { get; set; }
        public int? SubjectId { get; set; }
        public int CurriculumItemId { get; set; }
        public string SubjectName { get; set; }
        public string SubjectIndex { get; set; }
        public int? PriorityRoomId { get; set; }
        public string PriorityRoomNumber { get; set; }
        public decimal Hours { get; set; }
        public int RequiredLessons { get; set; }
        public int PlacedLessons { get; set; }
        public int RemainingLessons { get; set; }
        public string StatusText
        {
            get
            {
                if ( RemainingLessons <= 0 ) return "Размещено";
                if ( PlacedLessons == 0 ) return "Не размещено";
                return "Частично";
            }
        }
        public string SummaryText
        {
            get
            {
                return "Нужно: " + RequiredLessons + " | размещено: " + PlacedLessons + " | осталось: " + RemainingLessons;
            }
        }
    }

    public class PlannerSlotItem
    {
        public DateTime Date { get; set; }
        public int DayOfWeek { get; set; }
        public string DayName { get; set; }
        public int LessonNumber { get; set; }
        public string WeekType { get; set; }
        public int FreeRoomsCount { get; set; }
        public string DisplayText
        {
            get
            {
                return Date .ToString("dd.MM.yyyy") + ", " + DayName + ", " + LessonNumber + " пара";
            }
        }
        public string DetailsText
        {
            get
            {
                return "Неделя: " + WeekType + " | свободных кабинетов: " + FreeRoomsCount;
            }
        }
    }

    public class PlannerRoomItem
    {
        public int Id { get; set; }
        public string Number { get; set; }
        public string Name { get; set; }
        public string RoomType { get; set; }
        public bool IsPriority { get; set; }
        public string DisplayText
        {
            get
            {
                string result = string .IsNullOrWhiteSpace(Number) ? Name : Number;
                if ( !string .IsNullOrWhiteSpace(RoomType) ) result += " — " + RoomType;
                if ( IsPriority ) result += " (приоритетный)";
                return result;
            }
        }
    }

    public class PlannerPeriodOption
    {
        public string Key { get; set; }
        public int PeriodNumber { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int SemesterNumber { get; set; }
        public string PeriodText
        {
            get { return StartDate .ToString("dd.MM.yyyy") + " — " + EndDate .ToString("dd.MM.yyyy"); }
        }
    }
}
