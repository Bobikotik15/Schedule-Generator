using Schedule_Generator .Core;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System;
using System .Collections .ObjectModel;
using System .Linq;
using System .Windows;
using System .Windows .Input;

namespace Schedule_Generator .ViewModels
{
    public class PlannerViewModel : BaseViewModel
    {
        private readonly SchedulePlannerService _service;

        private string _currentAcademicYear;
        private PlannerPeriodOption _selectedPeriod;
        private SelectableGenerationGroup _selectedGroup;
        private PlannerAssignmentItem _selectedAssignment;
        private PlannerSlotItem _selectedSlot;
        private PlannerRoomItem _selectedRoom;
        private PlannerScheduleEntryItem _selectedLesson;
        private Teacher _selectedReplacementTeacher;
        private PlannerRoomItem _selectedReplacementRoom;
        private string _selectedReplacementType;
        private string _selectedReplacementReason;
        private string _replacementComment;
        private DateTime _replacementDate;
        private int _replacementPairNumber;
        private DateTime _currentMonth;
        private string _statusText;
        private int _remainingCount;
        private bool _isUnplacedTabSelected;
        private bool _isReplacementTabSelected;
        private bool _isDistance;

        public ObservableCollection<PlannerPeriodOption> Periods { get; set; }
        public ObservableCollection<SelectableGenerationGroup> Groups { get; set; }
        public ObservableCollection<PlannerAssignmentItem> Assignments { get; set; }
        public ObservableCollection<PlannerSlotItem> AvailableSlots { get; set; }
        public ObservableCollection<PlannerRoomItem> AvailableRooms { get; set; }
        public ObservableCollection<PlannerMonthDayItem> MonthDays { get; set; }
        public ObservableCollection<Teacher> Teachers { get; set; }
        public ObservableCollection<PlannerRoomItem> Rooms { get; set; }
        public ObservableCollection<string> ReplacementTypes { get; set; }
        public ObservableCollection<string> ReplacementReasons { get; set; }
        public ObservableCollection<PlannerReplacementItem> Replacements { get; set; }
        public ObservableCollection<int> PairNumbers { get; set; }

        public ICommand RefreshCommand { get; set; }
        public ICommand SelectUnplacedTabCommand { get; set; }
        public ICommand SelectReplacementTabCommand { get; set; }
        public ICommand PlaceLessonCommand { get; set; }
        public ICommand PreviousMonthCommand { get; set; }
        public ICommand NextMonthCommand { get; set; }
        public ICommand SelectLessonCommand { get; set; }
        public ICommand SaveReplacementCommand { get; set; }
        public ICommand CancelLessonCommand { get; set; }

        public PlannerViewModel ( )
        {
            _service = new SchedulePlannerService();

            Periods = new ObservableCollection<PlannerPeriodOption>();
            Groups = new ObservableCollection<SelectableGenerationGroup>();
            Assignments = new ObservableCollection<PlannerAssignmentItem>();
            AvailableSlots = new ObservableCollection<PlannerSlotItem>();
            AvailableRooms = new ObservableCollection<PlannerRoomItem>();
            MonthDays = new ObservableCollection<PlannerMonthDayItem>();
            Teachers = new ObservableCollection<Teacher>();
            Rooms = new ObservableCollection<PlannerRoomItem>();
            ReplacementTypes = new ObservableCollection<string>();
            ReplacementReasons = new ObservableCollection<string>();
            Replacements = new ObservableCollection<PlannerReplacementItem>();
            PairNumbers = new ObservableCollection<int>();

            RefreshCommand = new RelayCommand(parameter => RefreshAll());
            SelectUnplacedTabCommand = new RelayCommand(parameter => SelectUnplacedTab());
            SelectReplacementTabCommand = new RelayCommand(parameter => SelectReplacementTab());
            PlaceLessonCommand = new RelayCommand(parameter => PlaceSelectedLesson());
            PreviousMonthCommand = new RelayCommand(parameter => MoveMonth(-1));
            NextMonthCommand = new RelayCommand(parameter => MoveMonth(1));
            SelectLessonCommand = new RelayCommand(parameter => SelectLesson(parameter as PlannerScheduleEntryItem));
            SaveReplacementCommand = new RelayCommand(parameter => SaveReplacement());
            CancelLessonCommand = new RelayCommand(parameter => CancelSelectedLesson());

            IsUnplacedTabSelected = true;
            IsReplacementTabSelected = false;
            ReplacementDate = DateTime .Today;
            ReplacementPairNumber = 1;
            CurrentMonth = new DateTime(DateTime .Today .Year , DateTime .Today .Month , 1);

            LoadInitialData();
        }

