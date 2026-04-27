using Schedule_Generator .ViewModels;
using System .Windows .Controls;

namespace Schedule_Generator .Views .Pages
{
    public partial class ImportView : UserControl
    {
        public ImportView ( )
        {
            InitializeComponent();
            DataContext = new ImportViewModel();
        }
    }
}