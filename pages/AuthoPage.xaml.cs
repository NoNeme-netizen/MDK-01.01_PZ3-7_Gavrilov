using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;
using PZ3.Models;
using PZ3.Services;

namespace PZ3.pages
{
    public partial class AuthoPage : Page
    {
        private static readonly int[] LockoutSeconds = new int[] { 3, 6, 18 };
        private const bool LockoutEnabled = true;
        private static int failedAttempts;
        private static int lockoutLevel;
        private static DateTime lockoutEndTime = DateTime.MinValue;

        private readonly AuthService authService = new AuthService();
        private DispatcherTimer lockoutTimer;

        public AuthoPage()
        {
            InitializeComponent();

            lockoutTimer = new DispatcherTimer();
            lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            lockoutTimer.Tick += LockoutTimer_Tick;

            Loaded += AuthoPage_Loaded;
        }

        private void AuthoPage_Loaded(object sender, RoutedEventArgs e)
        {
            txtLogin.Text = "";
            txtPassword.Password = "";
            txtPasswordVisible.Text = "";

            UpdateScreenState();
        }

        private void UpdateScreenState()
        {
            if (DateTime.Now < lockoutEndTime)
            {
                SetControlsEnabled(false);
                lblLockout.Visibility = Visibility.Visible;
                UpdateLockoutLabel();
                lockoutTimer.Start();
                return;
            }

            SetControlsEnabled(true);
            lblLockout.Visibility = Visibility.Collapsed;

            if (failedAttempts > 0)
            {
                GenerateCaptcha();
                ShowAttemptsLeft();
            }
            else
            {
                HideCaptcha();
                lblAttempts.Visibility = Visibility.Collapsed;
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (DateTime.Now < lockoutEndTime)
                return;

            string login = txtLogin.Text.Trim();
            string password = GetEnteredPassword();

            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль!");
                return;
            }

            if (failedAttempts > 0 && txtCaptcha.Text.Trim() != tblCaptcha.Text)
            {
                MessageBox.Show("Неверно введена капча!");
                GenerateCaptcha();
                return;
            }

            AuthorizedUser user = authService.CheckUser(login, password);

            if (user == null)
            {
                SaveLoginAttempt(login, false, "Неверный логин или пароль");

                failedAttempts++;
                txtPassword.Password = "";
                txtPasswordVisible.Text = "";

                if (failedAttempts >= 3)
                {
                    MessageBox.Show("Три неудачные попытки подряд. Вход временно заблокирован!");
                    StartLockout();
                    return;
                }

                MessageBox.Show("Вы ввели логин или пароль неверно!");
                GenerateCaptcha();
                ShowAttemptsLeft();
                return;
            }

            SaveLoginAttempt(login, true, null);

            failedAttempts = 0;
            lockoutLevel = 0;
            lblAttempts.Visibility = Visibility.Collapsed;

            MessageBox.Show("Вы вошли как: " + user.Login + " (" + user.Role + ")");
            OpenPageForRole(user);
        }

        private void SaveLoginAttempt(string login, bool isSuccess, string failReason)
        {
            try
            {
                PhotoCenterEntities1 db = PhotoCenterEntities1.GetContext();

                LoginHistory record = new LoginHistory();
                record.UserLogin = login;
                record.AttemptTime = DateTime.Now;
                record.IsSuccess = isSuccess;
                record.FailReason = failReason;

                db.LoginHistory.Add(record);
                db.SaveChanges();
            }
            catch (Exception error)
            {
                MessageBox.Show("Не удалось записать попытку входа в журнал: " + error.Message);
            }
        }