        public string CurrentAcademicYear
        {
            get { return _currentAcademicYear; }
            set { SetProperty(ref _currentAcademicYear , value); }
        }

        public PlannerPeriodOption SelectedPeriod
        {
            get { return _selectedPeriod; }
            set
            {
                if ( SetProperty(ref _selectedPeriod , value) )
                {
                    if ( value != null )
                        CurrentMonth = new DateTime(value .StartDate .Year , value .StartDate .Month , 1);
                    RefreshAll();
                }
            }
        }

        public SelectableGenerationGroup SelectedGroup
        {
            get { return _selectedGroup; }
            set
            {
                if ( SetProperty(ref _selectedGroup , value) )
                    RefreshAll();
            }
        }

        public PlannerAssignmentItem SelectedAssignment
        {
            get { return _selectedAssignment; }
            set
            {
                if ( SetProperty(ref _selectedAssignment , value) )
                    LoadSlotsForSelectedAssignment();
            }
        }

        public PlannerSlotItem SelectedSlot
        {
            get { return _selectedSlot; }
            set
            {
                if ( SetProperty(ref _selectedSlot , value) )
                    LoadRoomsForSelectedSlot();
            }
        }

        public PlannerRoomItem SelectedRoom
        {
            get { return _selectedRoom; }
            set { SetProperty(ref _selectedRoom , value); }
        }

        public PlannerScheduleEntryItem SelectedLesson
        {
            get { return _selectedLesson; }
            set
            {
                if ( SetProperty(ref _selectedLesson , value) )
                    FillReplacementPanelFromLesson(value);
            }
        }

        public Teacher SelectedReplacementTeacher
        {
            get { return _selectedReplacementTeacher; }
            set { SetProperty(ref _selectedReplacementTeacher , value); }
        }

        public PlannerRoomItem SelectedReplacementRoom
        {
            get { return _selectedReplacementRoom; }
            set { SetProperty(ref _selectedReplacementRoom , value); }
        }

        public string SelectedReplacementType
        {
            get { return _selectedReplacementType; }
            set { SetProperty(ref _selectedReplacementType , value); }
        }

        public string SelectedReplacementReason
        {
            get { return _selectedReplacementReason; }
            set { SetProperty(ref _selectedReplacementReason , value); }
        }

        public string ReplacementComment
        {
            get { return _replacementComment; }
            set { SetProperty(ref _replacementComment , value); }
        }

        public DateTime ReplacementDate
        {
            get { return _replacementDate; }
            set { SetProperty(ref _replacementDate , value); }
        }

        public int ReplacementPairNumber
        {
            get { return _replacementPairNumber; }
            set { SetProperty(ref _replacementPairNumber , value); }
        }

        public DateTime CurrentMonth
        {
            get { return _currentMonth; }
            set
            {
                if ( SetProperty(ref _currentMonth , value) )
                {
                    OnPropertyChanged(nameof(CurrentMonthTitle));
                    LoadReplacementCalendar();
                }
            }
        }

        public string CurrentMonthTitle
        {
            get { return CurrentMonth .ToString("MMMM yyyy"); }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { SetProperty(ref _statusText , value); }
        }

        public int RemainingCount
        {
            get { return _remainingCount; }
            set { SetProperty(ref _remainingCount , value); }
        }

        public bool IsUnplacedTabSelected
        {
            get { return _isUnplacedTabSelected; }
            set { SetProperty(ref _isUnplacedTabSelected , value); }
        }

        public bool IsReplacementTabSelected
        {
            get { return _isReplacementTabSelected; }
            set { SetProperty(ref _isReplacementTabSelected , value); }
        }

        public bool IsDistance
        {
            get { return _isDistance; }
            set { SetProperty(ref _isDistance , value); }
        }

