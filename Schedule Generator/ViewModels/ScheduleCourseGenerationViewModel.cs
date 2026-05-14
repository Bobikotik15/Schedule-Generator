using Schedule_Generator .Core;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System;
using System .Collections .Generic;
using System .Collections .ObjectModel;
using System .Globalization;
using System .IO;
using System .IO .Compression;
using System .Text;
using Microsoft .Win32;
using System .Linq;
using System .Windows;
using System .Windows .Input;

namespace Schedule_Generator .ViewModels
{
    public class ScheduleCourseGenerationViewModel : BaseViewModel
    {

        private readonly ScheduleGenerationService _service;

        private MainGenerationPeriodOption _selectedGenerationPeriod;
        private string _statusText;
        private string _summaryText;
        private string _currentAcademicYear;
        private bool _considerTeacherConflicts = true;
        private bool _considerRoomConflicts = true;
        private bool _considerGroupConflicts = true;
        private bool _considerLongSubjects = true;
        private int _readyCount;
        private int _partialCount;
        private int _blockedCount;

        public ObservableCollection<MainGenerationPeriodOption> GenerationPeriods { get; set; }
        public ObservableCollection<SelectableGenerationGroup> Groups { get; set; }
        public ObservableCollection<GenerationReadinessItem> ReadinessItems { get; set; }
        public ObservableCollection<GroupReadinessCard> ReadinessCards { get; set; }
        public ObservableCollection<ReadinessSummaryCard> ReadinessSummaryCards { get; set; }
        public ObservableCollection<CourseGenerationStatusItem> GenerationStatuses { get; set; }
        public ObservableCollection<CourseGenerationCourseGroup> GenerationStatusCourseGroups { get; set; }
        public ObservableCollection<Conflict> Conflicts { get; set; }
        public ObservableCollection<GeneratedScheduleEntryDisplayItem> DetailEntries { get; set; }
        public ObservableCollection<MainScheduleGridView> MainScheduleViews { get; set; }

        public MainGenerationPeriodOption SelectedGenerationPeriod
        {
            get { return _selectedGenerationPeriod; }
            set
            {
                if ( SetProperty(ref _selectedGenerationPeriod , value) )
                    LoadGeneratedSchedule();
            }
        }

        public string CurrentAcademicYear
        {
            get { return _currentAcademicYear; }
            set { SetProperty(ref _currentAcademicYear , value); }
        }

        public bool ConsiderTeacherConflicts
        {
            get { return _considerTeacherConflicts; }
            set { SetProperty(ref _considerTeacherConflicts , value); }
        }

        public bool ConsiderRoomConflicts
        {
            get { return _considerRoomConflicts; }
            set { SetProperty(ref _considerRoomConflicts , value); }
        }

        public bool ConsiderGroupConflicts
        {
            get { return _considerGroupConflicts; }
            set { SetProperty(ref _considerGroupConflicts , value); }
        }

        public bool ConsiderLongSubjects
        {
            get { return _considerLongSubjects; }
            set { SetProperty(ref _considerLongSubjects , value); }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { SetProperty(ref _statusText , value); }
        }

        public string SummaryText
        {
            get { return _summaryText; }
            set { SetProperty(ref _summaryText , value); }
        }

        public int ReadyCount
        {
            get { return _readyCount; }
            set { SetProperty(ref _readyCount , value); }
        }

        public int PartialCount
        {
            get { return _partialCount; }
            set { SetProperty(ref _partialCount , value); }
        }

        public int BlockedCount
        {
            get { return _blockedCount; }
            set { SetProperty(ref _blockedCount , value); }
        }

        public ICommand SelectAllGroupsCommand { get; set; }
        public ICommand UnselectAllGroupsCommand { get; set; }
        public ICommand CheckReadinessCommand { get; set; }
        public ICommand GenerateCommand { get; set; }
        public ICommand LoadScheduleCommand { get; set; }
        public ICommand ClearScreenCommand { get; set; }
        public ICommand DeleteGenerationCommand { get; set; }
        public ICommand ExportScheduleCommand { get; set; }

        public ScheduleCourseGenerationViewModel ( )
        {
            _service = new ScheduleGenerationService();

            GenerationPeriods = new ObservableCollection<MainGenerationPeriodOption>();
            Groups = new ObservableCollection<SelectableGenerationGroup>();
            ReadinessItems = new ObservableCollection<GenerationReadinessItem>();
            ReadinessCards = new ObservableCollection<GroupReadinessCard>();
            ReadinessSummaryCards = new ObservableCollection<ReadinessSummaryCard>();
            GenerationStatuses = new ObservableCollection<CourseGenerationStatusItem>();
            GenerationStatusCourseGroups = new ObservableCollection<CourseGenerationCourseGroup>();
            Conflicts = new ObservableCollection<Conflict>();
            DetailEntries = new ObservableCollection<GeneratedScheduleEntryDisplayItem>();
            MainScheduleViews = new ObservableCollection<MainScheduleGridView>();

            SelectAllGroupsCommand = new RelayCommand(parameter => SelectAllGroups());
            UnselectAllGroupsCommand = new RelayCommand(parameter => UnselectAllGroups());
            CheckReadinessCommand = new RelayCommand(parameter => CheckReadiness());
            GenerateCommand = new RelayCommand(parameter => Generate());
            LoadScheduleCommand = new RelayCommand(parameter => LoadGeneratedSchedule());
            ClearScreenCommand = new RelayCommand(parameter => ClearScreen());
            DeleteGenerationCommand = new RelayCommand(parameter => DeleteGeneratedSchedule());
            ExportScheduleCommand = new RelayCommand(parameter => ExportScheduleToExcel());

            LoadInitialDataSafe();
        }

        private void LoadInitialDataSafe ( )
        {
            try
            {
                CurrentAcademicYear = GetCurrentAcademicYear();
                LoadGenerationPeriods();
                LoadGroups();
                StatusText = "Выберите один из 4 периодов учебного года и группы. Семестр определяется автоматически по периоду и курсу группы.";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка открытия модуля генерации: " + ex .Message;
            }
        }

