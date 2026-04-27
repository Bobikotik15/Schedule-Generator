using Schedule_Generator .Core;
using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using Schedule_Generator .Views .Windows;
using System;
using System .Security .Principal;
using System .Windows;
using System .Windows .Input;

namespace Schedule_Generator .ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private string _login;
        private string _password;
        private string _errorMessage;

        private readonly AuthService _authService;

        public LoginViewModel ( )
        {
            _authService = new AuthService();
            LoginCommand = new RelayCommand(ExecuteLogin);

        }

        public string Login
        {
            get => _login;
            set => SetProperty(ref _login , value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password , value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage , value);
        }
       
        public ICommand LoginCommand { get; }

        private void ExecuteLogin (object obj)
        {
            var user = _authService .Authenticate(Login , Password);

            if ( user == null )
            {
                ErrorMessage = "Неверный логин или пароль.";
                return;
            }

            MainWindow mainWindow = new MainWindow();
            mainWindow .Show();

            foreach ( Window window in Application .Current .Windows )
            {
                if ( window is LoginWindow )
                {
                    window .Close();
                    break;
                }
            }

        }
     

    }
}