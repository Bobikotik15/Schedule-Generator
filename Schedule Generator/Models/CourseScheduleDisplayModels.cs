using System;
using System .Collections .ObjectModel;

namespace Schedule_Generator .Models
{
    // Итог массовой генерации.
    public class CourseGenerationResult
    {
        public bool Success { get; set; }
        public int TotalTasks { get; set; }
        public int PlacedTasks { get; set; }
        public int NotPlacedTasks { get; set; }
        public string Message { get; set; } = string .Empty;

        public int SelectedGroupsCount { get; set; }
        public int SuccessCount { get; set; }
        public int WarningCount { get; set; }
        public int ErrorCount { get; set; }
        public int TotalPlacedLessons { get; set; }

        public ObservableCollection<CourseGenerationStatusItem> Statuses { get; set; }
            = new ObservableCollection<CourseGenerationStatusItem>();

        public ObservableCollection<Conflict> Conflicts { get; set; }
            = new ObservableCollection<Conflict>();

        public ObservableCollection<CourseScheduleWeekViewItem> WeekViews { get; set; }
            = new ObservableCollection<CourseScheduleWeekViewItem>();

        public ObservableCollection<GeneratedScheduleEntryDisplayItem> Details { get; set; }
            = new ObservableCollection<GeneratedScheduleEntryDisplayItem>();
    }

    public class CourseGenerationStatusItem
    {
        public string GroupName { get; set; } = string .Empty;
        public string Status { get; set; } = string .Empty;
        public int PlacedLessons { get; set; }
        public string Details { get; set; } = string .Empty;
    }

    // Используется старой логикой, оставлено для совместимости.
    public class CourseScheduleWeekViewItem
    {
        public int WeekIndex { get; set; }
        public DateTime WeekStartDate { get; set; }
        public DateTime WeekEndDate { get; set; }

        public string DisplayName => $"Неделя {WeekIndex}: {WeekStartDate:dd.MM.yyyy} — {WeekEndDate:dd.MM.yyyy}";

        public ObservableCollection<CourseScheduleGroupHeader> GroupHeaders { get; set; }
            = new ObservableCollection<CourseScheduleGroupHeader>();

        public ObservableCollection<CourseScheduleDayBlock> Days { get; set; }
            = new ObservableCollection<CourseScheduleDayBlock>();
    }

    // Новое представление основного расписания по шаблону колледжа.
    public class MainScheduleGridView
    {
        public string Title { get; set; } = string .Empty;
        public string WeekType { get; set; } = string .Empty;
        public string PeriodText { get; set; } = string .Empty;

        public ObservableCollection<CourseScheduleGroupHeader> GroupHeaders { get; set; }
            = new ObservableCollection<CourseScheduleGroupHeader>();

        public ObservableCollection<CourseScheduleDayBlock> Days { get; set; }
            = new ObservableCollection<CourseScheduleDayBlock>();
    }

    public class CourseScheduleGroupHeader
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; } = string .Empty;
        public int OrderNumber { get; set; }
        public string DepartmentColor { get; set; } = "#EEF2FF";
    }

    // Блок одного дня в табличном расписании: день -> строки пар.
    public class CourseScheduleDayBlock
    {
        public int DayOfWeek { get; set; }
        public string DayName { get; set; } = string .Empty;
        public string VerticalDayName { get; set; } = string .Empty;

        public ObservableCollection<CourseScheduleRow> Rows { get; set; }
            = new ObservableCollection<CourseScheduleRow>();
    }

    public class CourseScheduleRow
    {
        public int LessonNumber { get; set; }

        public ObservableCollection<CourseScheduleLessonCell> Cells { get; set; }
            = new ObservableCollection<CourseScheduleLessonCell>();
    }

    public class CourseScheduleLessonCell
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; } = string .Empty;
        public string SubjectName { get; set; } = string .Empty;
        public string TeacherName { get; set; } = string .Empty;
        public string RoomNumber { get; set; } = string .Empty;
        public bool HasLesson { get; set; }
    }


    public class ReadinessSummaryCard
    {
        public string Title { get; set; } = string .Empty;
        public int Count { get; set; }
        public string Description { get; set; } = string .Empty;
        public string Background { get; set; } = "#FFFFFF";
        public string BorderBrush { get; set; } = "#E5E7EB";
        public string Foreground { get; set; } = "#111827";
        public string TitleUpper => string .IsNullOrWhiteSpace(Title) ? string .Empty : Title .ToUpperInvariant();
    }

    public class GroupReadinessCard
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; } = string .Empty;
        public string Status { get; set; } = string .Empty;
        public string ShortDescription { get; set; } = string .Empty;
        public string Recommendation { get; set; } = string .Empty;
        public string CanGenerateText { get; set; } = string .Empty;
        public bool CanGenerate { get; set; }
        public int CriticalCount { get; set; }
        public int WarningCount { get; set; }
        public int SuccessCount { get; set; }
        public string Background { get; set; } = "#FFFFFF";
        public string BorderBrush { get; set; } = "#E5E7EB";
        public string AccentBrush { get; set; } = "#6366F1";

        public ObservableCollection<string> Problems { get; set; }
            = new ObservableCollection<string>();

        public ObservableCollection<string> Checks { get; set; }
            = new ObservableCollection<string>();
    }

    public class CourseGenerationCourseGroup
    {
        public int Course { get; set; }
        public string Title { get; set; } = string .Empty;
        public int ReadyCount { get; set; }
        public int PartialCount { get; set; }
        public int ErrorCount { get; set; }

        public ObservableCollection<CourseGenerationStatusViewItem> Items { get; set; }
            = new ObservableCollection<CourseGenerationStatusViewItem>();
    }

    public class CourseGenerationStatusViewItem
    {
        public int Course { get; set; }
        public string GroupName { get; set; } = string .Empty;
        public string Status { get; set; } = string .Empty;
        public int PlacedLessons { get; set; }
        public string Details { get; set; } = string .Empty;
        public string StatusBackground { get; set; } = "#F8FAFC";
        public string StatusBorderBrush { get; set; } = "#E5E7EB";
        public string StatusForeground { get; set; } = "#334155";
        public string RowBackground { get; set; } = "#FFFFFF";
    }

    public class MainGenerationPeriodOption
    {
        public string Key { get; set; } = string .Empty;
        public int PeriodNumber { get; set; }
        public string DisplayName { get; set; } = string .Empty;
        public string Description { get; set; } = string .Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int SemesterNumber { get; set; }
        public bool IsWholeSemester { get; set; }

        public string DateText => StartDate .ToString("dd.MM.yyyy") + " — " + EndDate .ToString("dd.MM.yyyy");
        public string FullDisplayName => DisplayName + " (" + DateText + ")";
        public string SemesterText => SemesterNumber <= 0 ? string .Empty : SemesterNumber + " семестр";

        public override string ToString ( )
        {
            return FullDisplayName;
        }
    }
}