        private void LoadGenerationPeriods ( )
        {
            GenerationPeriods .Clear();

            CurrentAcademicYear = GetCurrentAcademicYear();
            int startYear = ParseAcademicStartYear(CurrentAcademicYear);
            if ( startYear <= 0 )
                startYear = DateTime .Today .Month >= 9 ? DateTime .Today .Year : DateTime .Today .Year - 1;

            GenerationPeriods .Add(new MainGenerationPeriodOption
            {
                Key = "P1" ,
                PeriodNumber = 1 ,
                DisplayName = "1 период: сентябрь — октябрь" ,
                Description = "Основная генерация на первые два месяца учебного года" ,
                StartDate = new DateTime(startYear , 9 , 1) ,
                EndDate = new DateTime(startYear , 10 , 31) ,
                SemesterNumber = 1 ,
                IsWholeSemester = false
            });

            GenerationPeriods .Add(new MainGenerationPeriodOption
            {
                Key = "P2" ,
                PeriodNumber = 2 ,
                DisplayName = "2 период: ноябрь — декабрь" ,
                Description = "Второй период генерации первого семестра" ,
                StartDate = new DateTime(startYear , 11 , 1) ,
                EndDate = new DateTime(startYear , 12 , 31) ,
                SemesterNumber = 1 ,
                IsWholeSemester = false
            });

            GenerationPeriods .Add(new MainGenerationPeriodOption
            {
                Key = "P3" ,
                PeriodNumber = 3 ,
                DisplayName = "3 период: январь — февраль" ,
                Description = "Первый период генерации второго семестра" ,
                StartDate = new DateTime(startYear + 1 , 1 , 1) ,
                EndDate = new DateTime(startYear + 1 , 2 , DateTime .DaysInMonth(startYear + 1 , 2)) ,
                SemesterNumber = 2 ,
                IsWholeSemester = false
            });

            GenerationPeriods .Add(new MainGenerationPeriodOption
            {
                Key = "P4" ,
                PeriodNumber = 4 ,
                DisplayName = "4 период: март — май" ,
                Description = "Заключительный период генерации учебного года с учётом практик и каникул" ,
                StartDate = new DateTime(startYear + 1 , 3 , 1) ,
                EndDate = new DateTime(startYear + 1 , 5 , 31) ,
                SemesterNumber = 2 ,
                IsWholeSemester = false
            });

            DateTime today = DateTime .Today;
            SelectedGenerationPeriod = GenerationPeriods
                .FirstOrDefault(x => today >= x .StartDate && today <= x .EndDate)
                ?? GenerationPeriods .FirstOrDefault();
        }

        private void LoadGroups ( )
        {
            Groups .Clear();

            var source = _service .GetGroups()
                .OrderBy(x => x .Name)
                .ToList();

            foreach ( var group in source )
            {
                int course = CalculateCourseByGroupName(group .Name);

                Groups .Add(new SelectableGenerationGroup
                {
                    Id = group .Id ,
                    Name = group .Name ,
                    Course = course ,
                    IsSelected = true
                });
            }
        }

        private List<SelectableGenerationGroup> GetSelectedGroups ( )
        {
            return Groups .Where(x => x .IsSelected) .ToList();
        }

        private List<int> GetSelectedGroupIds ( )
        {
            return GetSelectedGroups() .Select(x => x .Id) .ToList();
        }

        private void SelectAllGroups ( )
        {
            foreach ( var group in Groups )
                group .IsSelected = true;
        }

        private void UnselectAllGroups ( )
        {
            foreach ( var group in Groups )
                group .IsSelected = false;
        }

