using Schedule_Generator .Core;
using System .Collections .ObjectModel;

namespace Schedule_Generator .ViewModels
{
    public class WorkloadViewModel : BaseViewModel
    {
        public string Title => "Нагрузка";
        public string Description => "Учебная нагрузка преподавателей.";

        public ObservableCollection<WorkloadRow> Workloads { get; set; }

        public WorkloadViewModel ( )
        {
            Workloads = new ObservableCollection<WorkloadRow>
            {
                new WorkloadRow { Teacher = "Иванов И.И.", Subject = "БД", Hours = 120, Remaining = 40 },
                new WorkloadRow { Teacher = "Петрова А.С.", Subject = "Программирование", Hours = 140, Remaining = 20 }
            };
        }
    }

    public class WorkloadRow
    {
        public string Teacher { get; set; }
        public string Subject { get; set; }
        public int Hours { get; set; }
        public int Remaining { get; set; }
    }
}