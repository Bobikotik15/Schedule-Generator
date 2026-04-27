using Schedule_Generator .Models;

namespace Schedule_Generator .Services
{
    public class AuthService
    {
        public User Authenticate (string login , string password)
        {
            if ( login == "admin" && password == "1234" )
            {
                return new User
                {
                    Id = 1 ,
                    Login = "admin" ,
                    Password = "1234" ,
                    Role = "Administrator"
                };
            }

            return null;
        }
    }
}