        private void LoadInitialData ( )
        {
            try
            {
                CurrentAcademicYear = GetCurrentAcademicYear();
                LoadDictionaries();
                LoadPeriods();
                LoadGroups();
                RefreshAll();
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка открытия планировщика: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadDictionaries ( )
        {
            Teachers .Clear();
            foreach ( Teacher teacher in _service .GetTeachers() )
                Teachers .Add(teacher);

            Rooms .Clear();
            foreach ( PlannerRoomItem room in _service .GetRooms() )
                Rooms .Add(room);

            ReplacementTypes .Clear();
            ReplacementTypes .Add("Изменить пару");
            ReplacementTypes .Add("Замена преподавателя");
            ReplacementTypes .Add("Замена кабинета");
            ReplacementTypes .Add("Дистанционно");
            ReplacementTypes .Add("Отменить пару");

            ReplacementReasons .Clear();
            ReplacementReasons .Add("Больничный");
            ReplacementReasons .Add("Командировка");
            ReplacementReasons .Add("Семейные обстоятельства");
            ReplacementReasons .Add("Производственная необходимость");
            ReplacementReasons .Add("Дистанционный формат");
            ReplacementReasons .Add("Другое");

            PairNumbers .Clear();
            PairNumbers .Add(1);
            PairNumbers .Add(2);
            PairNumbers .Add(3);
            PairNumbers .Add(4);
            PairNumbers .Add(5);

            SelectedReplacementType = ReplacementTypes .FirstOrDefault();
            SelectedReplacementReason = ReplacementReasons .FirstOrDefault();
        }

        private void LoadPeriods ( )
        {
            Periods .Clear();

            int startYear = ParseAcademicStartYear(CurrentAcademicYear);
            if ( startYear <= 0 )
                startYear = DateTime .Today .Month >= 9 ? DateTime .Today .Year : DateTime .Today .Year - 1;

            Periods .Add(new PlannerPeriodOption { Key = "P1" , PeriodNumber = 1 , DisplayName = "1 период: сентябрь — октябрь" , Description = "Первый период учебного года" , StartDate = new DateTime(startYear , 9 , 1) , EndDate = new DateTime(startYear , 10 , 31) , SemesterNumber = 1 });
            Periods .Add(new PlannerPeriodOption { Key = "P2" , PeriodNumber = 2 , DisplayName = "2 период: ноябрь — декабрь" , Description = "Второй период первого семестра" , StartDate = new DateTime(startYear , 11 , 1) , EndDate = new DateTime(startYear , 12 , 31) , SemesterNumber = 1 });
            Periods .Add(new PlannerPeriodOption { Key = "P3" , PeriodNumber = 3 , DisplayName = "3 период: январь — февраль" , Description = "Первый период второго семестра" , StartDate = new DateTime(startYear + 1 , 1 , 1) , EndDate = new DateTime(startYear + 1 , 2 , DateTime .DaysInMonth(startYear + 1 , 2)) , SemesterNumber = 2 });
            Periods .Add(new PlannerPeriodOption { Key = "P4" , PeriodNumber = 4 , DisplayName = "4 период: март — май" , Description = "Заключительный период учебного года" , StartDate = new DateTime(startYear + 1 , 3 , 1) , EndDate = new DateTime(startYear + 1 , 5 , 31) , SemesterNumber = 2 });

            SelectedPeriod = Periods .FirstOrDefault();
        }

        private void LoadGroups ( )
        {
            Groups .Clear();

            foreach ( SelectableGenerationGroup group in _service .GetGroups() )
                Groups .Add(group);

            SelectedGroup = Groups .FirstOrDefault();
        }

        private void RefreshAll ( )
        {
            ReloadAssignments();
            LoadReplacementCalendar();
            LoadReplacementList();
        }

        private void SelectUnplacedTab ( )
        {
            IsUnplacedTabSelected = true;
            IsReplacementTabSelected = false;
            ReloadAssignments();
        }

        private void SelectReplacementTab ( )
        {
            IsUnplacedTabSelected = false;
            IsReplacementTabSelected = true;
            LoadReplacementCalendar();
            LoadReplacementList();
        }

        private void ReloadAssignments ( )
        {
            Assignments .Clear();
            AvailableSlots .Clear();
            AvailableRooms .Clear();
            SelectedAssignment = null;
            SelectedSlot = null;
            SelectedRoom = null;
            RemainingCount = 0;

            if ( SelectedPeriod == null || SelectedGroup == null )
                return;

            try
            {
                int semester = CalculateSemesterForGroup(SelectedGroup , SelectedPeriod);

                var items = _service .GetAssignmentsWithRemaining(
                    SelectedGroup .Id ,
                    semester ,
                    CurrentAcademicYear ,
                    SelectedPeriod .StartDate ,
                    SelectedPeriod .EndDate);

                foreach ( PlannerAssignmentItem item in items .OrderByDescending(x => x .RemainingLessons) .ThenBy(x => x .SubjectName) )
                    Assignments .Add(item);

                RemainingCount = Assignments .Sum(x => x .RemainingLessons);
                StatusText = "Осталось разместить пар: " + RemainingCount + ".";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка загрузки неразмещённых пар: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadSlotsForSelectedAssignment ( )
        {
            AvailableSlots .Clear();
            AvailableRooms .Clear();
            SelectedSlot = null;
            SelectedRoom = null;

            if ( SelectedAssignment == null || SelectedPeriod == null )
                return;

            try
            {
                var slots = _service .GetAvailableSlots(
                    SelectedAssignment ,
                    CurrentAcademicYear ,
                    SelectedPeriod .StartDate ,
                    SelectedPeriod .EndDate);

                foreach ( PlannerSlotItem slot in slots )
                    AvailableSlots .Add(slot);

                StatusText = "Найдено свободных слотов: " + AvailableSlots .Count + ".";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка поиска свободных слотов: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadRoomsForSelectedSlot ( )
        {
            AvailableRooms .Clear();
            SelectedRoom = null;

            if ( SelectedAssignment == null || SelectedSlot == null )
                return;

            try
            {
                var rooms = _service .GetFreeRooms(
                    SelectedSlot .Date ,
                    SelectedSlot .LessonNumber ,
                    CurrentAcademicYear ,
                    SelectedAssignment .PriorityRoomId);

                foreach ( PlannerRoomItem room in rooms )
                    AvailableRooms .Add(room);

                SelectedRoom = AvailableRooms .FirstOrDefault();
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка загрузки кабинетов: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void PlaceSelectedLesson ( )
        {
            if ( SelectedAssignment == null )
            {
                MessageBox .Show("Выберите предмет для размещения." , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            if ( SelectedSlot == null )
            {
                MessageBox .Show("Выберите свободный слот." , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            if ( SelectedRoom == null )
            {
                MessageBox .Show("Выберите кабинет." , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            try
            {
                _service .PlaceLessonManually(SelectedAssignment , SelectedSlot , SelectedRoom , CurrentAcademicYear);
                MessageBox .Show("Пара успешно размещена." , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Information);
                RefreshAll();
            }
            catch ( Exception ex )
            {
                MessageBox .Show("Ошибка размещения пары: " + ex .Message , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadReplacementCalendar ( )
        {
            MonthDays .Clear();
            SelectedLesson = null;

            if ( SelectedGroup == null )
                return;

            try
            {
                DateTime monthStart = new DateTime(CurrentMonth .Year , CurrentMonth .Month , 1);
                DateTime monthEnd = new DateTime(CurrentMonth .Year , CurrentMonth .Month , DateTime .DaysInMonth(CurrentMonth .Year , CurrentMonth .Month));

                var entries = _service .GetScheduleForPeriod(SelectedGroup .Id , CurrentAcademicYear , monthStart , monthEnd);

                DateTime date = monthStart;
                while ( date <= monthEnd )
                {
                    if ( IsStudyDay(date) )
                    {
                        var dayEntries = entries .Where(x => x .ScheduleDate .Date == date .Date) .ToList();
                        MonthDays .Add(_service .CreateMonthDay(date , dayEntries));
                    }

                    date = date .AddDays(1);
                }
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка загрузки календаря замен: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void LoadReplacementList ( )
        {
            Replacements .Clear();

            try
            {
                DateTime monthStart = new DateTime(CurrentMonth .Year , CurrentMonth .Month , 1);
                DateTime monthEnd = new DateTime(CurrentMonth .Year , CurrentMonth .Month , DateTime .DaysInMonth(CurrentMonth .Year , CurrentMonth .Month));
                int? groupId = SelectedGroup == null ? (int?)null : SelectedGroup .Id;

                foreach ( PlannerReplacementItem item in _service .GetReplacements(monthStart , monthEnd , groupId) )
                    Replacements .Add(item);
            }
            catch
            {
                // Список замен не должен ломать открытие модуля.
            }
        }

        private void MoveMonth (int offset)
        {
            CurrentMonth = CurrentMonth .AddMonths(offset);
        }

        private void SelectLesson (PlannerScheduleEntryItem lesson)
        {
            if ( lesson != null )
                SelectedLesson = lesson;
        }

        private void FillReplacementPanelFromLesson (PlannerScheduleEntryItem lesson)
        {
            if ( lesson == null )
                return;

            ReplacementDate = lesson .ScheduleDate;
            ReplacementPairNumber = lesson .LessonNumber;
            SelectedReplacementTeacher = Teachers .FirstOrDefault(x => x .Id == lesson .TeacherId);
            SelectedReplacementRoom = lesson .RoomId .HasValue ? Rooms .FirstOrDefault(x => x .Id == lesson .RoomId .Value) : null;
            IsDistance = lesson .IsDistance;
            ReplacementComment = lesson .Notes;
            SelectedReplacementType = ReplacementTypes .FirstOrDefault();
            SelectedReplacementReason = ReplacementReasons .FirstOrDefault();
        }

        private void SaveReplacement ( )
        {
            if ( SelectedLesson == null )
            {
                MessageBox .Show("Выберите пару в календаре." , "Замены" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            try
            {
                int? teacherId = SelectedReplacementTeacher == null ? (int?)null : SelectedReplacementTeacher .Id;
                int? roomId = SelectedReplacementRoom == null ? (int?)null : SelectedReplacementRoom .Id;

                _service .SaveReplacement(
                    SelectedLesson ,
                    SelectedReplacementType ,
                    SelectedReplacementReason ,
                    ReplacementDate ,
                    ReplacementPairNumber ,
                    teacherId ,
                    roomId ,
                    IsDistance ,
                    ReplacementComment ,
                    CurrentAcademicYear);

                MessageBox .Show("Изменение сохранено." , "Замены" , MessageBoxButton .OK , MessageBoxImage .Information);
                LoadReplacementCalendar();
                LoadReplacementList();
            }
            catch ( Exception ex )
            {
                MessageBox .Show("Ошибка сохранения замены: " + ex .Message , "Замены" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private void CancelSelectedLesson ( )
        {
            if ( SelectedLesson == null )
            {
                MessageBox .Show("Выберите пару в календаре." , "Замены" , MessageBoxButton .OK , MessageBoxImage .Warning);
                return;
            }

            var answer = MessageBox .Show("Отменить выбранную пару?" , "Замены" , MessageBoxButton .YesNo , MessageBoxImage .Question);
            if ( answer != MessageBoxResult .Yes )
                return;

            try
            {
                _service .SaveReplacement(
                    SelectedLesson ,
                    "Отменить пару" ,
                    SelectedReplacementReason ,
                    SelectedLesson .ScheduleDate ,
                    SelectedLesson .LessonNumber ,
                    null ,
                    null ,
                    false ,
                    ReplacementComment ,
                    CurrentAcademicYear);

                MessageBox .Show("Пара отменена." , "Замены" , MessageBoxButton .OK , MessageBoxImage .Information);
                LoadReplacementCalendar();
                LoadReplacementList();
            }
            catch ( Exception ex )
            {
                MessageBox .Show("Ошибка отмены пары: " + ex .Message , "Замены" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private int CalculateSemesterForGroup (SelectableGenerationGroup group , PlannerPeriodOption period)
        {
            int course = group == null ? 1 : (group .Course ?? 1);
            int semesterInYear = period == null ? 1 : (period .SemesterNumber ?? 1);
            return ((course - 1) * 2) + semesterInYear;
        }

        private bool IsStudyDay (DateTime date)
        {
            return date .DayOfWeek >= DayOfWeek .Monday && date .DayOfWeek <= DayOfWeek .Friday;
        }

        private string GetCurrentAcademicYear ( )
        {
            DateTime today = DateTime .Today;
            int startYear = today .Month >= 9 ? today .Year : today .Year - 1;
            return startYear + "-" + (startYear + 1);
        }

        private int ParseAcademicStartYear (string academicYear)
        {
            if ( string .IsNullOrWhiteSpace(academicYear) )
                return 0;

            string[] parts = academicYear .Split('-');
            int value;
            return int .TryParse(parts[0] , out value) ? value : 0;
        }
    }
}