        private void CheckReadiness ( )
        {
            ReadinessItems .Clear();
            ReadinessCards .Clear();
            ReadinessSummaryCards .Clear();
            Conflicts .Clear();
            GenerationStatuses .Clear();
            GenerationStatusCourseGroups .Clear();

            var selectedGroups = GetSelectedGroups();
            if ( selectedGroups .Count == 0 )
            {
                MessageBox .Show("Выберите хотя бы одну группу." , "Проверка" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            try
            {
                foreach ( var semesterBlock in selectedGroups .GroupBy(x => CalculateSemesterForGroup(x)) )
                {
                    int semester = semesterBlock .Key;
                    List<int> groupIds = semesterBlock .Select(x => x .Id) .ToList();

                    var readiness = _service .CheckReadinessForGroups(groupIds , semester , CurrentAcademicYear);
                    foreach ( var item in readiness )
                        ReadinessItems .Add(item);
                }

                BuildReadinessCards(selectedGroups);

                int blockedGroups = ReadinessCards .Count(x => !x .CanGenerate);
                int partialGroups = ReadinessCards .Count(x => x .CanGenerate && x .WarningCount > 0);
                int readyGroups = ReadinessCards .Count(x => x .CanGenerate && x .WarningCount == 0);

                StatusText = "Проверка завершена. Готово: " + readyGroups + ", частично: " + partialGroups + ", заблокировано: " + blockedGroups + ".";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка проверки готовности: " + ex .Message;
                MessageBox .Show(StatusText , "Проверка" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void BuildReadinessCards (List<SelectableGenerationGroup> selectedGroups)
        {
            ReadinessCards .Clear();
            ReadinessSummaryCards .Clear();

            foreach ( var group in selectedGroups .OrderBy(x => x .Name) )
            {
                var groupChecks = ReadinessItems
                    .Where(x => IsReadinessForGroup(x , group))
                    .ToList();

                int criticalCount = groupChecks .Count(x => !x .IsSuccess && !x .IsWarning);
                int warningCount = groupChecks .Count(x => x .IsWarning);
                int successCount = groupChecks .Count(x => x .IsSuccess);

                // Если проверок по группе вообще не найдено, это не должно считаться готовностью.
                // Такое возможно, если в БД нет нагрузки/учебного плана или сервис вернул данные без привязки к группе.
                if ( groupChecks .Count == 0 )
                {
                    criticalCount = 1;
                }

                var card = new GroupReadinessCard
                {
                    GroupId = group .Id ,
                    GroupName = group .Name ,
                    CriticalCount = criticalCount ,
                    WarningCount = warningCount ,
                    SuccessCount = successCount ,
                    CanGenerate = criticalCount == 0
                };

                if ( criticalCount > 0 )
                {
                    card .Status = "Не готова";
                    card .ShortDescription = "Есть критические ошибки";
                    card .Recommendation = "Исправьте ошибки перед запуском генерации.";
                    card .CanGenerateText = "Генерация заблокирована";
                    card .Background = "#FEF2F2";
                    card .BorderBrush = "#FCA5A5";
                    card .AccentBrush = "#DC2626";
                }
                else if ( warningCount > 0 )
                {
                    card .Status = "Готова частично";
                    card .ShortDescription = "Есть предупреждения";
                    card .Recommendation = "Генерацию можно запускать, но возможны пропуски занятий.";
                    card .CanGenerateText = "Можно генерировать с предупреждениями";
                    card .Background = "#FFFBEB";
                    card .BorderBrush = "#FCD34D";
                    card .AccentBrush = "#D97706";
                }
                else
                {
                    card .Status = "Готова";
                    card .ShortDescription = "Критических замечаний нет";
                    card .Recommendation = "Группу можно включать в генерацию.";
                    card .CanGenerateText = "Можно генерировать";
                    card .Background = "#ECFDF5";
                    card .BorderBrush = "#86EFAC";
                    card .AccentBrush = "#16A34A";
                }

                if ( groupChecks .Count == 0 )
                {
                    card .Problems .Add("По группе не найдены данные для проверки. Проверьте учебный план, нагрузку преподавателей и график учебного процесса.");
                }
                else
                {
                    foreach ( var check in groupChecks .Where(x => !x .IsSuccess || x .IsWarning) )
                        card .Problems .Add(ClearGroupPrefix(check .CheckName , group) + ": " + check .Description);
                }

                if ( card .Problems .Count == 0 )
                    card .Problems .Add("Ошибок и предупреждений не найдено.");

                foreach ( var check in groupChecks .Take(5) )
                    card .Checks .Add(ClearGroupPrefix(check .CheckName , group) + " — " + check .Status);

                ReadinessCards .Add(card);
            }

            int readyGroups = ReadinessCards .Count(x => x .CanGenerate && x .WarningCount == 0);
            int partialGroups = ReadinessCards .Count(x => x .CanGenerate && x .WarningCount > 0);
            int blockedGroups = ReadinessCards .Count(x => !x .CanGenerate);

            ReadyCount = readyGroups;
            PartialCount = partialGroups;
            BlockedCount = blockedGroups;

            ReadinessSummaryCards .Add(new ReadinessSummaryCard
            {
                Title = "Готово" ,
                Count = readyGroups ,
                Description = "Можно генерировать" ,
                Background = "#ECFDF5" ,
                BorderBrush = "#86EFAC" ,
                Foreground = "#166534"
            });

            ReadinessSummaryCards .Add(new ReadinessSummaryCard
            {
                Title = "Частично" ,
                Count = partialGroups ,
                Description = "Есть предупреждения" ,
                Background = "#FFFBEB" ,
                BorderBrush = "#FCD34D" ,
                Foreground = "#92400E"
            });

            ReadinessSummaryCards .Add(new ReadinessSummaryCard
            {
                Title = "Заблокировано" ,
                Count = blockedGroups ,
                Description = "Есть критические ошибки" ,
                Background = "#FEF2F2" ,
                BorderBrush = "#FCA5A5" ,
                Foreground = "#991B1B"
            });
        }

        private bool IsReadinessForGroup (GenerationReadinessItem item , SelectableGenerationGroup group)
        {
            if ( item == null || group == null )
                return false;

            string groupId = group .Id .ToString();
            string groupIdText = "ID " + groupId;
            string groupPrefix = "Группа ID " + groupId + ":";

            // В текущей версии сервиса идентификатор группы записывается именно в CheckName:
            // "Группа ID 1047: Учебный план".
            // Раньше ViewModel не проверяла CheckName, поэтому карточки ошибочно показывали все группы зелёными.
            if ( !string .IsNullOrWhiteSpace(item .CheckName) )
            {
                if ( item .CheckName .Contains(groupPrefix) )
                    return true;

                if ( item .CheckName .Contains(group .Name) )
                    return true;
            }

            if ( !string .IsNullOrWhiteSpace(item .GroupName) )
            {
                if ( item .GroupName .Equals(group .Name , StringComparison .OrdinalIgnoreCase) )
                    return true;

                if ( item .GroupName .Contains(groupIdText) )
                    return true;
            }

            if ( !string .IsNullOrWhiteSpace(item .Description) )
            {
                if ( item .Description .Contains(group .Name) )
                    return true;

                if ( item .Description .Contains(groupIdText) )
                    return true;
            }

            return false;
        }

        private string ClearGroupPrefix (string text , SelectableGenerationGroup group)
        {
            if ( string .IsNullOrWhiteSpace(text) || group == null )
                return text ?? string .Empty;

            string prefix = "Группа ID " + group .Id + ": ";
            if ( text .StartsWith(prefix) )
                return text .Substring(prefix .Length);

            return text;
        }

        private void Generate ( )
        {
            if ( SelectedGenerationPeriod == null )
            {
                MessageBox .Show("Выберите период генерации." , "Генерация" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            var selectedGroups = GetSelectedGroups();
            if ( selectedGroups .Count == 0 )
            {
                MessageBox .Show("Выберите хотя бы одну группу." , "Генерация" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            try
            {
                CheckReadiness();

                bool hasErrors = ReadinessItems .Any(x => !x .IsSuccess && !x .IsWarning);
                if ( hasErrors )
                {
                    MessageBox .Show("Есть ошибки готовности. Исправьте их перед генерацией." , "Генерация" , MessageBoxButton .OK , MessageBoxImage .Warning);
                    return;
                }
                int existingCount = _service .CountGeneratedScheduleForGroups(
                    selectedGroups .Select(x => x .Id) .ToList() ,
                    CurrentAcademicYear ,
                    SelectedGenerationPeriod .StartDate ,
                    SelectedGenerationPeriod .EndDate);

                if ( existingCount > 0 )
                {
                    MessageBoxResult rewriteAnswer = MessageBox .Show(
                        "Для выбранных групп и периода уже есть сгенерированное расписание: " + existingCount + " записей.\n\n" +
                        "Удалить старую генерацию и создать новую?" ,
                        "Повторная генерация периода" ,
                        MessageBoxButton .YesNo ,
                        MessageBoxImage .Question);

                    if ( rewriteAnswer != MessageBoxResult .Yes )
                        return;

                    _service .DeleteGeneratedScheduleForGroups(
                        selectedGroups .Select(x => x .Id) .ToList() ,
                        CurrentAcademicYear ,
                        SelectedGenerationPeriod .StartDate ,
                        SelectedGenerationPeriod .EndDate);
                }

                GenerationStatuses .Clear();
                GenerationStatusCourseGroups .Clear();
                Conflicts .Clear();

                int selectedCount = selectedGroups .Count;
                int successCount = 0;
                int warningCount = 0;
                int errorCount = 0;
                int placedLessons = 0;

                foreach ( var semesterBlock in selectedGroups .GroupBy(x => CalculateSemesterForGroup(x)) )
                {
                    int semester = semesterBlock .Key;
                    List<int> groupIds = semesterBlock .Select(x => x .Id) .ToList();
                    CourseGenerationResult result = _service .GenerateForGroups(
                        groupIds ,
                        semester ,
                        CurrentAcademicYear ,
                        SelectedGenerationPeriod .StartDate ,
                        SelectedGenerationPeriod .EndDate ,
                        ConsiderTeacherConflicts ,
                        ConsiderRoomConflicts ,
                        ConsiderGroupConflicts ,
                        ConsiderLongSubjects ,
                        true);

                    foreach ( var status in result .Statuses )
                        GenerationStatuses .Add(status);

                    foreach ( var conflict in result .Conflicts )
                        Conflicts .Add(conflict);

                    successCount += result .SuccessCount;
                    warningCount += result .WarningCount;
                    errorCount += result .ErrorCount;
                    placedLessons += result .TotalPlacedLessons;
                }

                BuildGenerationStatusCourseGroups();

                // ВАЖНО: не загружаем сразу всё расписание после генерации.
                // На большом количестве групп это может перегрузить WPF-таблицу и приложение закрывается без окна ошибки.
                // Пользователь может нажать «Загрузить основное расписание» отдельно после завершения генерации.
                DetailEntries .Clear();
                MainScheduleViews .Clear();

                SummaryText = "Групп выбрано: " + selectedCount + "\n" +
                              "Успешно: " + successCount + "\n" +
                              "С предупреждениями: " + warningCount + "\n" +
                              "С ошибками: " + errorCount + "\n" +
                              "Размещено занятий: " + placedLessons;

                StatusText = "Генерация завершена.";
                MessageBox .Show("Генерация завершена.\n\n" + SummaryText , "Генерация" , MessageBoxButton .OK , MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                string errorText = "Ошибка генерации: " + ex .Message;
                if ( ex .InnerException != null )
                    errorText += "\n\nВнутренняя ошибка: " + ex .InnerException .Message;
                StatusText = errorText;
                MessageBox .Show(errorText , "Генерация" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadGeneratedSchedule ( )
        {
            DetailEntries .Clear();
            MainScheduleViews .Clear();

            if ( SelectedGenerationPeriod == null )
                return;

            var selectedGroups = GetSelectedGroups();
            if ( selectedGroups .Count == 0 )
                return;

            try
            {
                foreach ( var semesterBlock in selectedGroups .GroupBy(x => CalculateSemesterForGroup(x)) )
                {
                    int semester = semesterBlock .Key;
                    List<int> groupIds = semesterBlock .Select(x => x .Id) .ToList();

                    foreach ( var item in _service .GetGeneratedSchedule(
                        groupIds ,
                        semester ,
                        CurrentAcademicYear ,
                        SelectedGenerationPeriod .StartDate ,
                        SelectedGenerationPeriod .EndDate) )
                    {
                        DetailEntries .Add(item);
                    }
                }

                BuildMainScheduleViews(selectedGroups);
                StatusText = "Основное расписание загружено.";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка загрузки расписания: " + ex .Message;
            }
        }

        private void BuildMainScheduleViews (List<SelectableGenerationGroup> selectedGroups)
        {
            MainScheduleViews .Clear();

            var headers = selectedGroups
                .OrderBy(x => x .Name)
                .Select((group , index) => new CourseScheduleGroupHeader
                {
                    GroupId = group .Id ,
                    GroupName = group .Name ,
                    OrderNumber = index + 1 ,
                    DepartmentColor = GetDepartmentColor(group .Name)
                })
                .ToList();

            AddScheduleGrid("Нечётная неделя" , "Нечетная" , headers);
            AddScheduleGrid("Чётная неделя" , "Четная" , headers);
        }

        private void AddScheduleGrid (string title , string weekTypeKey , List<CourseScheduleGroupHeader> headers)
        {
            var grid = new MainScheduleGridView
            {
                Title = title ,
                WeekType = weekTypeKey ,
                PeriodText = CurrentAcademicYear + " учебный год, " + SelectedGenerationPeriod .DisplayName
            };

            foreach ( var header in headers )
                grid .GroupHeaders .Add(header);

            for ( int day = 1 ; day <= 5 ; day++ )
            {
                var dayBlock = new CourseScheduleDayBlock
                {
                    DayOfWeek = day ,
                    DayName = GetDayName(day) ,
                    VerticalDayName = MakeVertical(GetDayName(day) .ToUpper())
                };

                for ( int lesson = 1 ; lesson <= 6 ; lesson++ )
                {
                    var row = new CourseScheduleRow
                    {
                        LessonNumber = lesson
                    };

                    foreach ( var header in headers )
                    {
                        var lessonItem = DetailEntries
                            .Where(x => x .GroupName == header .GroupName)
                            .Where(x => NormalizeWeekType(x .WeekType) == weekTypeKey || NormalizeWeekType(x .WeekType) == "Каждая")
                            .Where(x => NormalizeDayOfWeek(x .DayOfWeek) == day)
                            .Where(x => x .LessonNumber == lesson)
                            .OrderBy(x => x .ScheduleDate)
                            .FirstOrDefault();

                        row .Cells .Add(new CourseScheduleLessonCell
                        {
                            GroupId = header .GroupId ,
                            GroupName = header .GroupName ,
                            SubjectName = lessonItem == null ? string .Empty : lessonItem .SubjectName ,
                            TeacherName = lessonItem == null ? string .Empty : lessonItem .TeacherName ,
                            RoomNumber = lessonItem == null ? string .Empty : lessonItem .RoomNumber ,
                            HasLesson = lessonItem != null
                        });
                    }

                    dayBlock .Rows .Add(row);
                }

                grid .Days .Add(dayBlock);
            }

            MainScheduleViews .Add(grid);
        }


        private void BuildGenerationStatusCourseGroups ( )
        {
            GenerationStatusCourseGroups .Clear();

            var groups = GenerationStatuses
                .Select(MakeCourseGenerationStatusViewItem)
                .GroupBy(x => x .Course)
                .OrderBy(x => x .Key)
                .ToList();

            foreach ( var courseGroup in groups )
            {
                var viewGroup = new CourseGenerationCourseGroup
                {
                    Course = courseGroup .Key ,
                    Title = courseGroup .Key + " курс" ,
                    ReadyCount = courseGroup .Count(x => IsSuccessStatus(x .Status)) ,
                    PartialCount = courseGroup .Count(x => IsPartialStatus(x .Status)) ,
                    ErrorCount = courseGroup .Count(x => IsErrorStatus(x .Status))
                };

                foreach ( var item in courseGroup .OrderBy(x => x .GroupName) )
                    viewGroup .Items .Add(item);

                GenerationStatusCourseGroups .Add(viewGroup);
            }
        }

        private CourseGenerationStatusViewItem MakeCourseGenerationStatusViewItem (CourseGenerationStatusItem source)
        {
            var item = new CourseGenerationStatusViewItem
            {
                GroupName = source .GroupName ,
                Status = source .Status ,
                PlacedLessons = source .PlacedLessons ,
                Details = source .Details ,
                Course = GetCourseForGroupName(source .GroupName)
            };

            if ( IsErrorStatus(item .Status) )
            {
                item .StatusBackground = "#FEF2F2";
                item .StatusBorderBrush = "#FCA5A5";
                item .StatusForeground = "#B91C1C";
                item .RowBackground = "#FFF7F7";
            }
            else if ( IsPartialStatus(item .Status) )
            {
                item .StatusBackground = "#FFFBEB";
                item .StatusBorderBrush = "#FCD34D";
                item .StatusForeground = "#B45309";
                item .RowBackground = "#FFFCF0";
            }
            else
            {
                item .StatusBackground = "#ECFDF5";
                item .StatusBorderBrush = "#86EFAC";
                item .StatusForeground = "#047857";
                item .RowBackground = "#F7FEFA";
            }

            return item;
        }

        private int GetCourseForGroupName (string groupName)
        {
            var group = Groups .FirstOrDefault(x => string .Equals(x .Name , groupName , StringComparison .OrdinalIgnoreCase));
            if ( group != null && group .Course .HasValue )
                return group .Course .Value;

            return CalculateCourseByGroupName(groupName);
        }

        private bool IsSuccessStatus (string status)
        {
            if ( string .IsNullOrWhiteSpace(status) )
                return false;

            return status .IndexOf("усп" , StringComparison .OrdinalIgnoreCase) >= 0
                || status .IndexOf("готов" , StringComparison .OrdinalIgnoreCase) >= 0;
        }

        private bool IsPartialStatus (string status)
        {
            if ( string .IsNullOrWhiteSpace(status) )
                return false;

            return status .IndexOf("част" , StringComparison .OrdinalIgnoreCase) >= 0
                || status .IndexOf("пред" , StringComparison .OrdinalIgnoreCase) >= 0;
        }

        private bool IsErrorStatus (string status)
        {
            if ( string .IsNullOrWhiteSpace(status) )
                return false;

            return status .IndexOf("ош" , StringComparison .OrdinalIgnoreCase) >= 0
                || status .IndexOf("не" , StringComparison .OrdinalIgnoreCase) >= 0
                || status .IndexOf("заблок" , StringComparison .OrdinalIgnoreCase) >= 0;
        }



        private void ExportScheduleToExcel ( )
        {
            if ( SelectedGenerationPeriod == null )
            {
                MessageBox .Show("Выберите период генерации." , "Экспорт" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            var selectedGroups = GetSelectedGroups();
            if ( selectedGroups .Count == 0 )
            {
                MessageBox .Show("Выберите хотя бы одну группу для экспорта." , "Экспорт" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            if ( DetailEntries .Count == 0 )
                LoadGeneratedSchedule();

            if ( DetailEntries .Count == 0 )
            {
                MessageBox .Show("Нет загруженного расписания для экспорта. Сначала сгенерируйте или загрузите расписание." , "Экспорт" , MessageBoxButton .OK , MessageBoxImage .Information);
                return;
            }

            try
            {
                SaveFileDialog dialog = new SaveFileDialog();
                dialog .Title = "Экспорт расписания в Excel";
                dialog .Filter = "Excel книга (*.xlsx)|*.xlsx";
                dialog .FileName = "Расписание_" + SelectedGenerationPeriod .Key + "_" + DateTime .Now .ToString("yyyyMMdd_HHmm") + ".xlsx";

                bool? result = dialog .ShowDialog();
                if ( result != true )
                    return;

                CreateXlsxFile(dialog .FileName , selectedGroups);

                StatusText = "Расписание экспортировано: " + dialog .FileName;
                MessageBox .Show("Экспорт завершён.\n\nФайл сохранён:\n" + dialog .FileName , "Экспорт" , MessageBoxButton .OK , MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка экспорта: " + ex .Message;
                MessageBox .Show(StatusText , "Экспорт" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void CreateXlsxFile (string fileName , List<SelectableGenerationGroup> selectedGroups)
        {
            if ( File .Exists(fileName) )
                File .Delete(fileName);

            using ( FileStream stream = new FileStream(fileName , FileMode .CreateNew) )
            using ( ZipArchive archive = new ZipArchive(stream , ZipArchiveMode .Create) )
            {
                AddZipText(archive , "[Content_Types].xml" , BuildContentTypesXml());
                AddZipText(archive , "_rels/.rels" , BuildRootRelsXml());
                AddZipText(archive , "xl/workbook.xml" , BuildWorkbookXml());
                AddZipText(archive , "xl/_rels/workbook.xml.rels" , BuildWorkbookRelsXml());
                AddZipText(archive , "xl/styles.xml" , BuildStylesXml());

                AddZipText(archive , "xl/worksheets/sheet1.xml" , BuildScheduleWorksheetXml("Нечётная неделя" , "Нечетная" , selectedGroups));
                AddZipText(archive , "xl/worksheets/sheet2.xml" , BuildScheduleWorksheetXml("Чётная неделя" , "Четная" , selectedGroups));
                AddZipText(archive , "xl/worksheets/sheet3.xml" , BuildSummaryWorksheetXml());
                AddZipText(archive , "xl/worksheets/sheet4.xml" , BuildConflictsWorksheetXml());
            }
        }

        private void AddZipText (ZipArchive archive , string path , string content)
        {
            ZipArchiveEntry entry = archive .CreateEntry(path , CompressionLevel .Optimal);
            using ( Stream entryStream = entry .Open() )
            using ( StreamWriter writer = new StreamWriter(entryStream , new UTF8Encoding(false)) )
            {
                writer .Write(content);
            }
        }

        private string BuildContentTypesXml ( )
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">
<Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>
<Default Extension=""xml"" ContentType=""application/xml""/>
<Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>
<Override PartName=""/xl/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml""/>
<Override PartName=""/xl/worksheets/sheet1.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
<Override PartName=""/xl/worksheets/sheet2.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
<Override PartName=""/xl/worksheets/sheet3.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
<Override PartName=""/xl/worksheets/sheet4.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>
</Types>";
        }

        private string BuildRootRelsXml ( )
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
<Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>
</Relationships>";
        }

        private string BuildWorkbookXml ( )
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">
<sheets>
<sheet name=""Нечётная"" sheetId=""1"" r:id=""rId1""/>
<sheet name=""Чётная"" sheetId=""2"" r:id=""rId2""/>
<sheet name=""Итог"" sheetId=""3"" r:id=""rId3""/>
<sheet name=""Конфликты"" sheetId=""4"" r:id=""rId4""/>
</sheets>
</workbook>";
        }

        private string BuildWorkbookRelsXml ( )
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">
<Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet1.xml""/>
<Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet2.xml""/>
<Relationship Id=""rId3"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet3.xml""/>
<Relationship Id=""rId4"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet4.xml""/>
<Relationship Id=""rId5"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>
</Relationships>";
        }

        private string BuildStylesXml ( )
        {
            return @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<styleSheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">
<fonts count=""3""><font><sz val=""11""/><name val=""Calibri""/></font><font><b/><sz val=""11""/><name val=""Calibri""/></font><font><b/><sz val=""16""/><name val=""Calibri""/></font></fonts>
<fills count=""7""><fill><patternFill patternType=""none""/></fill><fill><patternFill patternType=""gray125""/></fill><fill><patternFill patternType=""solid""><fgColor rgb=""FFEDE9FE""/><bgColor indexed=""64""/></patternFill></fill><fill><patternFill patternType=""solid""><fgColor rgb=""FFF1F5F9""/><bgColor indexed=""64""/></patternFill></fill><fill><patternFill patternType=""solid""><fgColor rgb=""FFECFDF5""/><bgColor indexed=""64""/></patternFill></fill><fill><patternFill patternType=""solid""><fgColor rgb=""FFFFFBEB""/><bgColor indexed=""64""/></patternFill></fill><fill><patternFill patternType=""solid""><fgColor rgb=""FFFEF2F2""/><bgColor indexed=""64""/></patternFill></fill></fills>
<borders count=""2""><border><left/><right/><top/><bottom/><diagonal/></border><border><left style=""thin""><color rgb=""FFD1D5DB""/></left><right style=""thin""><color rgb=""FFD1D5DB""/></right><top style=""thin""><color rgb=""FFD1D5DB""/></top><bottom style=""thin""><color rgb=""FFD1D5DB""/></bottom><diagonal/></border></borders>
<cellStyleXfs count=""1""><xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0""/></cellStyleXfs>
<cellXfs count=""7""><xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""1"" fillId=""2"" borderId=""1"" xfId=""0"" applyFill=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""1"" fillId=""3"" borderId=""1"" xfId=""0"" applyFill=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""center"" vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""2"" fillId=""3"" borderId=""1"" xfId=""0"" applyFill=""1"" applyFont=""1"" applyBorder=""1"" applyAlignment=""1""><alignment horizontal=""left"" vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""0"" fillId=""4"" borderId=""1"" xfId=""0"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""0"" fillId=""5"" borderId=""1"" xfId=""0"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment vertical=""center"" wrapText=""1""/></xf><xf numFmtId=""0"" fontId=""0"" fillId=""6"" borderId=""1"" xfId=""0"" applyFill=""1"" applyBorder=""1"" applyAlignment=""1""><alignment vertical=""center"" wrapText=""1""/></xf></cellXfs>
<cellStyles count=""1""><cellStyle name=""Normal"" xfId=""0"" builtinId=""0""/></cellStyles>
</styleSheet>";
        }

        private string BuildScheduleWorksheetXml (string title , string weekTypeKey , List<SelectableGenerationGroup> selectedGroups)
        {
            var groups = selectedGroups .OrderBy(x => x .Name) .ToList();
            StringBuilder sb = new StringBuilder();

            sb .AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb .AppendLine("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            sb .AppendLine("<sheetViews><sheetView workbookViewId=\"0\"><pane xSplit=\"2\" ySplit=\"2\" topLeftCell=\"C3\" activePane=\"bottomRight\" state=\"frozen\"/></sheetView></sheetViews>");
            sb .AppendLine("<cols><col min=\"1\" max=\"1\" width=\"18\" customWidth=\"1\"/><col min=\"2\" max=\"2\" width=\"8\" customWidth=\"1\"/><col min=\"3\" max=\"" + (groups .Count + 2) + "\" width=\"24\" customWidth=\"1\"/></cols>");
            sb .AppendLine("<sheetData>");

            int row = 1;
            sb .AppendLine("<row r=\"" + row + "\" ht=\"28\" customHeight=\"1\">");
            AppendXlsxCell(sb , row , 1 , title + " | " + CurrentAcademicYear + " | " + SelectedGenerationPeriod .DisplayName , 3);
            sb .AppendLine("</row>");
            row++;

            sb .AppendLine("<row r=\"" + row + "\" ht=\"26\" customHeight=\"1\">");
            AppendXlsxCell(sb , row , 1 , "День" , 1);
            AppendXlsxCell(sb , row , 2 , "Пара" , 1);
            int col = 3;
            foreach ( var group in groups )
            {
                AppendXlsxCell(sb , row , col , group .Name , 1);
                col++;
            }
            sb .AppendLine("</row>");
            row++;

            for ( int day = 1 ; day <= 5 ; day++ )
            {
                for ( int lesson = 1 ; lesson <= 6 ; lesson++ )
                {
                    sb .AppendLine("<row r=\"" + row + "\" ht=\"58\" customHeight=\"1\">");
                    AppendXlsxCell(sb , row , 1 , lesson == 1 ? GetDayName(day) : "" , lesson == 1 ? 2 : 0);
                    AppendXlsxCell(sb , row , 2 , lesson .ToString() , 0);

                    col = 3;
                    foreach ( var group in groups )
                    {
                        var item = DetailEntries
                            .Where(x => x .GroupName == group .Name)
                            .Where(x => NormalizeWeekType(x .WeekType) == weekTypeKey || NormalizeWeekType(x .WeekType) == "Каждая")
                            .Where(x => NormalizeDayOfWeek(x .DayOfWeek) == day)
                            .Where(x => x .LessonNumber == lesson)
                            .OrderBy(x => x .ScheduleDate)
                            .FirstOrDefault();

                        string text = string .Empty;
                        if ( item != null )
                        {
                            text = item .SubjectName + "\n" + item .TeacherName;
                            if ( !string .IsNullOrWhiteSpace(item .RoomNumber) )
                                text += "\nкаб. " + item .RoomNumber;
                        }

                        AppendXlsxCell(sb , row , col , text , 0);
                        col++;
                    }

                    sb .AppendLine("</row>");
                    row++;
                }
            }

            sb .AppendLine("</sheetData>");
            sb .AppendLine("<mergeCells count=\"1\"><mergeCell ref=\"A1:" + GetExcelColumnName(groups .Count + 2) + "1\"/></mergeCells>");
            sb .AppendLine("</worksheet>");
            return sb .ToString();
        }

        private string BuildSummaryWorksheetXml ( )
        {
            StringBuilder sb = new StringBuilder();
            sb .AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb .AppendLine("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb .AppendLine("<cols><col min=\"1\" max=\"1\" width=\"18\" customWidth=\"1\"/><col min=\"2\" max=\"2\" width=\"16\" customWidth=\"1\"/><col min=\"3\" max=\"3\" width=\"12\" customWidth=\"1\"/><col min=\"4\" max=\"4\" width=\"90\" customWidth=\"1\"/></cols>");
            sb .AppendLine("<sheetData>");

            int row = 1;
            sb .AppendLine("<row r=\"1\" ht=\"28\" customHeight=\"1\">");
            AppendXlsxCell(sb , row , 1 , "Итог генерации по группам" , 3);
            sb .AppendLine("</row>");
            row++;

            sb .AppendLine("<row r=\"" + row + "\">");
            AppendXlsxCell(sb , row , 1 , "Группа" , 1);
            AppendXlsxCell(sb , row , 2 , "Статус" , 1);
            AppendXlsxCell(sb , row , 3 , "Занятий" , 1);
            AppendXlsxCell(sb , row , 4 , "Комментарий" , 1);
            sb .AppendLine("</row>");
            row++;

            foreach ( var item in GenerationStatuses .OrderBy(x => x .GroupName) )
            {
                int style = IsErrorStatus(item .Status) ? 6 : IsPartialStatus(item .Status) ? 5 : 4;
                sb .AppendLine("<row r=\"" + row + "\">");
                AppendXlsxCell(sb , row , 1 , item .GroupName , style);
                AppendXlsxCell(sb , row , 2 , item .Status , style);
                AppendXlsxCell(sb , row , 3 , item .PlacedLessons .ToString() , style);
                AppendXlsxCell(sb , row , 4 , item .Details , style);
                sb .AppendLine("</row>");
                row++;
            }

            sb .AppendLine("</sheetData>");
            sb .AppendLine("<mergeCells count=\"1\"><mergeCell ref=\"A1:D1\"/></mergeCells>");
            sb .AppendLine("</worksheet>");
            return sb .ToString();
        }

        private string BuildConflictsWorksheetXml ( )
        {
            StringBuilder sb = new StringBuilder();
            sb .AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb .AppendLine("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb .AppendLine("<cols><col min=\"1\" max=\"1\" width=\"18\" customWidth=\"1\"/><col min=\"2\" max=\"2\" width=\"28\" customWidth=\"1\"/><col min=\"3\" max=\"3\" width=\"90\" customWidth=\"1\"/><col min=\"4\" max=\"4\" width=\"90\" customWidth=\"1\"/></cols>");
            sb .AppendLine("<sheetData>");

            int row = 1;
            sb .AppendLine("<row r=\"1\" ht=\"28\" customHeight=\"1\">");
            AppendXlsxCell(sb , row , 1 , "Конфликты и подсказки" , 3);
            sb .AppendLine("</row>");
            row++;

            sb .AppendLine("<row r=\"" + row + "\">");
            AppendXlsxCell(sb , row , 1 , "Группа" , 1);
            AppendXlsxCell(sb , row , 2 , "Тип" , 1);
            AppendXlsxCell(sb , row , 3 , "Описание" , 1);
            AppendXlsxCell(sb , row , 4 , "Что сделать" , 1);
            sb .AppendLine("</row>");
            row++;

            if ( Conflicts .Count == 0 )
            {
                sb .AppendLine("<row r=\"" + row + "\">");
                AppendXlsxCell(sb , row , 1 , "" , 0);
                AppendXlsxCell(sb , row , 2 , "Нет конфликтов" , 4);
                AppendXlsxCell(sb , row , 3 , "Конфликты и предупреждения не найдены." , 0);
                AppendXlsxCell(sb , row , 4 , "" , 0);
                sb .AppendLine("</row>");
            }
            else
            {
                foreach ( var item in Conflicts )
                {
                    sb .AppendLine("<row r=\"" + row + "\">");
                    AppendXlsxCell(sb , row , 1 , item .GroupName , 0);
                    AppendXlsxCell(sb , row , 2 , item .ConflictType , 5);
                    AppendXlsxCell(sb , row , 3 , item .Description , 0);
                    AppendXlsxCell(sb , row , 4 , item .Recommendation , 0);
                    sb .AppendLine("</row>");
                    row++;
                }
            }

            sb .AppendLine("</sheetData>");
            sb .AppendLine("<mergeCells count=\"1\"><mergeCell ref=\"A1:D1\"/></mergeCells>");
            sb .AppendLine("</worksheet>");
            return sb .ToString();
        }

        private void AppendXlsxCell (StringBuilder sb , int row , int column , string value , int styleIndex)
        {
            string reference = GetExcelColumnName(column) + row;
            sb .Append("<c r=\"" + reference + "\" s=\"" + styleIndex + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">");
            sb .Append(Xml(value));
            sb .AppendLine("</t></is></c>");
        }
        private string Xml (string value)
        {
            if ( string .IsNullOrEmpty(value) )
                return string .Empty;

            return value
                .Replace("&" , "&amp;")
                .Replace("<" , "&lt;")
                .Replace(">" , "&gt;")
                .Replace("\"" , "&quot;")
                .Replace("'" , "&apos;");
        }
        private string GetExcelColumnName (int columnNumber)
        {
            string columnName = string .Empty;
            while ( columnNumber > 0 )
            {
                int modulo = (columnNumber - 1) % 26;
                columnName = Convert .ToChar('A' + modulo) + columnName;
                columnNumber = (columnNumber - modulo) / 26;
            }

            return columnName;
        }

        private void DeleteGeneratedSchedule ( )
        {
            if ( SelectedGenerationPeriod == null )
            {
                MessageBox .Show("Выберите период генерации." , "Удаление генерации" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            var selectedGroups = GetSelectedGroups();
            if ( selectedGroups .Count == 0 )
            {
                MessageBox .Show("Выберите группы, для которых нужно удалить генерацию." , "Удаление генерации" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            try
            {
                int existingCount = _service .CountGeneratedScheduleForGroups(
                    selectedGroups .Select(x => x .Id) .ToList() ,
                    CurrentAcademicYear ,
                    SelectedGenerationPeriod .StartDate ,
                    SelectedGenerationPeriod .EndDate);

                if ( existingCount == 0 )
                {
                    MessageBox .Show("Для выбранных групп и периода нет сгенерированных занятий." , "Удаление генерации" , MessageBoxButton .OK , MessageBoxImage .Information);
                    return;
                }

                MessageBoxResult answer = MessageBox .Show(
                    "Будет удалена генерация только для выбранных групп и выбранного периода.\\n\\n" +
                    "Записей к удалению: " + existingCount + ".\\n\\n" +
                    "Продолжить?" ,
                    "Удаление генерации расписания" ,
                    MessageBoxButton .YesNo ,
                    MessageBoxImage .Warning);

                if ( answer != MessageBoxResult .Yes )
                    return;

                int deleted = _service .DeleteGeneratedScheduleForGroups(
                    selectedGroups .Select(x => x .Id) .ToList() ,
                    CurrentAcademicYear ,
                    SelectedGenerationPeriod .StartDate ,
                    SelectedGenerationPeriod .EndDate);

                GenerationStatuses .Clear();
                GenerationStatusCourseGroups .Clear();
                Conflicts .Clear();
                DetailEntries .Clear();
                MainScheduleViews .Clear();
                SummaryText = string .Empty;
                StatusText = "Удалена генерация расписания. Записей удалено: " + deleted + ".";

                MessageBox .Show(StatusText , "Удаление генерации" , MessageBoxButton .OK , MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка удаления генерации: " + ex .Message;
                MessageBox .Show(StatusText , "Удаление генерации" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void ClearScreen ( )
        {
            ReadinessItems .Clear();
            ReadinessCards .Clear();
            ReadinessSummaryCards .Clear();
            ReadyCount = 0;
            PartialCount = 0;
            BlockedCount = 0;
            GenerationStatuses .Clear();
            GenerationStatusCourseGroups .Clear();
            Conflicts .Clear();
            DetailEntries .Clear();
            MainScheduleViews .Clear();
            SummaryText = string .Empty;
            StatusText = "Экран очищен.";
        }

        private string GetCurrentAcademicYear ( )
        {
            DateTime today = DateTime .Today;
            int startYear = today .Month >= 9 ? today .Year : today .Year - 1;
            return startYear + "-" + (startYear + 1);
        }

        private int CalculateCourseByGroupName (string groupName)
        {
            int admissionYear = TryGetAdmissionYear(groupName);
            int academicStartYear = ParseAcademicStartYear(CurrentAcademicYear);

            if ( admissionYear > 0 && academicStartYear > 0 )
            {
                int course = academicStartYear - admissionYear + 1;
                if ( course < 1 ) course = 1;
                if ( course > 4 ) course = 4;
                return course;
            }

            return 1;
        }

        private int CalculateSemesterForGroup (SelectableGenerationGroup group)
        {
            int course = group .Course .HasValue ? group .Course .Value : CalculateCourseByGroupName(group .Name);

            bool firstSemester = true;
            if ( SelectedGenerationPeriod != null )
                firstSemester = SelectedGenerationPeriod .SemesterNumber == 1;
            else
                firstSemester = DateTime .Today .Month >= 9 && DateTime .Today .Month <= 12;

            return firstSemester ? course * 2 - 1 : course * 2;
        }

        private int TryGetAdmissionYear (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) )
                return 0;

            for ( int i = 0 ; i < groupName .Length - 1 ; i++ )
            {
                if ( char .IsDigit(groupName[i]) && char .IsDigit(groupName[i + 1]) )
                {
                    string twoDigits = groupName .Substring(i , 2);
                    int value;
                    if ( int .TryParse(twoDigits , out value) )
                        return 2000 + value;
                }
            }

            return 0;
        }

        private int ParseAcademicStartYear (string academicYear)
        {
            if ( string .IsNullOrWhiteSpace(academicYear) || academicYear .Length < 4 )
                return 0;

            int value;
            if ( int .TryParse(academicYear .Substring(0 , 4) , out value) )
                return value;

            return 0;
        }

        private int NormalizeDayOfWeek (int dayOfWeek)
        {
            if ( dayOfWeek >= 1 && dayOfWeek <= 5 )
                return dayOfWeek;

            if ( dayOfWeek == 0 )
                return 7;

            return dayOfWeek;
        }

        private string NormalizeWeekType (string weekType)
        {
            if ( string .IsNullOrWhiteSpace(weekType) )
                return "Каждая";

            string value = weekType .Trim() .ToLowerInvariant();

            if ( value .Contains("нечет") || value .Contains("нечёт") || value .Contains("odd") )
                return "Нечетная";

            if ( value .Contains("чет") || value .Contains("чёт") || value .Contains("even") )
                return "Четная";

            return "Каждая";
        }

        private string GetDayName (int day)
        {
            switch ( day )
            {
                case 1: return "Понедельник";
                case 2: return "Вторник";
                case 3: return "Среда";
                case 4: return "Четверг";
                case 5: return "Пятница";
                default: return "";
            }
        }

        private string MakeVertical (string text)
        {
            if ( string .IsNullOrWhiteSpace(text) )
                return string .Empty;

            return string .Join("\n" , text .ToCharArray());
        }

        private string GetDepartmentColor (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) )
                return "#EEF2FF";

            string prefix = new string(groupName .TakeWhile(x => !char .IsDigit(x)) .ToArray()) .ToUpperInvariant();

            if ( prefix .Contains("ИС") ) return "#E0F2FE";
            if ( prefix .Contains("Д") ) return "#ECFDF5";
            if ( prefix .Contains("ПК") ) return "#FFF7ED";
            if ( prefix .Contains("СЗС") ) return "#F5F3FF";
            if ( prefix .Contains("Э") ) return "#FEF3C7";

            return "#EEF2FF";
        }
    }
}
