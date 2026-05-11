using Schedule_Generator .Core;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System;
using System .Collections .ObjectModel;
using System .ComponentModel;
using System .Linq;
using System .Windows;
using System .Windows .Data;

namespace Schedule_Generator .ViewModels
{
    public class WorkloadViewModel : BaseViewModel
    {
        private readonly GroupService _groupService;
        private readonly TeacherService _teacherService;
        private readonly RoomService _roomService;
        private readonly TeacherSubjectAssignmentService _assignmentService;

        private Group _selectedGroup;
        private int _selectedSemester;
        private WorkloadSubjectItem _selectedSubject;
        private WorkloadAssignmentRow _selectedAssignment;

        private string _groupSearchText;
        private string _selectedCourse;
        private string _subjectSearchText;
        private string _statusText;

        public string Title
        {
            get { return "Нагрузка"; }
        }

        public string Description
        {
            get
            {
                return "Распределение учебной нагрузки по преподавателям, группам, предметам и кабинетам.";
            }
        }

        public ObservableCollection<Group> Groups { get; set; }
        public ICollectionView GroupsView { get; set; }

        public ObservableCollection<string> Courses { get; set; }
        public ObservableCollection<int> Semesters { get; set; }

        public ObservableCollection<Teacher> Teachers { get; set; }
        public ObservableCollection<Room> Rooms { get; set; }

        public ObservableCollection<WorkloadSubjectItem> Subjects { get; set; }
        public ICollectionView SubjectsView { get; set; }

        public ObservableCollection<WorkloadAssignmentRow> Assignments { get; set; }

        public string GroupSearchText
        {
            get { return _groupSearchText; }
            set
            {
                if ( SetProperty(ref _groupSearchText , value) )
                    GroupsView?.Refresh();
            }
        }

        public string SelectedCourse
        {
            get { return _selectedCourse; }
            set
            {
                if ( SetProperty(ref _selectedCourse , value) )
                    GroupsView?.Refresh();
            }
        }

