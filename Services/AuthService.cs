using System;
using System.Linq;
using System.Windows;
using PZ3.Models;

namespace PZ3.Services
{
    public class AuthService
    {
       
            public AuthorizedUser CheckUser(string login, string password)
            {
                PhotoCenterEntities1 db = new PhotoCenterEntities1();

                Users user = db.Users.FirstOrDefault(u => u.Login == login);

                if (user == null)
                {
                    MessageBox.Show("Такого логина в базе нет: " + login);
                    return null;
                }

                string inputHash = Hash.HashPassword(password, user.Salt);

                if (inputHash != user.PasswordHash)
                    return null;

                AuthorizedUser result = new AuthorizedUser();
                result.UserID = user.UserID;
                result.Login = user.Login;
                result.Role = user.Role;

                return result;
            }
        }
    }