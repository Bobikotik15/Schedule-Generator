using Schedule_Generator .Core;

namespace Schedule_Generator .ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        public string Title => "Добро пожаловать в систему генерации расписания";
        public string Description => "На этом этапе приоритет: импорт данных, работа с базой данных и отображение информации в интерфейсе.";
    }
}