        public string SubjectSearchText
        {
            get { return _subjectSearchText; }
            set
            {
                if ( SetProperty(ref _subjectSearchText , value) )
                    SubjectsView?.Refresh();
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { SetProperty(ref _statusText , value); }
        }

        public Group SelectedGroup
        {
            get { return _selectedGroup; }
            set
            {
                if ( SetProperty(ref _selectedGroup , value) )
                {
                    LoadSemestersForSelectedGroup();
                }
            }
        }

        public int SelectedSemester
        {
            get { return _selectedSemester; }
            set
            {
                if ( SetProperty(ref _selectedSemester , value) )
                {
                    LoadSubjects();
                }
            }
        }

        public WorkloadSubjectItem SelectedSubject
        {
            get { return _selectedSubject; }
            set
            {
                if ( SetProperty(ref _selectedSubject , value) )
                {
                    LoadAssignmentsForSelectedSubject();
                }
            }
        }

        public WorkloadAssignmentRow SelectedAssignment
        {
            get { return _selectedAssignment; }
            set { SetProperty(ref _selectedAssignment , value); }
        }

        public RelayCommand RefreshCommand { get; set; }
        public RelayCommand SaveAssignmentsCommand { get; set; }
        public RelayCommand AddAssignmentCommand { get; set; }
        public RelayCommand DeleteAssignmentCommand { get; set; }
        public RelayCommand ClearGroupSearchCommand { get; set; }
        public RelayCommand ClearSemesterAssignmentsCommand { get; set; }
        public RelayCommand ClearTeacherAssignmentsCommand { get; set; }

        public WorkloadViewModel ( )
        {
            _groupService = new GroupService();
            _teacherService = new TeacherService();
            _roomService = new RoomService();
            _assignmentService = new TeacherSubjectAssignmentService();

            Groups = new ObservableCollection<Group>();
            Courses = new ObservableCollection<string>();
            Semesters = new ObservableCollection<int>();
            Teachers = new ObservableCollection<Teacher>();
            Rooms = new ObservableCollection<Room>();

            Subjects = new ObservableCollection<WorkloadSubjectItem>();
            Assignments = new ObservableCollection<WorkloadAssignmentRow>();

            GroupsView = CollectionViewSource .GetDefaultView(Groups);
            GroupsView .Filter = FilterGroups;

            SubjectsView = CollectionViewSource .GetDefaultView(Subjects);
            SubjectsView .Filter = FilterSubjects;

            RefreshCommand = new RelayCommand(_ => RefreshAll());
            SaveAssignmentsCommand = new RelayCommand(_ => SaveAssignments());
            AddAssignmentCommand = new RelayCommand(_ => AddAssignment() , _ => SelectedSubject != null);
            DeleteAssignmentCommand = new RelayCommand(_ => DeleteSelectedAssignment() , _ => SelectedAssignment != null);
            ClearGroupSearchCommand = new RelayCommand(_ => ClearGroupSearch());
            ClearSemesterAssignmentsCommand = new RelayCommand(_ => ClearSemesterAssignments());
            ClearTeacherAssignmentsCommand = new RelayCommand(
                _ => ClearTeacherAssignments() ,
                _ => SelectedAssignment != null && SelectedAssignment .SelectedTeacherId .HasValue);

            StatusText = "Выберите группу, семестр и предмет.";

            LoadDictionaries();
        }

        private void LoadDictionaries ( )
        {
            try
            {
                LoadGroups();
                LoadTeachers();
                LoadRooms();

                if ( Groups .Count > 0 )
                    SelectedGroup = Groups[0];
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка загрузки справочников:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void LoadGroups ( )
        {
            Groups .Clear();

            var groups = _groupService .GetAll()
                .OrderBy(g => GetCourseText(g))
                .ThenBy(g => g .Name)
                .ToList();

            foreach ( var group in groups )
                Groups .Add(group);

            LoadCourses();

            GroupsView?.Refresh();
        }

        private void LoadCourses ( )
        {
            Courses .Clear();
            Courses .Add("Все курсы");

            var courses = Groups
                .Select(g => GetCourseText(g))
                .Where(c => !string .IsNullOrWhiteSpace(c))
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            foreach ( var course in courses )
                Courses .Add(course);

            SelectedCourse = "Все курсы";
        }

        private void LoadTeachers ( )
        {
            Teachers .Clear();

            var teachers = _teacherService .GetAll()
                .OrderBy(t => t .FullName)
                .ToList();

            foreach ( var teacher in teachers )
                Teachers .Add(teacher);
        }

        private void LoadRooms ( )
        {
            Rooms .Clear();

            var rooms = _roomService .GetAll()
                .OrderBy(r => r .Number)
                .ToList();

            foreach ( var room in rooms )
                Rooms .Add(room);
        }

        private bool FilterGroups (object obj)
        {
            var group = obj as Group;

            if ( group == null )
                return false;

            if ( !string .IsNullOrWhiteSpace(SelectedCourse) &&
                SelectedCourse != "Все курсы" )
            {
                string groupCourse = GetCourseText(group);

                if ( groupCourse != SelectedCourse )
                    return false;
            }

            if ( !string .IsNullOrWhiteSpace(GroupSearchText) )
            {
                string search = GroupSearchText .Trim() .ToLower();

                string groupName = group .Name == null ? "" : group .Name .ToLower();
                string groupCourse = GetCourseText(group) .ToLower();

                return groupName .Contains(search) || groupCourse .Contains(search);
            }

            return true;
        }

        private bool FilterSubjects (object obj)
        {
            var subject = obj as WorkloadSubjectItem;

            if ( subject == null )
                return false;

            if ( string .IsNullOrWhiteSpace(SubjectSearchText) )
                return true;

            string search = SubjectSearchText .Trim() .ToLower();

            string name = subject .SubjectName == null ? "" : subject .SubjectName .ToLower();
            string index = subject .ItemIndex == null ? "" : subject .ItemIndex .ToLower();

            return name .Contains(search) || index .Contains(search);
        }

        private string GetCourseText (Group group)
        {
            if ( group == null )
                return "";

            return Convert .ToString(group .Course);
        }

        private void ClearGroupSearch ( )
        {
            GroupSearchText = "";
            SelectedCourse = "Все курсы";

            GroupsView?.Refresh();
        }

        private void LoadSemestersForSelectedGroup ( )
        {
            Semesters .Clear();
            Subjects .Clear();
            Assignments .Clear();

            SelectedSubject = null;
            SelectedAssignment = null;

            if ( SelectedGroup == null )
                return;

            try
            {
                var semesters = _assignmentService .GetSemestersByGroup(SelectedGroup .Id);

                foreach ( var semester in semesters )
                    Semesters .Add(semester);

                if ( Semesters .Count > 0 )
                {
                    int firstSemester = Semesters[0];

                    if ( SelectedSemester != firstSemester )
                        SelectedSemester = firstSemester;
                    else
                        LoadSubjects();
                }
                else
                {
                    SelectedSemester = 0;

                    MessageBox .Show(
                        "Для выбранной группы не найдены семестры в учебном плане." ,
                        "Нет данных" ,
                        MessageBoxButton .OK ,
                        MessageBoxImage .Warning);
                }
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка загрузки семестров:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void LoadSubjects ( )
        {
            Subjects .Clear();
            Assignments .Clear();

            SelectedSubject = null;
            SelectedAssignment = null;

            if ( SelectedGroup == null || SelectedSemester <= 0 )
                return;

            try
            {
                var items = _assignmentService .GetWorkloadSubjects(
                    SelectedGroup .Id ,
                    SelectedSemester);

                foreach ( var item in items )
                    Subjects .Add(item);

                SubjectsView?.Refresh();

                if ( Subjects .Count > 0 )
                    SelectedSubject = Subjects[0];

                StatusText = "Загружено предметов: " + Subjects .Count;
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка загрузки предметов нагрузки:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void LoadAssignmentsForSelectedSubject ( )
        {
            Assignments .Clear();
            SelectedAssignment = null;

            if ( SelectedSubject == null )
                return;

            try
            {
                var rows = _assignmentService .GetAssignmentsForSubject(
                    SelectedSubject .GroupId ,
                    SelectedSubject .Semester ,
                    SelectedSubject .CurriculumItemId);

                foreach ( var row in rows )
                {
                    PrepareAssignmentRow(row);
                    Assignments .Add(row);
                }
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка загрузки назначений:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void PrepareAssignmentRow (WorkloadAssignmentRow row)
        {
            row .TeacherChangedAction = OnAssignmentTeacherChanged;
        }

        private void OnAssignmentTeacherChanged (WorkloadAssignmentRow row)
        {
            if ( row == null || !row .SelectedTeacherId .HasValue )
                return;

            try
            {
                int? roomId = _assignmentService .GetTeacherPriorityRoomId(row .SelectedTeacherId .Value);

                if ( roomId .HasValue )
                    row .SelectedRoomId = roomId .Value;
            }
            catch
            {
                // Если кабинет не удалось определить, просто оставляем выбор кабинета вручную.
            }
        }

        private void AddAssignment ( )
        {
            if ( SelectedSubject == null )
                return;

            decimal remaining = SelectedSubject .RemainingHours;

            var row = new WorkloadAssignmentRow
            {
                AssignmentId = 0 ,
                GroupId = SelectedSubject .GroupId ,
                CurriculumItemId = SelectedSubject .CurriculumItemId ,
                Semester = SelectedSubject .Semester ,
                Hours = remaining > 0 ? remaining : 0 ,
                Comment = ""
            };

            PrepareAssignmentRow(row);

            Assignments .Add(row);
            SelectedAssignment = row;
        }

        private void SaveAssignments ( )
        {
            if ( SelectedSubject == null )
            {
                MessageBox .Show(
                    "Выберите предмет." ,
                    "Сохранение" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Warning);

                return;
            }

            try
            {
                var rowsToSave = Assignments
                    .Where(x => !x .IsEmpty || x .AssignmentId > 0)
                    .ToList();

                var invalidRows = rowsToSave
                    .Where(x => !x .IsValidForSave && x .AssignmentId == 0)
                    .ToList();

                if ( invalidRows .Count > 0 )
                {
                    MessageBox .Show(
                        "В новых строках назначения нужно выбрать преподавателя и указать часы." ,
                        "Проверка данных" ,
                        MessageBoxButton .OK ,
                        MessageBoxImage .Warning);

                    return;
                }

                decimal totalHours = rowsToSave
                    .Where(x => x .SelectedTeacherId .HasValue && x .Hours > 0)
                    .Sum(x => x .Hours);

                if ( SelectedSubject .TeacherHours > 0 && totalHours > SelectedSubject .TeacherHours )
                {
                    MessageBoxResult confirm = MessageBox .Show(
                        "Назначенные часы превышают часы по учебному плану.\n\n" +
                        "План: " + SelectedSubject .TeacherHours + "\n" +
                        "Назначено: " + totalHours + "\n\n" +
                        "Сохранить всё равно?" ,
                        "Превышение часов" ,
                        MessageBoxButton .YesNo ,
                        MessageBoxImage .Warning);

                    if ( confirm != MessageBoxResult .Yes )
                        return;
                }

                _assignmentService .SaveAssignments(rowsToSave);

                StatusText = "Сохранено: " + DateTime .Now .ToString("HH:mm:ss");

                int subjectId = SelectedSubject .CurriculumItemId;

                LoadSubjects();

                SelectedSubject = Subjects .FirstOrDefault(x => x .CurriculumItemId == subjectId);

                StatusText = "Сохранено: " + DateTime .Now .ToString("HH:mm:ss");
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка сохранения назначений:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteSelectedAssignment ( )
        {
            if ( SelectedAssignment == null )
                return;

            if ( SelectedAssignment .AssignmentId <= 0 )
            {
                Assignments .Remove(SelectedAssignment);
                SelectedAssignment = null;
                return;
            }

            MessageBoxResult result = MessageBox .Show(
                "Удалить выбранное назначение преподавателя?" ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Question);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _assignmentService .DeleteAssignment(SelectedAssignment .AssignmentId);

                MessageBox .Show(
                    "Назначение удалено." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                int subjectId = SelectedSubject .CurriculumItemId;

                LoadSubjects();

                SelectedSubject = Subjects .FirstOrDefault(x => x .CurriculumItemId == subjectId);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления назначения:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void ClearTeacherAssignments ( )
        {
            if ( SelectedGroup == null || SelectedSemester <= 0 )
                return;

            if ( SelectedAssignment == null || !SelectedAssignment .SelectedTeacherId .HasValue )
            {
                MessageBox .Show(
                    "Выберите назначение с преподавателем." ,
                    "Очистка преподавателя" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Warning);

                return;
            }

            int teacherId = SelectedAssignment .SelectedTeacherId .Value;
            var teacher = Teachers .FirstOrDefault(t => t .Id == teacherId);

            string teacherName = teacher == null ? "выбранного преподавателя" : teacher .FullName;

            MessageBoxResult result = MessageBox .Show(
                "Очистить всю нагрузку преподавателя:\n\n" +
                teacherName +
                "\n\nпо группе \"" + SelectedGroup .Name + "\" за " +
                SelectedSemester + " семестр?" ,
                "Подтверждение очистки" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Question);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _assignmentService .DeleteAssignmentsByTeacherGroupAndSemester(
                    teacherId ,
                    SelectedGroup .Id ,
                    SelectedSemester);

                MessageBox .Show(
                    "Нагрузка преподавателя очищена." ,
                    "Очистка преподавателя" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                LoadSubjects();
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка очистки нагрузки преподавателя:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void ClearSemesterAssignments ( )
        {
            if ( SelectedGroup == null || SelectedSemester <= 0 )
            {
                MessageBox .Show(
                    "Выберите группу и семестр." ,
                    "Удаление нагрузки семестра" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Warning);

                return;
            }

            MessageBoxResult result = MessageBox .Show(
                "Удалить всю назначенную нагрузку группы \"" +
                SelectedGroup .Name +
                "\" за " +
                SelectedSemester +
                " семестр?\n\n" +
                "Учебный план и список предметов удалены не будут." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _assignmentService .DeleteAssignmentsByGroupAndSemester(
                    SelectedGroup .Id ,
                    SelectedSemester);

                MessageBox .Show(
                    "Нагрузка семестра удалена." ,
                    "Удаление нагрузки" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                LoadSubjects();
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления нагрузки семестра:\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void RefreshAll ( )
        {
            LoadSubjects();
        }
    }
}