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
        public ObservableCollection<GenerationCourseGroupBlock> GroupCourseBlocks { get; set; }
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
            GroupCourseBlocks = new ObservableCollection<GenerationCourseGroupBlock>();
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

            // По умолчанию открываем 1 период.
            // Раньше период выбирался по текущей дате, поэтому весной автоматически вставал 4 период.
            SelectedGenerationPeriod = GenerationPeriods .FirstOrDefault(x => x .PeriodNumber == 1)
                ?? GenerationPeriods .FirstOrDefault();
        }

        private void LoadGroups ( )
        {
            Groups .Clear();

            var source = _service .GetGroups()
                .Select(x => new
                {
                    Group = x ,
                    Course = CalculateCourseByGroupName(x .Name)
                })
                .OrderBy(x => x .Course)
                .ThenBy(x => NormalizeGroupNameForSort(x .Group .Name))
                .ToList();

            foreach ( var item in source )
            {
                Groups .Add(new SelectableGenerationGroup
                {
                    Id = item .Group .Id ,
                    Name = item .Group .Name ,
                    Course = item .Course ,
                    IsSelected = true
                });
            }

            BuildGroupCourseBlocks();
        }

        private void BuildGroupCourseBlocks ( )
        {
            GroupCourseBlocks .Clear();

            foreach ( var courseGroup in Groups
                .GroupBy(x => x .Course .HasValue ? x .Course .Value : CalculateCourseByGroupName(x .Name))
                .OrderBy(x => x .Key) )
            {
                var block = new GenerationCourseGroupBlock
                {
                    Course = courseGroup .Key ,
                    Title = courseGroup .Key + " курс"
                };

                foreach ( var group in courseGroup .OrderBy(x => NormalizeGroupNameForSort(x .Name)) )
                    block .Groups .Add(group);

                GroupCourseBlocks .Add(block);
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

            foreach ( var group in selectedGroups .OrderBy(x => x .Course) .ThenBy(x => NormalizeGroupNameForSort(x .Name)) )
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
                .OrderBy(x => x .Course)
                .ThenBy(x => NormalizeGroupNameForSort(x .Name))
                .Select((group , index) => new CourseScheduleGroupHeader
                {
                    GroupId = group .Id ,
                    GroupName = group .Name ,
                    OrderNumber = index + 1 ,
                    DepartmentColor = GetDepartmentColor(group .Name)
                })
                .ToList();

            AddCombinedScheduleGrid(headers);
        }

        private void AddCombinedScheduleGrid (List<CourseScheduleGroupHeader> headers)
        {
            var grid = new MainScheduleGridView
            {
                Title = "Основное расписание: нечётная / чётная неделя" ,
                WeekType = "Combined" ,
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
                        var everyWeekLesson = FindLessonForCell(header .GroupName , day , lesson , "Каждая");
                        var oddLesson = FindLessonForCell(header .GroupName , day , lesson , "Нечетная");
                        var evenLesson = FindLessonForCell(header .GroupName , day , lesson , "Четная");

                        var cellView = BuildTemplateLessonCell(everyWeekLesson , oddLesson , evenLesson);

                        row .Cells .Add(new CourseScheduleLessonCell
                        {
                            GroupId = header .GroupId ,
                            GroupName = header .GroupName ,

                            // В этой таблице свойства используются как три зоны ячейки:
                            // SubjectName  — левый кабинет для нечётной недели,
                            // TeacherName  — центр ячейки: сокращённый предмет и преподаватель,
                            // RoomNumber   — правый кабинет для чётной недели.
                            SubjectName = cellView .OddRoomText ,
                            TeacherName = cellView .CenterText ,
                            RoomNumber = cellView .EvenRoomText ,
                            HasLesson = cellView .HasLesson
                        });
                    }

                    dayBlock .Rows .Add(row);
                }

                grid .Days .Add(dayBlock);
            }

            MainScheduleViews .Add(grid);
        }

        private GeneratedScheduleEntryDisplayItem FindLessonForCell (string groupName , int day , int lesson , string weekTypeKey)
        {
            return DetailEntries
                .Where(x => x .GroupName == groupName)
                .Where(x => NormalizeWeekType(x .WeekType) == weekTypeKey)
                .Where(x => NormalizeDayOfWeek(x .DayOfWeek) == day)
                .Where(x => x .LessonNumber == lesson)
                .OrderBy(x => x .ScheduleDate)
                .FirstOrDefault();
        }

        private ScheduleTemplateCellView BuildTemplateLessonCell (
            GeneratedScheduleEntryDisplayItem everyWeekLesson ,
            GeneratedScheduleEntryDisplayItem oddLesson ,
            GeneratedScheduleEntryDisplayItem evenLesson)
        {
            var result = new ScheduleTemplateCellView();

            if ( everyWeekLesson != null )
            {
                result .OddRoomText = everyWeekLesson .RoomNumber;
                result .EvenRoomText = everyWeekLesson .RoomNumber;
                result .CenterText = FormatLessonForTemplateCell(everyWeekLesson);
                result .HasLesson = true;
                return result;
            }

            bool hasOdd = oddLesson != null;
            bool hasEven = evenLesson != null;

            if ( !hasOdd && !hasEven )
                return result;

            result .OddRoomText = hasOdd ? oddLesson .RoomNumber : string .Empty;
            result .EvenRoomText = hasEven ? evenLesson .RoomNumber : string .Empty;

            if ( hasOdd && hasEven && IsSameLessonForDisplay(oddLesson , evenLesson) )
            {
                result .CenterText = FormatLessonForTemplateCell(oddLesson);
                result .HasLesson = true;
                return result;
            }

            result .CenterText = FormatOddEvenLessonForTemplateCell(oddLesson , evenLesson);
            result .HasLesson = !string .IsNullOrWhiteSpace(result .CenterText);

            return result;
        }

        private bool IsSameLessonForDisplay (GeneratedScheduleEntryDisplayItem first , GeneratedScheduleEntryDisplayItem second)
        {
            if ( first == null || second == null )
                return false;

            return string .Equals(first .SubjectName , second .SubjectName , StringComparison .OrdinalIgnoreCase)
                && string .Equals(first .TeacherName , second .TeacherName , StringComparison .OrdinalIgnoreCase)
                && string .Equals(first .RoomNumber , second .RoomNumber , StringComparison .OrdinalIgnoreCase);
        }

        private string FormatLessonForTemplateCell (GeneratedScheduleEntryDisplayItem item)
        {
            if ( item == null )
                return string .Empty;

            StringBuilder builder = new StringBuilder();

            string subject = GetShortSubjectName(item);
            if ( !string .IsNullOrWhiteSpace(subject) )
                builder .AppendLine(subject);

            string teacher = GetTeacherShortName(item .TeacherName);
            if ( !string .IsNullOrWhiteSpace(teacher) )
                builder .AppendLine(teacher);

            return builder .ToString() .Trim();
        }

        private string FormatOddEvenLessonForTemplateCell (GeneratedScheduleEntryDisplayItem oddLesson , GeneratedScheduleEntryDisplayItem evenLesson)
        {
            // Если пара стоит только на одной неделе, не выводим лишний символ "-".
            // Разделение через "/" показываем только тогда, когда в одной ячейке действительно
            // есть разные пары для нечётной и чётной недели.
            if ( oddLesson != null && evenLesson == null )
                return FormatLessonForTemplateCell(oddLesson);

            if ( oddLesson == null && evenLesson != null )
                return FormatLessonForTemplateCell(evenLesson);

            if ( oddLesson == null && evenLesson == null )
                return string .Empty;

            string oddSubject = GetShortSubjectName(oddLesson);
            string evenSubject = GetShortSubjectName(evenLesson);
            string oddTeacher = GetTeacherShortName(oddLesson .TeacherName);
            string evenTeacher = GetTeacherShortName(evenLesson .TeacherName);

            if ( string .IsNullOrWhiteSpace(oddSubject) ) oddSubject = string .Empty;
            if ( string .IsNullOrWhiteSpace(evenSubject) ) evenSubject = string .Empty;
            if ( string .IsNullOrWhiteSpace(oddTeacher) ) oddTeacher = string .Empty;
            if ( string .IsNullOrWhiteSpace(evenTeacher) ) evenTeacher = string .Empty;

            string subjects = oddSubject == evenSubject
                ? oddSubject
                : oddSubject + "/" + evenSubject;

            string teachers = oddTeacher == evenTeacher
                ? oddTeacher
                : oddTeacher + "/" + evenTeacher;

            if ( string .IsNullOrWhiteSpace(teachers) )
                return subjects .Trim();

            return (subjects + Environment .NewLine + teachers) .Trim();
        }

        private string GetShortSubjectName (GeneratedScheduleEntryDisplayItem item)
        {
            if ( item == null )
                return string .Empty;

            if ( !string .IsNullOrWhiteSpace(item .ShortSubjectName) )
                return item .ShortSubjectName .Trim();

            string index = (item .SubjectIndex ?? string .Empty) .Trim();
            string name = (item .SubjectName ?? string .Empty) .Trim();
            string value = (index + " " + name) .ToLowerInvariant();

            string byExactName = GetShortSubjectByExactName(name);
            if ( !string .IsNullOrWhiteSpace(byExactName) )
                return byExactName;

            string byKnownName = GetShortSubjectByKnownName(value);
            if ( !string .IsNullOrWhiteSpace(byKnownName) )
                return byKnownName;

            string byIndex = GetShortSubjectByIndex(index);
            if ( !string .IsNullOrWhiteSpace(byIndex) )
                return byIndex;

            return MakeAutoShortSubjectName(name);
        }

        private string GetShortSubjectByExactName (string subjectName)
        {
            if ( string .IsNullOrWhiteSpace(subjectName) )
                return string .Empty;

            string key = NormalizeSubjectKey(subjectName);

            var dictionary = new Dictionary<string , string>(StringComparer .OrdinalIgnoreCase)
            {
                { "01.07 информационные технологии в профессиональной деятельности" , "итпд" },
                { "01.08 правовое обеспечение профессиональной деятельности" , "попд" },
                { "архитектура аппаратных средств" , "аас" },
                { "архитектурное материаловедение" , "ам" },
                { "аудит" , "аудит" },
                { "базы данных" , "бд" },
                { "безопасность жизнедеятельности" , "бж" },
                { "безопасность работ в электроустановках" , "брэ" },
                { "биология" , "биолог." },
                { "бухгалтерская технология проведения и оформления инвентаризации" , "бтпо" },
                { "внедрение ис" , "вис" },
                { "внешнее электроснабжение промышленных и гражданских зданий" , "вэ" },
                { "внутреннее электроснабжение промышленных и гражданских зданий" , "вэпгз" },
                { "выполнение дизайнерских проектов в материале" , "вдп" },
                { "выполнение работ по профессии \"исполнитель художественно-оформительских работ\"" , "врп" },
                { "выполнение работ по профессии декоратор витрин" , "врпд" },
                { "выполнение работ по профессии кассир" , "врп" },
                { "выполнение работ по профессии маляр" , "УП.06.01" },
                { "выполнение работ по профессии монтажник каркасно-обшивных конструкций" , "УП.06.01" },
                { "выполнение работ по профессии наладчик технологического оборудования" , "врп" },
                { "выполнение работ по профессии облицовщик-плиточник" , "обл-плит." },
                { "выполнение работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врпсв" },
                { "выполнение работ по профессии слесарь по ремонту дорожно-строительных машин и тракторов" , "врпсл" },
                { "выполнение работ по профессии слесарь-ремонтник" , "врп" },
                { "выполнение работ по профессии фотограф" , "врпф" },
                { "выполнение работ по профессии чертежник-конструктор" , "врпч" },
                { "выполнение работ по профессии штукатур" , "штукатур" },
                { "выполнение работ по профессии электромонтажник по освещению и осветительным сетям" , "врп 2" },
                { "выполнение работ по профессии электромонтер по ремонту и обслуживанию электрооборудования" , "врп 1" },
                { "выполнение работ по рабочей профессии 18559 слесарь - ремонтник" , "врп" },
                { "выполнение работ по рабочей профессии «сварщик»" , "врп" },
                { "выполнение работ по рабочей профессии каменщик" , "каменщк" },
                { "выполнение работ по рабочей профессии маляр" , "врп" },
                { "выполнение работ по рабочей профессии монтажник каркасно-обшивных конструкций" , "мкок" },
                { "выполнение работ по рабочей профессии штукатур" , "врпш" },
                { "география" , "геогр." },
                { "гэк" , "гэк" },
                { "демонстрационный экзамен" , "ДЭ" },
                { "дизайн-проектирование" , "дп" },
                { "дискретная математика с элементами математической логики" , "дм" },
                { "документационное обеспечение управления" , "доу" },
                { "дп" , "дп" },
                { "дп экономика" , "дпэк" },
                { "ен.01 математика" , "мат." },
                { "ен.01 экологические основы природопользования" , "эоп" },
                { "ен.01 элементы высшей математики" , "эвм" },
                { "ен.02 дискретная математика с элементами математической логики" , "дм" },
                { "ен.02 информатика" , "инф." },
                { "ен.02 математика" , "мат." },
                { "ен.02 экологические основы" , "эо" },
                { "ен.02 экологические основы природопользования" , "эоп" },
                { "ен.03 информатика" , "инф." },
                { "ен.03 информационное обеспечение профессиональной деятельности" , "инф." },
                { "ен.03 теория вероятностей и математическая статистика" , "тв" },
                { "ен.03 экологические основы природопользования" , "эоп" },
                { "живопись с основами цветоведения" , "жоц п1" },
                { "изображение архитектурного замысла при проектировании" , "иаз" },
                { "инженерная графика" , "иг" },
                { "инженерно-техническая поддержка сопровождения ис" , "итпс" },
                { "инженерно-технические средства физической защиты объектов информатизации" , "итс" },
                { "иностранный язык" , "ин.яз." },
                { "иностранный язык в профессиональной деятельности" , "ин.яз." },
                { "инструментальные средства разработки программного обеспечения" , "исрпо" },
                { "информатика" , "инф." },
                { "информационное обеспечение профессиональной деятельности" , "инф." },
                { "информационные технологии" , "ит" },
                { "информационные технологии в профессиональной деятельности" , "итпд" },
                { "информационный технологии в профессиональной деятельности" , "итпд" },
                { "история" , "ист." },
                { "история архитектуры" , "иа" },
                { "история дизайна" , "ист. диз." },
                { "история изобразительного искусства" , "иии" },
                { "история россии" , "ист." },
                { "квалификационный экзамен" , "ПM.01.ЭК" },
                { "компьютерные сети" , "кс" },
                { "конструкции зданий и сооружений с элементами статики" , "кзс" },
                { "контроль качества проектной документации и внесение изменений" , "ккпд" },
                { "криптографические средства защиты информации" , "ксзи" },
                { "литература" , "лит." },
                { "математика" , "мат." },
                { "математические методы в профессиональной деятельности" , "ммпд" },
                { "математическое моделирование" , "мм" },
                { "материаловедение" , "мв" },
                { "мдк.01.01 дизайн-проектирование" , "дп" },
                { "мдк.01.01 монтаж и эксплуатация домовых силовых и слаботочных систем" , "мэс" },
                { "мдк.01.01 начальное архитектурное проектирование" , "нап" },
                { "мдк.01.01 операционные системы" , "ос" },
                { "мдк.01.01 организация и осуществление монтажных работ промышленного (технологического) оборудования" , "омрпо" },
                { "мдк.01.01 организация технического обслуживания и текущего ремонта подъемно-транспортных, строительных, дорожных машин и оборудования" , "ототр" },
                { "мдк.01.01 основы строительного производства" , "осп" },
                { "мдк.01.01 осуществление монтажных работ промышленного оборудования" , "омрпо" },
                { "мдк.01.01 практические основы бухгалтерского учета активов организации" , "поб" },
                { "мдк.01.01 проектирование зданий и сооружений" , "пзс" },
                { "мдк.01.01 техническая эксплуатация дорог и дорожных сооружений" , "тэд" },
                { "мдк.01.01 технология сварочных работ" , "тср" },
                { "мдк.01.01 электрические машины" , "эм" },
                { "мдк.01.02 базы данных" , "бд" },
                { "мдк.01.02 основное оборудование для производства сварных конструкций" , "опск" },
                { "мдк.01.02 основы градостроительного проектирования с элементами благоустройства" , "огп" },
                { "мдк.01.02 основы проектной и компьютерной графики" , "опкг" },
                { "мдк.01.02 осуществление пусконаладочных работ промышленного (технологического) оборудования" , "опрпо" },
                { "мдк.01.02 осуществление пусконаладочных работ промышленного оборудования" , "опрпо" },
                { "мдк.01.02 проект производства работ" , "ппр" },
                { "мдк.01.02 ремонт подъемно-транспортных, строительных. дорожных машин и оборудования" , "рмо" },
                { "мдк.01.02 технология производства неметаллических строительных изделий и конструкций" , "тпнсик" },
                { "мдк.01.02 электрооборудование промышленных и гражданских зданий" , "эпгз" },
                { "мдк.01.03 конструкции зданий и сооружений с элементами статики" , "кзс" },
                { "мдк.01.03 методы расчета основных технико-экономических показателей проектирования" , "мротэп" },
                { "мдк.01.03 начальное архитектурное проектирование" , "нап" },
                { "мдк.01.03 сети и системы передачи информации" , "сспи" },
                { "мдк.01.03 технологическое и диагностическое оборудование по техническому обслуживанию и ремонту подъемно-транспортных, строительных, дорожных машин и оборудования" , "тдо" },
                { "мдк.01.03 эксплуатация и ремонт электрооборудования промышленных и гражданских зданий" , "эр" },
                { "мдк.01.04 основы градостроительного проектирования с элементами благоустройства" , "огп" },
                { "мдк.01.04 эксплуатация автоматизированных (информационных) систем в защищенном исполнении" , "эас" },
                { "мдк.01.05 конструкции зданий и сооружений с элементами статики" , "кзс" },
                { "мдк.01.05 эксплуатация компьютерных сетей" , "экс" },
                { "мдк.02.01 выполнение дизайнерских проектов в материале" , "вдп" },
                { "мдк.02.01 изображение архитектурного замысла при проектировании" , "иаз" },
                { "мдк.02.01 монтаж электрооборудования промышленных и гражданских зданий" , "мэо" },
                { "мдк.02.01 организация технологических процессов при строительстве, эксплуатации и реконструкции строительных объектов" , "отпс" },
                { "мдк.02.01 основы расчета и проектирования сварных конструкций" , "орпск" },
                { "мдк.02.01 планирование процесса архитектурного проектирования" , "ппап" },
                { "мдк.02.01 практические основы бухгалтерского учета источников формирования активов организации" , "побуиф" },
                { "мдк.02.01 программные и программно-аппаратные средства защиты информации" , "ппас" },
                { "мдк.02.01 тепловые процессы при производстве неметаллических изделий и конструкций" , "тп" },
                { "мдк.02.01 техническое обслуживание и диагностика промышленного (технологического) промышленного оборудования" , "тодпо" },
                { "мдк.02.01 техническое обслуживание промышленного оборудования" , "топо" },
                { "мдк.02.01 технология разработки программного обеспечения" , "трпо" },
                { "мдк.02.01 устройство автомобилей, тракторов и их составных частей" , "уат" },
                { "мдк.02.01 эксплуатация и обслуживание линий электропередач" , "лэ" },
                { "мдк.02.02 бухгалтерская технология проведения и оформления инвентаризации" , "бтпо" },
                { "мдк.02.02 внутреннее электроснабжение промышленных и гражданских зданий" , "вэпгз" },
                { "мдк.02.02 инструментальные средства разработки программного обеспечения" , "исрпо" },
                { "мдк.02.02 криптографические средства защиты информации" , "ксзи" },
                { "мдк.02.02 объемно-пространственная композиция с элементами макетирования" , "опк" },
                { "мдк.02.02 основы конструкторско-технологического обеспечения дизайна" , "октод" },
                { "мдк.02.02 основы проектирования технологических процессов" , "оптп" },
                { "мдк.02.02 основы строительного производства" , "осп" },
                { "мдк.02.02 управление ремонтом промышленного оборудования и контроль над ним" , "урпо" },
                { "мдк.02.02 устройство подъемно-транспортных, строительных, дорожных машин и оборудования" , "уптм" },
                { "мдк.02.02 учёт и контроль технологических процессов" , "уктп" },
                { "мдк.02.02 эксплуатация теплотехнического оборудования производства неметаллических строительных изделий и конструкций" , "это" },
                { "мдк.02.03 контроль качества проектной документации и внесение изменений" , "ккпд" },
                { "мдк.02.03 математическое моделирование" , "мм" },
                { "мдк.02.03 наладка электрооборудования" , "нэо" },
                { "мдк.02.03 организация работы и управление подразделением организации" , "оруп" },
                { "мдк.02.03 организация технического обслуживания и текущего ремонта подъемно-транспортных, строительных, дорожных машин и оборудования" , "ото" },
                { "мдк.02.04 ремонт подъемно-транспортных, строительных. дорожных машин и оборудования" , "рптс" },
                { "мдк.03.01 внешнее электроснабжение промышленных и гражданских зданий" , "вэ" },
                { "мдк.03.01 выполнение работ по профессии маляр" , "врп" },
                { "мдк.03.01 выполнение работ по профессии фотограф" , "врпф" },
                { "мдк.03.01 моделирование и анализ программного обеспечения" , "мапо" },
                { "мдк.03.01 монтаж и эксплуатация осветительных сетей и светильников" , "мэосс" },
                { "мдк.03.01 организация работы и управление подразделением организации" , "оруп" },
                { "мдк.03.01 организация расчетов с бюджетом и внебюджетными фондами" , "орбвф" },
                { "мдк.03.01 организация ремонтных работ и техническая диагностика промышленного (технологического) оборудования" , "омр" },
                { "мдк.03.01 организация ремонтных работ по промышленному оборудованию" , "оррпо" },
                { "мдк.03.01 основы автоматизации технологических процессов и производства неметаллических строительных изделий и конструкций" , "оатп" },
                { "мдк.03.01 основы стандартизации сертификации и метрологии" , "оссм" },
                { "мдк.03.01 техническая защита информации" , "тзи" },
                { "мдк.03.01 техническая эксплуатация дорог и дорожных сооружений" , "тэд" },
                { "мдк.03.01 управление деятельностью структурных подразделений при выполнении строительно-монтажных работ, эксплуатации и реконструкции зданий и сооружений" , "уд 1" },
                { "мдк.03.01 формы и методы контроля качества металлов и сварных конструкций" , "фмк" },
                { "мдк.03.02 инженерно-технические средства физической защиты объектов информатизации" , "итс" },
                { "мдк.03.02 монтаж, наладка и эксплуатация электрических сетей" , "мнэс" },
                { "мдк.03.02 монтаж, наладка и эксплуатация электрооборудования" , "мнэ" },
                { "мдк.03.02 организация монтажных работ по промышленному оборудованию" , "омр" },
                { "мдк.03.02 основы управления качеством" , "оук" },
                { "мдк.03.02 управление проектами" , "уп" },
                { "мдк.03.03 организация наладочных работ по промышленному оборудованию" , "онрпо" },
                { "мдк.03.03 проектирование осветительных сетей промышленных и гражданских зданий" , "пос" },
                { "мдк.04.01 выполнение работ по профессии наладчик технологического оборудования" , "врп" },
                { "мдк.04.01 выполнение работ по профессии слесарь по ремонту дорожно-строительных машин и тракторов" , "врпсл" },
                { "мдк.04.01 выполнение работ по профессии слесарь-ремонтник" , "врп" },
                { "мдк.04.01 выполнение работ по профессии чертежник-конструктор" , "врпч" },
                { "мдк.04.01 выполнение работ по рабочей профессии 18559 слесарь - ремонтник" , "врп" },
                { "мдк.04.01 организация деятельности электромонтажной организации" , "одэо" },
                { "мдк.04.01 основы менеджмента" , "менедж." },
                { "мдк.04.01 основы организации и планирования производственных работ на сварочном участке" , "ооппр" },
                { "мдк.04.01 ресурсосберегающие и нанотехнологии в производстве неметаллических строительных изделий и конструкций" , "рнт" },
                { "мдк.04.01 снабжение производства заготовками, запасными частями, расходными материалами" , "снабж." },
                { "мдк.04.01 специальные технологии (слесарь по ремонту дорожных машин)" , "ст" },
                { "мдк.04.01 технология составления бухгалтерской отчетности" , "тсбо" },
                { "мдк.04.01 эксплуатация зданий" , "эз" },
                { "мдк.04.02 основы анализа бухгалтерской отчетности" , "оабо" },
                { "мдк.04.02 реконструкция зданий" , "рз" },
                { "мдк.04.02 экономика организации" , "эо" },
                { "мдк.05.01 выполнение работ по профессии \"исполнитель художественно-оформительских работ\"" , "врп" },
                { "мдк.05.01 выполнение работ по профессии декоратор витрин" , "врпд" },
                { "мдк.05.01 выполнение работ по профессии кассир" , "врп" },
                { "мдк.05.01 выполнение работ по профессии облицовщик-плиточник" , "обл-плит." },
                { "мдк.05.01 выполнение работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врпсв" },
                { "мдк.05.01 выполнение работ по профессии штукатур" , "штукатур" },
                { "мдк.05.01 выполнение работ по профессии электромонтер по ремонту и обслуживанию электрооборудования" , "врп 1" },
                { "мдк.05.01 выполнение работ по рабочей профессии «сварщик»" , "врп" },
                { "мдк.05.01 выполнение работ по рабочей профессии каменщик" , "каменщк" },
                { "мдк.05.01 выполнение работ по рабочей профессии маляр" , "врп" },
                { "мдк.05.01 осуществление работ по профессии слесарь-ремонтник" , "орп сл" },
                { "мдк.05.01 проектирование и дизайн информационных систем" , "пдис" },
                { "мдк.05.01 профессионально-ориентированная подготовка" , "поп" },
                { "мдк.05.01 технология выполнения работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врпс" },
                { "мдк.05.01 формовщик изделий,конструкций и строительных материалов" , "фикс" },
                { "мдк.05.02 выполнение работ по профессии фотограф" , "врпф" },
                { "мдк.05.02 выполнение работ по профессии электромонтажник по освещению и осветительным сетям" , "врп 2" },
                { "мдк.05.02 модуль по освоению компетенций цифровой экономики" , "цэ" },
                { "мдк.05.02 осуществление работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врп св" },
                { "мдк.05.02 разработка кода информационных систем" , "ркис" },
                { "мдк.05.03 тестирование информационных систем" , "тис" },
                { "мдк.06.01 внедрение ис" , "вис" },
                { "мдк.06.01 выполнение работ по профессии монтажник каркасно-обшивных конструкций" , "мкок" },
                { "мдк.06.01 выполнение работ по рабочей профессии монтажник каркасно-обшивных конструкций" , "мкок" },
                { "мдк.06.01 выполнение работ по рабочей профессии штукатур" , "врпш" },
                { "мдк.06.01 технология выполнения работ по профессии резчик ручной кислородной резки" , "врпр" },
                { "мдк.06.01.выполнение работ по профессии маляр" , "маляр" },
                { "мдк.06.02 инженерно-техническая поддержка сопровождения ис" , "итпс" },
                { "мдк.06.02 модуль по освоению компетенций цифровой экономики" , "цэ" },
                { "мдк.06.03 устройство и функционирование информационной системы" , "уфис" },
                { "мдк.07.01 выполнение работ по рабочей профессии монтажник каркасно-обшивных конструкций" , "врп мкок" },
                { "мдк.07.01 управление и автоматизация баз данных" , "уабд" },
                { "мдк.07.02 сертификация информационных систем" , "сис" },
                { "менеджмент" , "менедж." },
                { "менеджмент в профессиональной деятельности" , "менедж." },
                { "методы расчета основных технико-экономических показателей проектирования" , "мротэп" },
                { "метрология и стандартизация" , "метр." },
                { "метрология, стандартизация и сертификация" , "метр." },
                { "метрология, стандартизация и сертификация продукции" , "метр." },
                { "моделирование и анализ программного обеспечения" , "мапо" },
                { "модуль по освоению компетенций цифровой экономики" , "цэ" },
                { "монтаж и эксплуатация домовых силовых и слаботочных систем" , "мэс" },
                { "монтаж и эксплуатация осветительных сетей и светильников" , "мэосс" },
                { "монтаж электрооборудования промышленных и гражданских зданий" , "мэо" },
                { "монтаж, наладка и эксплуатация электрических сетей" , "мнэс" },
                { "монтаж, наладка и эксплуатация электрооборудования" , "мнэ" },
                { "наладка электрооборудования" , "нэо" },
                { "налоги и налогообложение" , "налоги" },
                { "начальное архитектурное проектирование" , "нап" },
                { "начертательная геометрия" , "нг" },
                { "нормоконтроль" , "нконтр" },
                { "обработка металлов резанием, станки и инструменты" , "омрс" },
                { "обществознание" , "общ." },
                { "общие сведения об инженерных системах" , "ис" },
                { "объемно-пространственная композиция с элементами макетирования" , "опк" },
                { "огсэ.01 основы философии" , "оф" },
                { "огсэ.02 история" , "ист." },
                { "огсэ.03 иностранный язык" , "ин.яз." },
                { "огсэ.03 иностранный язык в профессиональной деятельности" , "ин.яз." },
                { "огсэ.04 иностранный язык" , "ин.яз." },
                { "огсэ.04 иностранный язык в профессиональной деятельности" , "ин.яз." },
                { "огсэ.04 физическая культура" , "физ-ра" },
                { "огсэ.04 физическая культура / адаптивная физическая культура" , "физ-ра" },
                { "огсэ.05 психология общения" , "псих." },
                { "огсэ.05 психология общения / психология личности и профессиональное самоопределение" , "псих." },
                { "огсэ.05 физическая культура" , "физ-ра" },
                { "оод.01 русский язык" , "русск." },
                { "оод.02 литература" , "лит." },
                { "оод.03 математика" , "мат." },
                { "оод.04 иностранный язык" , "ин.яз." },
                { "оод.05 информатика" , "инф." },
                { "оод.06 физика" , "физ." },
                { "оод.07 химия" , "хим." },
                { "оод.08 биология" , "биолог." },
                { "оод.09 история" , "ист." },
                { "оод.10 обществознание" , "общ." },
                { "оод.11 география" , "геогр." },
                { "оод.12 физическая культура" , "физ-ра" },
                { "оод.13 основы безопасности и защиты родины" , "обзр" },
                { "оод.14 основы проектной деятельности" , "опд" },
                { "оп. 01.07 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп. 01.08 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.01 инженерная графика" , "иг" },
                { "оп.01 информационный технологии в профессиональной деятельности" , "итпд" },
                { "оп.01 материаловедение" , "мв" },
                { "оп.01 операционные системы и среды" , "осс" },
                { "оп.01 экономика организации" , "эо" },
                { "оп.01.01 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.01.11 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.02 архитектура аппаратных средств" , "аас" },
                { "оп.02 инженерная графика" , "иг" },
                { "оп.02 материаловедение" , "мв" },
                { "оп.02 начертательная геометрия" , "нг" },
                { "оп.02 охрана труда" , "от" },
                { "оп.02 статистика" , "стат." },
                { "оп.02 техническая механика" , "тех. мех." },
                { "оп.02 финансы, денежное обращение и кредит" , "фдок" },
                { "оп.02 экономика организации" , "эо" },
                { "оп.02 электротехника" , "элт" },
                { "оп.02.01 основы экономики организации" , "оэ" },
                { "оп.02.02 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.02.03 менеджмент" , "менедж." },
                { "оп.03 информационные технологии" , "ит" },
                { "оп.03 налоги и налогообложение" , "налоги" },
                { "оп.03 основы экономики организации" , "оэо" },
                { "оп.03 основы электроники" , "оэ" },
                { "оп.03 основы электротехники" , "элт" },
                { "оп.03 рисунок и живопись" , "рж" },
                { "оп.03 рисунок с основами перспективы" , "роп п1" },
                { "оп.03 техническая механика" , "тех. мех." },
                { "оп.03 электротехника и основы электронной техники" , "элт" },
                { "оп.03 электротехника и электроника" , "элт" },
                { "оп.04 живопись с основами цветоведения" , "жоц п1" },
                { "оп.04 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.04 история архитектуры" , "иа" },
                { "оп.04 материаловедение" , "мв" },
                { "оп.04 метрология, стандартизация и сертификация продукции" , "метр." },
                { "оп.04 основы алгоритмизации и программирования" , "оап" },
                { "оп.04 основы бухгалтерского учета" , "обу" },
                { "оп.04 основы геодезии" , "ог" },
                { "оп.04 основы электротехники" , "элт" },
                { "оп.05 аудит" , "аудит" },
                { "оп.05 инженерная графика" , "иг" },
                { "оп.05 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.05 история дизайна" , "ист. диз." },
                { "оп.05 метрология и стандартизация" , "метр." },
                { "оп.05 общие сведения об инженерных системах" , "ис" },
                { "оп.05 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.05 типология зданий" , "тз" },
                { "оп.05 экономика и управление" , "эу" },
                { "оп.05 электрические измерения" , "эи" },
                { "оп.05 электротехника и основы электроники" , "элт" },
                { "оп.06 архитектурное материаловедение" , "ам" },
                { "оп.06 безопасность жизнедеятельности" , "бж" },
                { "оп.06 документационное обеспечение управления" , "доу" },
                { "оп.06 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.06 история изобразительного искусства" , "иии" },
                { "оп.06 обработка металлов резанием, станки и инструменты" , "омрс" },
                { "оп.06 основы автоматики и элементы систем автоматического управления" , "оа" },
                { "оп.06 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.06 техническая механика" , "тех. мех." },
                { "оп.07 безопасность жизнедеятельности" , "бж" },
                { "оп.07 безопасность работ в электроустановках" , "брэ" },
                { "оп.07 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.07 материаловедение" , "мв" },
                { "оп.07 основы геодезии" , "ог" },
                { "оп.07 основы предпринимательской деятельности" , "опд" },
                { "оп.07 охрана труда и бережливое производство" , "отбп" },
                { "оп.07 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.07 экономика организации" , "эо" },
                { "оп.07 экономика отрасли" , "эо" },
                { "оп.08 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.08 математические методы в профессиональной деятельности" , "ммпд" },
                { "оп.08 основы менеджмента и маркетинга" , "менедж." },
                { "оп.08 основы предпринимательской деятельности" , "опд" },
                { "оп.08 основы проектирования баз данных" , "опбд" },
                { "оп.08 основы экономики архитектурного проектирования" , "оэап" },
                { "оп.08 охрана труда" , "от" },
                { "оп.08 правовое обеспечение профессиональной деятельности" , "попд" },
                { "оп.08 техническая механика" , "тех.   мех." },
                { "оп.08 электротехника и электроника" , "элт" },
                { "оп.09 безопасность жизнедеятельности" , "бж" },
                { "оп.09 безопасность работ в электроустановках" , "брэ" },
                { "оп.09 информационные технологии в профессиональной деятельности" , "итпд" },
                { "оп.09 метрология, стандартизация и сертификация" , "метр." },
                { "оп.09 охрана труда" , "от" },
                { "оп.09 охрана труда и промышленная безопасность" , "отпб" },
                { "оп.09 стандартизация, сертификация и техническое документоведение" , "сстд" },
                { "оп.09 цифровая экономика" , "цэ" },
                { "оп.09 эксплуатационные материалы" , "эм" },
                { "оп.09 элементы сапр в профессиональной деятельности" , "сапр" },
                { "оп.10 безопасность жизнедеятельности" , "бж" },
                { "оп.10 основы геодезии" , "ог" },
                { "оп.10 основы менеджмента в электроэнергетике" , "менедж." },
                { "оп.10 основы экономичсекой теории" , "оэт" },
                { "оп.10 технологические процессы в машиностроении" , "тех. проц." },
                { "оп.10 цифровая экономика" , "цэ" },
                { "оп.10 численные методы" , "чм" },
                { "оп.10 экономика отрасли" , "эо" },
                { "оп.11 компьютерные сети" , "кс" },
                { "оп.11 цифровая экономика" , "цэ" },
                { "оп.11 эргономика" , "эрг." },
                { "оп.12 менеджмент в профессиональной деятельности" , "менедж." },
                { "оп.13 документационное обеспечение управления" , "доу" },
                { "оп.14 правовое обеспечение профессиональной деятельности" , "попд" },
                { "операционные системы" , "ос" },
                { "операционные системы и среды" , "осс" },
                { "организация деятельности электромонтажной организации" , "одэо" },
                { "организация и осуществление монтажных работ промышленного (технологического) оборудования" , "омрпо" },
                { "организация монтажных работ по промышленному оборудованию" , "омр" },
                { "организация наладочных работ по промышленному оборудованию" , "онрпо" },
                { "организация работы и управление подразделением организации" , "оруп" },
                { "организация расчетов с бюджетом и внебюджетными фондами" , "орбвф" },
                { "организация ремонтных работ и техническая диагностика промышленного (технологического) оборудования" , "омр" },
                { "организация ремонтных работ по промышленному оборудованию" , "оррпо" },
                { "организация технического обслуживания и текущего ремонта подъемно-транспортных, строительных, дорожных машин и оборудования" , "ототр" },
                { "организация технологических процессов при строительстве, эксплуатации и реконструкции строительных объектов" , "отпс" },
                { "основное оборудование для производства сварных конструкций" , "опск" },
                { "основы автоматизации технологических процессов и производства неметаллических строительных изделий и конструкций" , "оатп" },
                { "основы автоматики и элементы систем автоматического управления" , "оа" },
                { "основы алгоритмизации и программирования" , "оап" },
                { "основы анализа бухгалтерской отчетности" , "оабо" },
                { "основы безопасности и защиты родины" , "обзр" },
                { "основы бережливого производства" , "обп" },
                { "основы бухгалтерского учета" , "обу" },
                { "основы геодезии" , "ог" },
                { "основы градостроительного проектирования с элементами благоустройства" , "огп" },
                { "основы конструкторско-технологического обеспечения дизайна" , "октод" },
                { "основы менеджмента" , "менедж." },
                { "основы менеджмента в электроэнергетике" , "менедж." },
                { "основы менеджмента и маркетинга" , "менедж." },
                { "основы организации и планирования производственных работ на сварочном участке" , "ооппр" },
                { "основы предпринимательской деятельности" , "опд" },
                { "основы проектирования баз данных" , "опбд" },
                { "основы проектирования технологических процессов" , "оптп" },
                { "основы проектной деятельности" , "опд" },
                { "основы проектной и компьютерной графики" , "опкг" },
                { "основы расчета и проектирования сварных конструкций" , "орпск" },
                { "основы стандартизации сертификации и метрологии" , "оссм" },
                { "основы строительного производства" , "осп" },
                { "основы управления качеством" , "оук" },
                { "основы философии" , "оф" },
                { "основы финансовой грамотности" , "офг" },
                { "основы экономики архитектурного проектирования" , "оэап" },
                { "основы экономики организации" , "оэ" },
                { "основы экономичсекой теории" , "оэт" },
                { "основы электроники" , "оэ" },
                { "основы электротехники" , "элт" },
                { "осуществление монтажных работ промышленного оборудования" , "омрпо" },
                { "осуществление пусконаладочных работ промышленного (технологического) оборудования" , "опрпо" },
                { "осуществление пусконаладочных работ промышленного оборудования" , "опрпо" },
                { "осуществление работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врп св" },
                { "осуществление работ по профессии слесарь-ремонтник" , "орп сл" },
                { "охрана труда" , "от" },
                { "охрана труда и бережливое производство" , "отбп" },
                { "охрана труда и промышленная безопасность" , "отпб" },
                { "пm.01.эк квалификационный экзамен" , "ПM.01.ЭК" },
                { "пm.01.эк экзамен по модулю" , "ПM.01.ЭК" },
                { "пm.02.эк квалификационный экзамен" , "ПM.02.ЭК" },
                { "пm.02.эк экзамен по модулю" , "ПM.02.ЭК" },
                { "пm.03.эк квалификационный экзамен" , "ПM.03.ЭК" },
                { "пm.03.эк экзамен по модулю" , "ПM.03.ЭК" },
                { "пm.04.эк квалификационный экзамен" , "ПM.04.ЭК" },
                { "пm.04.эк экзамен по модулю" , "ПM.04.ЭК" },
                { "пm.05.эк экзамен по модулю" , "ПM.05.ЭК" },
                { "пm.06.эк экзамен по модулю" , "ПM.06.ЭК" },
                { "пm.07.эк экзамен по модулю" , "ПM.07.ЭК" },
                { "планирование процесса архитектурного проектирования" , "ппап" },
                { "пм.01 экзамен по модулю" , "ПМ.01" },
                { "пм.02 экзамен по модулю" , "ПМ.02" },
                { "пм.03 экзамен по модулю" , "ПМ.03" },
                { "пм.04 экзамен по модулю" , "ПМ.04" },
                { "пм.05 экзамен по модулю" , "ПМ.05" },
                { "пм.06 экзамен по модулю" , "ПМ.06" },
                { "пмд.06.06.01 резчик ручной кислородной резки" , "рез." },
                { "правовое обеспечение профессиональной деятельности" , "попд" },
                { "практика арматурная" , "УП.01.04" },
                { "практика кирпичная кладка" , "УП.01.05" },
                { "практика отсм" , "УП.01.01" },
                { "практика по в проектированию зданий и сооружений" , "УП.01.01" },
                { "практика по выполнению работ по профессии каменщик" , "УП.05.01" },
                { "практика по выполнению работ по профессии маляр" , "УП.05.01" },
                { "практика по выполнению работ по профессии монтажник" , "УП.05.01" },
                { "практика по выполнению работ по профессии облицовщик-плиточник" , "УП.05.01" },
                { "практика по выполнению работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "УП.05.01" },
                { "практика по выполнению работ по профессии штукатур" , "УП.05.01" },
                { "практика по выполнению работ по ремонту, дорожно-строительных машин (по профессии слесарь по ремонту дорожно-строительных машин и тракторов)" , "УП.04.01" },
                { "практика по выполнению работ формовщика изделий,конструкций и строительных материалов" , "УП.05.01" },
                { "практика по монтажу промышленного оборудования и пусконаладочным работам" , "УП.01.01" },
                { "практика по организации видов работ при эксплуатации и реконструкции строительных объектов" , "УП.04.01" },
                { "практика по организации деятельности структурных подразделений при выполнении строительно-монтажных работ, эксплуатации и реконструкции зданий и сооружений" , "УП.03.01" },
                { "практика по организации деятельности электромонтажного подразделения" , "УП.04.01" },
                { "практика по организации и управлению подразделением организации" , "УП.02.01" },
                { "практика по организации то и ремонту промышленного оборудования" , "УП.02.01" },
                { "практика по организации то, эксплуатации промышленного оборудования" , "УП.02.01" },
                { "практика по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "УП.05.01" },
                { "практика по профессии слесарь-ремонтник" , "УП.05.01" },
                { "практика по техническому анализу и контролю производства" , "УП.01.03" },
                { "практика по то и ремонту дорожных машин" , "УП.01.01" },
                { "практика сварочная" , "УП.01.02" },
                { "практика слесарная" , "УП.01.02" },
                { "практика электромеханическая" , "УП.05.02" },
                { "практика электромонтажная" , "УП.01.02" },
                { "практические основы бухгалтерского учета активов организации" , "поб" },
                { "практические основы бухгалтерского учета источников формирования активов организации" , "побуиф" },
                { "преддипломная практика" , "пдп" },
                { "председатель гэк" , "председатель" },
                { "программные и программно-аппаратные средства защиты информации" , "ппас" },
                { "проект производства работ" , "ппр" },
                { "проектирование зданий и сооружений" , "пзс" },
                { "проектирование и дизайн информационных систем" , "пдис" },
                { "проектирование осветительных сетей промышленных и гражданских зданий" , "пос" },
                { "производственная практика" , "ПП" },
                { "профессионально-ориентированная подготовка" , "поп" },
                { "психология общения" , "псих." },
                { "психология общения / психология личности и профессиональное самоопределение" , "псих." },
                { "работ по профессии маляр" , "маляр" },
                { "разработка кода информационных систем" , "ркис" },
                { "резчик ручной кислородной резки" , "рез." },
                { "реконструкция зданий" , "рз" },
                { "ремонт подъемно-транспортных, строительных. дорожных машин и оборудования" , "рмо" },
                { "ресурсосберегающие и нанотехнологии в производстве неметаллических строительных изделий и конструкций" , "рнт" },
                { "рецензия" , "рецензия" },
                { "рисунок и живопись" , "рж" },
                { "рисунок с основами перспективы" , "роп п1" },
                { "русский язык" , "русск." },
                { "сг.01 история россии" , "ист." },
                { "сг.02 иностранный язык в профессиональной деятельности" , "ин.яз." },
                { "сг.03 безопасность жизнедеятельности" , "бж" },
                { "сг.04 физическая культура" , "физ-ра" },
                { "сг.04 физическая культура / адаптивная физическая культура" , "физ-ра" },
                { "сг.05 основы финансовой грамотности" , "офг" },
                { "сг.06 основы бережливого производства" , "обп" },
                { "сг.06 основы философии" , "оф" },
                { "сг.07 психология общения" , "псих." },
                { "сг.07 психология общения / психология личности и профессиональное самоопределение" , "псих." },
                { "сг.08 основы философии" , "оф" },
                { "секретарь гэк" , "сгэк" },
                { "сертификация информационных систем" , "сис" },
                { "сети и системы передачи информации" , "сспи" },
                { "слесарная практика" , "УП.05.01" },
                { "снабжение производства заготовками, запасными частями, расходными материалами" , "снабж." },
                { "специальные технологии (слесарь по ремонту дорожных машин)" , "ст" },
                { "стандартизация, сертификация и техническое документоведение" , "сстд" },
                { "статистика" , "стат." },
                { "теория вероятностей и математическая статистика" , "тв" },
                { "тепловые процессы при производстве неметаллических изделий и конструкций" , "тп" },
                { "тестирование информационных систем" , "тис" },
                { "техническая защита информации" , "тзи" },
                { "техническая механика" , "тех. мех." },
                { "техническая эксплуатация дорог и дорожных сооружений" , "тэд" },
                { "техническое обслуживание и диагностика промышленного (технологического) промышленного оборудования" , "тодпо" },
                { "техническое обслуживание промышленного оборудования" , "топо" },
                { "технологические процессы в машиностроении" , "тех. проц." },
                { "технологическое и диагностическое оборудование по техническому обслуживанию и ремонту подъемно-транспортных, строительных, дорожных машин и оборудования" , "тдо" },
                { "технология выполнения работ по профессии резчик ручной кислородной резки" , "врпр" },
                { "технология выполнения работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "врпс" },
                { "технология производства неметаллических строительных изделий и конструкций" , "тпнсик" },
                { "технология разработки программного обеспечения" , "трпо" },
                { "технология сварочных работ" , "тср" },
                { "технология составления бухгалтерской отчетности" , "тсбо" },
                { "типология зданий" , "тз" },
                { "уп.01.01 практика отсм" , "УП.01.01" },
                { "уп.01.01 практика по в проектированию зданий и сооружений" , "УП.01.01" },
                { "уп.01.01 практика по монтажу промышленного оборудования и пусконаладочным работам" , "УП.01.01" },
                { "уп.01.01 практика по то и ремонту дорожных машин" , "УП.01.01" },
                { "уп.01.01 практика слесарная" , "УП.01.01" },
                { "уп.01.01 учебная практика \"акварельная\"" , "УП.01.01" },
                { "уп.01.01 учебная практика по архитектурной графике" , "УП.01.01" },
                { "уп.01.01 учебная практика по разработке художественно-конструкторских (дизайнерских) проектов промышленной продукции, предметно-пространственных комплексов" , "УП.01.01" },
                { "уп.01.01 учебная практика по эксплуатации автоматизированных (информационных) систем в защищённом исполнении" , "УП.01.01" },
                { "уп.01.02 практика сварочная" , "УП.01.02" },
                { "уп.01.02 практика слесарная" , "УП.01.02" },
                { "уп.01.02 практика электромонтажная" , "УП.01.02" },
                { "уп.01.02 учебная практика \"акварельная\"" , "УП.01.02" },
                { "уп.01.03 практика по техническому анализу и контролю производства" , "УП.01.03" },
                { "уп.01.03 учебная практика по информационным компьютерным технологиям" , "УП.01.03" },
                { "уп.01.03 учебная практика по общестроительным работам" , "УП.01.03" },
                { "уп.01.04 практика арматурная" , "УП.01.04" },
                { "уп.01.05 практика кирпичная кладка" , "УП.01.05" },
                { "уп.01.05 учебная практика \" выполнение макета малоэтажного жилого дома и общественного здания\"" , "УП.01.05" },
                { "уп.01.06 учебная практика по общестроительным работам" , "УП.01.06" },
                { "уп.02.01 практика по организации и управлению подразделением организации" , "УП.02.01" },
                { "уп.02.01 практика по организации то и ремонту промышленного оборудования" , "УП.02.01" },
                { "уп.02.01 практика по организации то, эксплуатации промышленного оборудования" , "УП.02.01" },
                { "уп.02.01 практика по то и ремонту дорожных машин" , "УП.02.01" },
                { "уп.02.01 практика сварочная" , "УП.02.01" },
                { "уп.02.01 учебная практика \"обмерная\"" , "УП.02.01" },
                { "уп.02.01 учебная практика по архитектурной графике" , "УП.02.01" },
                { "уп.02.01 учебная практика по геодезии" , "УП.02.01" },
                { "уп.02.01 учебная практика по защите информации в автоматизированных системах программными и программно-аппаратными средствами" , "УП.02.01" },
                { "уп.02.01 учебная практика по осуществлению интеграции программных модулей" , "УП.02.01" },
                { "уп.02.01 учебная практика по техническому исполнению художественно-конструкторских (дизайнерских) проектов в материале" , "УП.02.01" },
                { "уп.02.01 учебная практика электромеханическая" , "УП.02.01" },
                { "уп.02.02 учебная практика \"обмерная\"" , "УП.02.02" },
                { "уп.02.02 учебная практика геодезическая" , "УП.02.02" },
                { "уп.02.02 учебная практика по составлению проектно-сметной документации" , "УП.02.02" },
                { "уп.02.03 учебная практика \"геодезическая\"" , "УП.02.03" },
                { "уп.03.01 практика по организации деятельности структурных подразделений при выполнении строительно-монтажных работ, эксплуатации и реконструкции зданий и сооружений" , "УП.03.01" },
                { "уп.03.01 практика по организации и управлению подразделением организации" , "УП.03.01" },
                { "уп.03.01 практика слесарная" , "УП.03.01" },
                { "уп.03.01 учебная практика по выполнению работ по профессии маляр" , "УП.03.01" },
                { "уп.03.01 учебная практика по выполнению работ по профессии фотограф" , "УП.03.01" },
                { "уп.03.01 учебная практика по защите информации техническими средствами" , "УП.03.01" },
                { "уп.03.01 учебная практика по контролю за изготовлением изделий в производстве в части соответствия их авторскому образцу" , "УП.03.01" },
                { "уп.03.01 учебная практика по ревьюированию программных модулей" , "УП.03.01" },
                { "уп.03.01 учебная практика сварочная" , "УП.03.01" },
                { "уп.04.01 практика по выполнению работ по ремонту, дорожно-строительных машин (по профессии слесарь по ремонту дорожно-строительных машин и тракторов)" , "УП.04.01" },
                { "уп.04.01 практика по организации видов работ при эксплуатации и реконструкции строительных объектов" , "УП.04.01" },
                { "уп.04.01 практика по организации деятельности электромонтажного подразделения" , "УП.04.01" },
                { "уп.04.01 учебная практика по организации работы коллектива исполнителей" , "УП.04.01" },
                { "уп.05.01 практика по выполнению работ по профессии каменщик" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ по профессии маляр" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ по профессии монтажник" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ по профессии облицовщик-плиточник" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ по профессии штукатур" , "УП.05.01" },
                { "уп.05.01 практика по выполнению работ формовщика изделий,конструкций и строительных материалов" , "УП.05.01" },
                { "уп.05.01 практика по профессии слесарь-ремонтник" , "УП.05.01" },
                { "уп.05.01 практика слесарная" , "УП.05.01" },
                { "уп.05.01 слесарная практика" , "УП.05.01" },
                { "уп.05.01 технология выполнения работ по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "УП.05.01" },
                { "уп.05.01 учебная практика по выполнению работ по профессии \"исполнитель художественно-оформительских работ\"" , "УП.05.01" },
                { "уп.05.01 учебная практика по проектированию и разработке информационных систем" , "УП.05.01" },
                { "уп.05.02 практика по профессии сварщик ручной дуговой сварки плавящимся покрытым электродом" , "УП.05.01" },
                { "уп.05.02 практика электромеханическая" , "УП.05.02" },
                { "уп.05.02 учебная практика по выполнению работ по профессии фотограф" , "УП.05.02" },
                { "уп.05.02 электромонтажная практика" , "УП.05.02" },
                { "уп.06.01 выполнение работ по профессии маляр" , "УП.06.01" },
                { "уп.06.01 выполнение работ по профессии монтажник каркасно-обшивных конструкций" , "УП.06.01" },
                { "уп.06.01 учебная практика по сопровождению информационных систем" , "УП.06.01" },
                { "уп.07.01 учебная практика по соадминистрированию и автоматизации баз данных и серверов" , "УП.07.01" },
                { "управление деятельностью структурных подразделений при выполнении строительно-монтажных работ, эксплуатации и реконструкции зданий и сооружений" , "уд 1" },
                { "управление и автоматизация баз данных" , "уабд" },
                { "управление проектами" , "уп" },
                { "управление ремонтом промышленного оборудования и контроль над ним" , "урпо" },
                { "устройство автомобилей, тракторов и их составных частей" , "уат" },
                { "устройство и функционирование информационной системы" , "уфис" },
                { "устройство подъемно-транспортных, строительных, дорожных машин и оборудования" , "уптм" },
                { "учебная практика" , "УП" },
                { "учебная практика \" выполнение макета малоэтажного жилого дома и общественного здания\"" , "УП.01.05" },
                { "учебная практика \"акварельная\"" , "УП.01.01" },
                { "учебная практика \"геодезическая\"" , "УП.02.03" },
                { "учебная практика \"обмерная\"" , "УП.02.02" },
                { "учебная практика геодезическая" , "УП.02.02" },
                { "учебная практика по архитектурной графике" , "УП.02.01" },
                { "учебная практика по выполнению работ по профессии \"исполнитель художественно-оформительских работ\"" , "УП.05.01" },
                { "учебная практика по выполнению работ по профессии маляр" , "УП.03.01" },
                { "учебная практика по выполнению работ по профессии фотограф" , "УП.03.01" },
                { "учебная практика по геодезии" , "УП.02.01" },
                { "учебная практика по защите информации в автоматизированных системах программными и программно-аппаратными средствами" , "УП.02.01" },
                { "учебная практика по защите информации техническими средствами" , "УП.03.01" },
                { "учебная практика по информационным компьютерным технологиям" , "УП.01.03" },
                { "учебная практика по контролю за изготовлением изделий в производстве в части соответствия их авторскому образцу" , "УП.03.01" },
                { "учебная практика по общестроительным работам" , "УП.01.03" },
                { "учебная практика по организации работы коллектива исполнителей" , "УП.04.01" },
                { "учебная практика по осуществлению интеграции программных модулей" , "УП.02.01" },
                { "учебная практика по проектированию и разработке информационных систем" , "УП.05.01" },
                { "учебная практика по разработке художественно-конструкторских (дизайнерских) проектов промышленной продукции, предметно-пространственных комплексов" , "УП.01.01" },
                { "учебная практика по ревьюированию программных модулей" , "УП.03.01" },
                { "учебная практика по соадминистрированию и автоматизации баз данных и серверов" , "УП.07.01" },
                { "учебная практика по сопровождению информационных систем" , "УП.06.01" },
                { "учебная практика по составлению проектно-сметной документации" , "УП.02.02" },
                { "учебная практика по техническому исполнению художественно-конструкторских (дизайнерских) проектов в материале" , "УП.02.01" },
                { "учебная практика по эксплуатации автоматизированных (информационных) систем в защищённом исполнении" , "УП.01.01" },
                { "учебная практика сварочная" , "УП.03.01" },
                { "учебная практика электромеханическая" , "УП.02.01" },
                { "учёт и контроль технологических процессов" , "уктп" },
                { "физика" , "физ." },
                { "физическая культура" , "физ-ра" },
                { "физическая культура / адаптивная физическая культура" , "физ-ра" },
                { "финансы, денежное обращение и кредит" , "фдок" },
                { "формовщик изделий,конструкций и строительных материалов" , "фикс" },
                { "формы и методы контроля качества металлов и сварных конструкций" , "фмк" },
                { "химия" , "хим." },
                { "цифровая экономика" , "цэ" },
                { "численные методы" , "чм" },
                { "экзамен по модулю" , "ПM.03.ЭК" },
                { "экологические основы" , "эо" },
                { "экологические основы природопользования" , "эоп" },
                { "экономика и управление" , "эу" },
                { "экономика организации" , "эо" },
                { "экономика отрасли" , "эо" },
                { "эксплуатационные материалы" , "эм" },
                { "эксплуатация автоматизированных (информационных) систем в защищенном исполнении" , "эас" },
                { "эксплуатация зданий" , "эз" },
                { "эксплуатация и обслуживание линий электропередач" , "лэ" },
                { "эксплуатация и ремонт электрооборудования промышленных и гражданских зданий" , "эр" },
                { "эксплуатация компьютерных сетей" , "экс" },
                { "эксплуатация теплотехнического оборудования производства неметаллических строительных изделий и конструкций" , "это" },
                { "электрические измерения" , "эи" },
                { "электрические машины" , "эм" },
                { "электромонтажная практика" , "УП.05.02" },
                { "электрооборудование промышленных и гражданских зданий" , "эпгз" },
                { "электротехника" , "элт" },
                { "электротехника и основы электроники" , "элт" },
                { "электротехника и основы электронной техники" , "элт" },
                { "электротехника и электроника" , "элт" },
                { "элементы высшей математики" , "эвм" },
                { "элементы сапр в профессиональной деятельности" , "сапр" },
                { "эргономика" , "эрг." },
            };

            if ( dictionary .ContainsKey(key) )
                return dictionary[key];

            // Иногда в БД в названии остаётся индекс дисциплины.
            // Поэтому пробуем сравнить и по вхождению нормализованного названия.
            foreach ( var pair in dictionary )
            {
                if ( key .Contains(pair .Key) || pair .Key .Contains(key) )
                    return pair .Value;
            }

            return string .Empty;
        }

        private string NormalizeSubjectKey (string value)
        {
            if ( string .IsNullOrWhiteSpace(value) )
                return string .Empty;

            string result = value .Trim() .ToLowerInvariant();

            while ( result .Contains("  ") )
                result = result .Replace("  " , " ");

            return result;
        }

        private string GetShortSubjectByKnownName (string value)
        {
            if ( string .IsNullOrWhiteSpace(value) ) return string .Empty;

            if ( value .Contains("русский язык") ) return "русск.";
            if ( value .Contains("литература") ) return "лит.";
            if ( value .Contains("математика") || value .Contains("элементы высшей математики") || value .Contains("дискретная математика") ) return "мат.";
            if ( value .Contains("иностранный язык") ) return "ин.яз.";
            if ( value .Contains("информатика") ) return "инф.";
            if ( value .Contains("физика") ) return "физ.";
            if ( value .Contains("химия") ) return "хим.";
            if ( value .Contains("биология") ) return "биолог.";
            if ( value .Contains("история россии") || value .Contains("история") ) return "ист.";
            if ( value .Contains("обществознание") ) return "общ.";
            if ( value .Contains("география") ) return "геогр.";
            if ( value .Contains("физическая культура") ) return "физ-ра";
            if ( value .Contains("безопасность жизнедеятельности") || value .Contains("основы безопасности") ) return "бж";
            if ( value .Contains("основы проектной деятельности") ) return "опд";
            if ( value .Contains("инженерная графика") ) return "иг";
            if ( value .Contains("техническая механика") ) return "тех. мех.";
            if ( value .Contains("материаловедение") ) return "мв";
            if ( value .Contains("основы геодезии") ) return "ог";
            if ( value .Contains("начертательная геометрия") ) return "нг";
            if ( value .Contains("рисунок и живопись") ) return "рж";
            if ( value .Contains("история архитектуры") ) return "иа";
            if ( value .Contains("типология зданий") ) return "тз";
            if ( value .Contains("архитектурное материаловедение") ) return "ам";
            if ( value .Contains("эргономика") ) return "эрг.";
            if ( value .Contains("начальное архитектурное проектирование") ) return "нап";
            if ( value .Contains("основы градостроительного проектирования") ) return "огп";
            if ( value .Contains("конструкции зданий") ) return "кзс";
            if ( value .Contains("изображение архитектурного замысла") ) return "иаз";
            if ( value .Contains("объемно-пространственная композиция") || value .Contains("объёмно-пространственная композиция") ) return "опк";
            if ( value .Contains("выполнение работ по профессии фотограф") ) return "врпф";
            if ( value .Contains("инженерно-техническая поддержка") ) return "итпс";
            if ( value .Contains("тестирование информационных систем") ) return "тис";
            if ( value .Contains("разработка кода информационных систем") ) return "ркис";
            if ( value .Contains("проектирование и дизайн информационных систем") ) return "пдис";
            if ( value .Contains("управление проектами") ) return "уп";
            if ( value .Contains("внедрение ис") ) return "вис";
            if ( value .Contains("электротехника") ) return "элт";
            if ( value .Contains("охрана труда") ) return "от";
            if ( value .Contains("экономика") ) return "эо";
            if ( value .Contains("учебная практика") ) return "УП";

            return string .Empty;
        }

        private string GetShortSubjectByIndex (string index)
        {
            if ( string .IsNullOrWhiteSpace(index) )
                return string .Empty;

            string normalized = index .Trim();
            string upper = normalized .ToUpperInvariant();

            if ( upper .StartsWith("УП") ) return normalized;
            if ( upper .StartsWith("ПМ") && upper .Contains("ЭК") ) return normalized;

            return string .Empty;
        }

        private string MakeAutoShortSubjectName (string subjectName)
        {
            if ( string .IsNullOrWhiteSpace(subjectName) )
                return string .Empty;

            string clean = subjectName .Trim();

            string[] prefixes = new[]
            {
                "ООД.", "ОГСЭ.", "СГ.", "ЕН.", "ОП.", "МДК.", "УП.", "ПМ.", "ПM."
            };

            foreach ( string prefix in prefixes )
            {
                int index = clean .IndexOf(prefix , StringComparison .OrdinalIgnoreCase);
                if ( index >= 0 )
                {
                    int spaceIndex = clean .IndexOf(' ' , index);
                    if ( spaceIndex >= 0 && spaceIndex < clean .Length - 1 )
                        clean = clean .Substring(spaceIndex + 1) .Trim();
                    break;
                }
            }

            string[] words = clean
                .Split(new[] { ' ' , '-' , ',' , '.' , '(' , ')' , '"' , '«' , '»' } , StringSplitOptions .RemoveEmptyEntries)
                .Where(x => x .Length > 2)
                .Take(2)
                .ToArray();

            if ( words .Length == 0 )
                return clean .Length <= 12 ? clean : clean .Substring(0 , 12) .Trim() + ".";

            string result = string .Join(" " , words .Select(x => x .Length <= 5 ? x : x .Substring(0 , 5) + "."));
            return result .ToLowerInvariant();
        }

        private string GetTeacherShortName (string teacherName)
        {
            if ( string .IsNullOrWhiteSpace(teacherName) )
                return string .Empty;

            return teacherName .Trim();
        }

        private class ScheduleTemplateCellView
        {
            public string OddRoomText { get; set; } = string .Empty;
            public string CenterText { get; set; } = string .Empty;
            public string EvenRoomText { get; set; } = string .Empty;
            public bool HasLesson { get; set; }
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

                foreach ( var item in courseGroup .OrderBy(x => NormalizeGroupNameForSort(x .GroupName)) )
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
            var groups = selectedGroups .OrderBy(x => x .Course) .ThenBy(x => NormalizeGroupNameForSort(x .Name)) .ToList();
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

        private string NormalizeGroupNameForSort (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) )
                return string .Empty;

            return groupName
                .Replace(" " , "")
                .Replace("-" , "")
                .ToUpperInvariant();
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

    public class GenerationCourseGroupBlock
    {
        public int Course { get; set; }
        public string Title { get; set; }
        public ObservableCollection<SelectableGenerationGroup> Groups { get; set; }

        public GenerationCourseGroupBlock ( )
        {
            Groups = new ObservableCollection<SelectableGenerationGroup>();
        }
    }
}
