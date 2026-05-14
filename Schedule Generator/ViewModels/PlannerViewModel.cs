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
        private string _statusText;
        private int _remainingCount;

        public ObservableCollection<PlannerPeriodOption> Periods { get; set; }
        public ObservableCollection<SelectableGenerationGroup> Groups { get; set; }
        public ObservableCollection<PlannerAssignmentItem> Assignments { get; set; }
        public ObservableCollection<PlannerSlotItem> AvailableSlots { get; set; }
        public ObservableCollection<PlannerRoomItem> AvailableRooms { get; set; }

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
                    ReloadAssignments();
            }
        }

        public SelectableGenerationGroup SelectedGroup
        {
            get { return _selectedGroup; }
            set
            {
                if ( SetProperty(ref _selectedGroup , value) )
                    ReloadAssignments();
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

        public ICommand RefreshCommand { get; set; }
        public ICommand PlaceLessonCommand { get; set; }

        public PlannerViewModel ( )
        {
            _service = new SchedulePlannerService();

            Periods = new ObservableCollection<PlannerPeriodOption>();
            Groups = new ObservableCollection<SelectableGenerationGroup>();
            Assignments = new ObservableCollection<PlannerAssignmentItem>();
            AvailableSlots = new ObservableCollection<PlannerSlotItem>();
            AvailableRooms = new ObservableCollection<PlannerRoomItem>();

            RefreshCommand = new RelayCommand(parameter => ReloadAssignments());
            PlaceLessonCommand = new RelayCommand(parameter => PlaceSelectedLesson());

            LoadInitialData();
        }

        private void LoadInitialData ( )
        {
            try
            {
                CurrentAcademicYear = GetCurrentAcademicYear();
                LoadPeriods();
                LoadGroups();
                StatusText = "Выберите период, группу и неразмещённый предмет. Планировщик покажет свободные слоты и кабинеты.";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка открытия планировщика: " + ex .Message;
            }
        }

        private void LoadPeriods ( )
        {
            Periods .Clear();

            int startYear = ParseAcademicStartYear(CurrentAcademicYear);
            if ( startYear <= 0 )
                startYear = DateTime .Today .Month >= 9 ? DateTime .Today .Year : DateTime .Today .Year - 1;

            Periods .Add(new PlannerPeriodOption
            {
                Key = "P1" ,
                PeriodNumber = 1 ,
                DisplayName = "1 период: сентябрь — октябрь" ,
                Description = "Первый период учебного года" ,
                StartDate = new DateTime(startYear , 9 , 1) ,
                EndDate = new DateTime(startYear , 10 , 31) ,
                SemesterNumber = 1
            });

            Periods .Add(new PlannerPeriodOption
            {
                Key = "P2" ,
                PeriodNumber = 2 ,
                DisplayName = "2 период: ноябрь — декабрь" ,
                Description = "Второй период первого семестра" ,
                StartDate = new DateTime(startYear , 11 , 1) ,
                EndDate = new DateTime(startYear , 12 , 31) ,
                SemesterNumber = 1
            });

            Periods .Add(new PlannerPeriodOption
            {
                Key = "P3" ,
                PeriodNumber = 3 ,
                DisplayName = "3 период: январь — февраль" ,
                Description = "Первый период второго семестра" ,
                StartDate = new DateTime(startYear + 1 , 1 , 1) ,
                EndDate = new DateTime(startYear + 1 , 2 , DateTime .DaysInMonth(startYear + 1 , 2)) ,
                SemesterNumber = 2
            });

            Periods .Add(new PlannerPeriodOption
            {
                Key = "P4" ,
                PeriodNumber = 4 ,
                DisplayName = "4 период: март — май" ,
                Description = "Заключительный период учебного года" ,
                StartDate = new DateTime(startYear + 1 , 3 , 1) ,
                EndDate = new DateTime(startYear + 1 , 5 , 31) ,
                SemesterNumber = 2
            });

            DateTime today = DateTime .Today;
            SelectedPeriod = Periods .FirstOrDefault(x => today >= x .StartDate && today <= x .EndDate) ?? Periods .FirstOrDefault();
        }

        private void LoadGroups ( )
        {
            Groups .Clear();
            foreach ( var group in _service .GetGroups() )
                Groups .Add(group);

            SelectedGroup = Groups .FirstOrDefault();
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
                int semester = CalculateSemesterForGroup(SelectedGroup);
                var items = _service .GetAssignmentsWithRemaining(
                    SelectedGroup .Id ,
                    semester ,
                    CurrentAcademicYear ,
                    SelectedPeriod .StartDate ,
                    SelectedPeriod .EndDate);

                foreach ( var item in items .Where(x => x .RemainingLessons > 0) .OrderByDescending(x => x .RemainingLessons) .ThenBy(x => x .SubjectName) )
                    Assignments .Add(item);

                RemainingCount = Assignments .Sum(x => x .RemainingLessons);
                StatusText = "Загружено предметов с остатком: " + Assignments .Count + ". Осталось разместить пар: " + RemainingCount + ".";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка загрузки остатков: " + ex .Message;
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

                foreach ( var slot in slots )
                    AvailableSlots .Add(slot);

                StatusText = "Найдено свободных слотов: " + AvailableSlots .Count + ".";
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка поиска слотов: " + ex .Message;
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
                    SelectedAssignment .Semester ,
                    SelectedAssignment .PriorityRoomId);

                foreach ( var room in rooms )
                    AvailableRooms .Add(room);

                SelectedRoom = AvailableRooms .FirstOrDefault();
                StatusText = "Свободных кабинетов для выбранного слота: " + AvailableRooms .Count + ".";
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

            string question = "Разместить занятие?\n\n" +
                              SelectedAssignment .GroupName + "\n" +
                              SelectedAssignment .SubjectName + "\n" +
                              SelectedSlot .DisplayText + "\n" +
                              "Кабинет: " + SelectedRoom .DisplayText;

            var answer = MessageBox .Show(question , "Ручное размещение" , MessageBoxButton .YesNo , MessageBoxImage .Question);
            if ( answer != MessageBoxResult .Yes )
                return;

            try
            {
                _service .PlaceLessonManually(SelectedAssignment , SelectedSlot , SelectedRoom , CurrentAcademicYear);
                StatusText = "Пара размещена вручную: " + SelectedAssignment .SubjectName + ".";
                MessageBox .Show("Пара успешно добавлена в расписание." , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Information);
                ReloadAssignments();
            }
            catch ( Exception ex )
            {
                StatusText = "Ошибка ручного размещения: " + ex .Message;
                MessageBox .Show(StatusText , "Планировщик" , MessageBoxButton .OK , MessageBoxImage .Error);
            }
        }

        private string GetCurrentAcademicYear ( )
        {
            DateTime today = DateTime .Today;
            int startYear = today .Month >= 9 ? today .Year : today .Year - 1;
            return startYear + "-" + (startYear + 1);
        }

        private int ParseAcademicStartYear (string academicYear)
        {
            if ( string .IsNullOrWhiteSpace(academicYear) ) return 0;
            string[] parts = academicYear .Split('-');
            int value;
            return int .TryParse(parts[0] , out value) ? value : 0;
        }

        private int CalculateSemesterForGroup (SelectableGenerationGroup group)
        {
            int course = CalculateCourseByGroupName(group .Name);
            bool firstSemester = SelectedPeriod == null || SelectedPeriod .SemesterNumber == 1;
            return firstSemester ? course * 2 - 1 : course * 2;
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

        private int TryGetAdmissionYear (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) ) return 0;

            for ( int i = 0 ; i < groupName .Length - 1 ; i++ )
            {
                if ( char .IsDigit(groupName[i]) && char .IsDigit(groupName[i + 1]) )
                {
                    int value;
                    if ( int .TryParse(groupName .Substring(i , 2) , out value) )
                        return 2000 + value;
                }
            }

            return 0;
        }
    }
}
