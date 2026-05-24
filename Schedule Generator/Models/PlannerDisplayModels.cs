using System;
using System .Collections .ObjectModel;

namespace Schedule_Generator .Models
{
    public class PlannerPeriodOption
    {
        public string Key { get; set; }
        public int PeriodNumber { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? SemesterNumber { get; set; }

        public string PeriodText
        {
            get { return StartDate .ToString("dd.MM.yyyy") + " — " + EndDate .ToString("dd.MM.yyyy"); }
        }
    }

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
        public string Reason { get; set; }

        public string StatusText
        {
            get
            {
                if ( RemainingLessons <= 0 ) return "Размещено";
                if ( PlacedLessons <= 0 ) return "Не размещено";
                return "Частично";
            }
        }

        public string SummaryText
        {
            get { return "Нужно: " + RequiredLessons + " | размещено: " + PlacedLessons + " | осталось: " + RemainingLessons; }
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
            get { return Date .ToString("dd.MM.yyyy") + ", " + DayName + ", " + LessonNumber + " пара"; }
        }

        public string DetailsText
        {
            get { return "Неделя: " + WeekType + " | свободных кабинетов: " + FreeRoomsCount; }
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

    public class PlannerScheduleEntryItem
    {
        public int Id { get; set; }
        public int GenerationRunId { get; set; }
        public DateTime ScheduleDate { get; set; }
        public int DayOfWeek { get; set; }
        public string DayName { get; set; }
        public int LessonNumber { get; set; }
        public string WeekType { get; set; }
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public int TeacherId { get; set; }
        public string TeacherName { get; set; }
        public int? RoomId { get; set; }
        public string RoomNumber { get; set; }
        public int? SubjectId { get; set; }
        public int CurriculumItemId { get; set; }
        public int AssignmentId { get; set; }
        public string SubjectIndex { get; set; }
        public string SubjectName { get; set; }
        public string EntryType { get; set; }
        public string Notes { get; set; }
        public bool IsReplacement { get; set; }
        public bool IsDistance { get; set; }
        public bool IsCancelled { get; set; }

        public string PairText { get { return LessonNumber + " пара"; } }
        public string DateText { get { return ScheduleDate .ToString("dd.MM.yyyy"); } }
        public string WeekText { get { return string .IsNullOrWhiteSpace(WeekType) ? "" : WeekType; } }

        public string TeacherShortName
        {
            get { return GetShortTeacher(TeacherName); }
        }

        public string RoomText
        {
            get
            {
                if ( IsDistance ) return "дистанционно";
                return string .IsNullOrWhiteSpace(RoomNumber) ? "каб. не указан" : "каб. " + RoomNumber;
            }
        }

        public string CardStatusText
        {
            get
            {
                if ( IsCancelled ) return "отменено";
                if ( IsDistance ) return "дистанционно";
                if ( IsReplacement ) return "изменено";
                return WeekText;
            }
        }

        private string GetShortTeacher (string teacher)
        {
            if ( string .IsNullOrWhiteSpace(teacher) ) return "";
            string[] parts = teacher .Trim() .Split(' ');
            return parts .Length > 0 ? parts[0] : teacher .Trim();
        }
    }

    public class PlannerMonthDayItem
    {
        public DateTime Date { get; set; }
        public string DayShort { get; set; }
        public string DateText { get; set; }
        public ObservableCollection<PlannerScheduleEntryItem> Lessons { get; set; }

        public PlannerMonthDayItem ( )
        {
            Lessons = new ObservableCollection<PlannerScheduleEntryItem>();
        }
    }

    public class PlannerReplacementItem
    {
        public int Id { get; set; }
        public int? OriginalScheduleEntryId { get; set; }
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public DateTime ReplacementDate { get; set; }
        public int PairNumber { get; set; }
        public string SubjectName { get; set; }
        public string OldTeacherName { get; set; }
        public string NewTeacherName { get; set; }
        public string OldRoomName { get; set; }
        public string NewRoomName { get; set; }
        public string ReplacementType { get; set; }
        public string Reason { get; set; }
        public string Comment { get; set; }
        public bool IsDistance { get; set; }
        public bool IsCancelled { get; set; }

        public string DateText { get { return ReplacementDate .ToString("dd.MM.yyyy"); } }
        public string PairText { get { return PairNumber + " пара"; } }

        public string ChangeText
        {
            get
            {
                if ( IsCancelled ) return "Пара отменена";
                if ( IsDistance ) return "Дистанционно";
                if ( !string .IsNullOrWhiteSpace(NewTeacherName) && NewTeacherName != OldTeacherName )
                    return OldTeacherName + " → " + NewTeacherName;
                if ( !string .IsNullOrWhiteSpace(NewRoomName) && NewRoomName != OldRoomName )
                    return OldRoomName + " → " + NewRoomName;
                return ReplacementType;
            }
        }
    }
}
