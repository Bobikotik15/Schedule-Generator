using Schedule_Generator .ViewModels;
using System .Windows .Controls;

namespace Schedule_Generator .Views .Pages
{
    public partial class DashboardView : UserControl
    {
        public DashboardView ( )
        {
            InitializeComponent();
            DataContext = new DashboardViewModel();
        }
    }
}