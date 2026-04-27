using Schedule_Generator .ViewModels;
using System;
using System .Collections .Generic;
using System .Linq;
using System .Text;
using System .Threading .Tasks;
using System .Windows;
using Schedule_Generator .Core;
using Schedule_Generator .Services;
using Schedule_Generator .Views .Windows;
using System .Windows .Input;

namespace Schedule_Generator .Views .Windows
{
    public partial class LoginWindow : Window
    {
        public LoginWindow ( )
        {
            InitializeComponent();
            DataContext = new LoginViewModel();
        }
       
        private void Window_KeyDown (object sender , KeyEventArgs e)
        {
            if ( e .Key == Key .Enter && DataContext is LoginViewModel vm )
            {
                if ( vm .LoginCommand .CanExecute(null) )
                    vm .LoginCommand .Execute(null);
            }
        }

    }

   
}