        private void StartLockout()
        {
            if (!LockoutEnabled)
            {
                failedAttempts = 0;
                HideCaptcha();
                lblAttempts.Visibility = Visibility.Collapsed;
                return;
            }
            int index = Math.Min(lockoutLevel, LockoutSeconds.Length - 1);
            int seconds = LockoutSeconds[index];

            lockoutLevel++;
            lockoutEndTime = DateTime.Now.AddSeconds(seconds);

            failedAttempts = 0;
            HideCaptcha();
            lblAttempts.Visibility = Visibility.Collapsed;

            SetControlsEnabled(false);
            lblLockout.Visibility = Visibility.Visible;
            UpdateLockoutLabel();

            lockoutTimer.Start();
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            if (DateTime.Now >= lockoutEndTime)
                EndLockout();
            else
                UpdateLockoutLabel();
        }

        private void UpdateLockoutLabel()
        {
            int secondsLeft = (int)Math.Ceiling((lockoutEndTime - DateTime.Now).TotalSeconds);

            if (secondsLeft < 0)
                secondsLeft = 0;

            lblLockout.Text = "Превышено число попыток. Повторный ввод доступен через: " + secondsLeft + " сек.";
        }

        private void EndLockout()
        {
            lockoutTimer.Stop();
            lockoutEndTime = DateTime.MinValue;

            SetControlsEnabled(true);
            lblLockout.Visibility = Visibility.Collapsed;

            failedAttempts = 0;
            HideCaptcha();
            lblAttempts.Visibility = Visibility.Collapsed;
        }

        private void SetControlsEnabled(bool isEnabled)
        {
            txtLogin.IsEnabled = isEnabled;
            txtPassword.IsEnabled = isEnabled;
            txtPasswordVisible.IsEnabled = isEnabled;
            txtCaptcha.IsEnabled = isEnabled;
            btnRefreshCaptcha.IsEnabled = isEnabled;
            btnLogin.IsEnabled = isEnabled;
            chkShowPassword.IsEnabled = isEnabled;
        }

        private void GenerateCaptcha()
        {
            tblCaptcha.Visibility = Visibility.Visible;
            txtCaptcha.Visibility = Visibility.Visible;
            btnRefreshCaptcha.Visibility = Visibility.Visible;
            txtCaptcha.Text = "";

            tblCaptcha.Text = CaptchaGenerator.GenerateCaptchaText(6);
            tblCaptcha.TextDecorations = TextDecorations.Strikethrough;
        }

        private void HideCaptcha()
        {
            tblCaptcha.Text = "";
            tblCaptcha.Visibility = Visibility.Collapsed;
            txtCaptcha.Text = "";
            txtCaptcha.Visibility = Visibility.Collapsed;
            btnRefreshCaptcha.Visibility = Visibility.Collapsed;
        }

        private void ShowAttemptsLeft()
        {
            lblAttempts.Text = "Осталось попыток: " + (3 - failedAttempts);
            lblAttempts.Visibility = Visibility.Visible;
        }

        private void btnRefreshCaptcha_Click(object sender, RoutedEventArgs e)
        {
            GenerateCaptcha();
        }

        private void chkShowPassword_Checked(object sender, RoutedEventArgs e)
        {
            txtPasswordVisible.Text = txtPassword.Password;
            txtPasswordVisible.Visibility = Visibility.Visible;
            txtPassword.Visibility = Visibility.Collapsed;
        }

        private void chkShowPassword_Unchecked(object sender, RoutedEventArgs e)
        {
            txtPassword.Password = txtPasswordVisible.Text;
            txtPassword.Visibility = Visibility.Visible;
            txtPasswordVisible.Visibility = Visibility.Collapsed;
        }

        private string GetEnteredPassword()
        {
            if (chkShowPassword.IsChecked == true)
                return txtPasswordVisible.Text.Trim();

            return txtPassword.Password.Trim();
        }

        private void btnEnterGuests_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ClientPage(null, "Гость"));
        }

        private void OpenPageForRole(AuthorizedUser user)
        {
            switch (user.Role)
            {
                case "Клиент":
                case "Client":
                    NavigationService.Navigate(new ClientPage(user, user.Role));
                    break;

                default:
                    MessageBox.Show("Для роли \"" + user.Role + "\" страница пока не создана.");
                    break;
            }
        }
    }
}