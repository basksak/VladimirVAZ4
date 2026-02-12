using Microsoft.EntityFrameworkCore;
using PhoneNumbers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Data.SqlClient;
using VladimirVAZ3.Data;

namespace VladimirVAZ3.Scripts
{
    class CheckData
    {
        #region Singleton Implementation
        private static readonly Lazy<CheckData> lazy = new(() => new CheckData());

        public static CheckData Instance => lazy.Value;
        #endregion

        #region Fields and Properties
        private Registration _mainWindow;
        private readonly List<ContentControl> _queueMessage = new List<ContentControl>();
        #endregion

        private AppDbContext _dbContext = new();

        private char[] _category;
        private CheckData()
        {
            // Ничего не делаем, так как экземпляр должен быть уникальным
        }

        public void AttachMainWindow(Registration mainWindow)
        {
            _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));
        }
        
        public async Task<bool> CheckDataAndAdd()
        {
            if (!ValidateFields(out string error))
            {
                Show(error);
                return false;
            }
    
            string[] fio = _mainWindow.FIO.Text.Split(' ');

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            
            try
            {
                _dbContext.ChangeTracker.Clear();
                await _dbContext.Client.AddAsync(new Client
                {
                    Name = fio[0],
                    Surname = fio[1],
                    Fathername = fio[2],
                    SeriesPassport = int.Parse(_mainWindow.DataSeriesPassport.Text),
                    NumberPassport = int.Parse(_mainWindow.DataNumberPassport.Text),
                    NumberDriversRools = long.Parse(_mainWindow.NumberDriversRool.Text),
                    Phone = _mainWindow.NumberPhone.Text,
                    DateBirthday = _mainWindow.DateBirthday.SelectedDate!.Value,
                    DateReceivesRools = _mainWindow.DateRool.SelectedDate!.Value,
                    Category = _category,
                    Stage = DateTime.Now.Year - _mainWindow.DateRool.SelectedDate.Value.Year
                });
                await _dbContext.SaveChangesAsync();

                await _dbContext.Users.AddAsync(new Users
                {
                    Login = _mainWindow.Login.Text,
                    Password = _mainWindow.Password.Text,
                    Mail = _mainWindow.Email.Text,
                    UserID = _dbContext.Client.OrderBy(x => x.id).LastAsync().Result.id
                });

                await _dbContext.SaveChangesAsync();
                
                ShowMessageService.Instance.Show(Colors.LightGreen, StaticValues.Instance.MessageIcon.ElementAt(2), "Успешная регистрация");
                await transaction.CommitAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                 string msg = ExtractSqlUniqueMessage(ex);
                 Show(msg);
                 return false;
            }
        
        }


        private string ExtractSqlUniqueMessage(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sql && 
                (sql.Number == 2627 || sql.Number == 2601))
            {
                if (sql.Message.Contains("UQ_PassportNumber"))
                    return "Паспорт с такими данными уже зарегистрирован";
    
                if (sql.Message.Contains("UQ_Login"))
                    return "Такой логин уже существует";
    
                if (sql.Message.Contains("UQ_Mail"))
                    return "Такой email уже зарегистрирован";
    
                return ex.Message;
            }
    
            return "Ошибка сохранения данных";
        }

        private bool ValidateFields(out string message) 
        {
            message = "";
    
            if (_mainWindow is null)
            {
                message = "Главное окно не привязано";
                return false;
            }
    
            if (string.IsNullOrWhiteSpace(_mainWindow.FIO.Text) ||
                string.IsNullOrWhiteSpace(_mainWindow.DataNumberPassport.Text) ||
                string.IsNullOrWhiteSpace(_mainWindow.DataSeriesPassport.Text) ||
                string.IsNullOrWhiteSpace(_mainWindow.NumberDriversRool.Text) ||
                string.IsNullOrWhiteSpace(_mainWindow.NumberPhone.Text))
            {
                message = "Все поля должны быть заполнены";
                return false;
            }
    
            var fio = _mainWindow.FIO.Text.Split(' ');
            if (fio.Length != 3)
            {
                message = "ФИО введено неверно. Формат: Фамилия Имя Отчество";
                return false;
            }
    
            if (_mainWindow.DataSeriesPassport.Text.Length != 4)
            {
                message = "Серия паспорта должна содержать 4 цифры";
                return false;
            }
    
            if (_mainWindow.DataNumberPassport.Text.Length != 8)
            {
                message = "Номер паспорта должен содержать 8 цифр";
                return false;
            }
    
            if (_mainWindow.NumberDriversRool.Text.Length != 12)
            {
                message = "Водительское удостоверение должно содержать 12 символов";
                return false;
            }
    
            if (_mainWindow.DateRool.SelectedDate is null ||
                _mainWindow.DateBirthday.SelectedDate is null)
            {
                message = "Даты не должны быть пустыми";
                return false;
            }

            if (!IsValidEmail())
            {
                message = "Не валидный формат почты";
                return false;
            }

            if (!IsValidInternationalPhoneNumber(_mainWindow.NumberPhone.Text))
            {
                message = "Не валидный формат телефона";
                return false;
            }
    
            if (!CheckCategory(out message))
                return false;
    
            return true;
        }
        
        private void Show(string text)
        {
            ShowMessageService.Instance.Show(
                Colors.LightPink,
                StaticValues.Instance.MessageIcon.ElementAt(0),
                text
            );
        }

        private bool IsValidEmail()
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(_mainWindow.Email.Text);
                return addr.Address == _mainWindow.Email.Text;
            }
            catch
            {
                return false;
            }
        }
        
        private bool IsValidInternationalPhoneNumber(string input)
        {
            PhoneNumberUtil phoneUtil = PhoneNumberUtil.GetInstance();
            try
            {
                PhoneNumber parsedNumber = phoneUtil.Parse($"{input}", ""); // Строка "" означает автоопределение страны
                return phoneUtil.IsValidNumber(parsedNumber);
            }
            catch (NumberParseException)
            {
                return false;
            }
        }
        
        private bool CheckCategory(out string Message)
        {
            List<ComboBox> boxes = FindVisualChildren<ComboBox>(_mainWindow.ListCategory).ToList();
            List<char> Category = [];
            HashSet<string> uniqueCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase); // Храним уникальные строки
            bool anySelected = false;

            foreach (var box in boxes)
            {
                string? selectedValue = string.Empty;

                if (box.SelectedItem is Label selectedLabel) selectedValue = selectedLabel.Content?.ToString();

                if (!string.IsNullOrEmpty(selectedValue))
                {
                    anySelected = true;

                    // Пробуем добавить категорию в уникальный набор
                    if (!uniqueCategories.Add(selectedValue))
                    {
                        Message = $"Категория указана дважды";
                        return false;
                    }

                    Category.Add(char.Parse(selectedValue));
                }
            }

            if (!anySelected)
            {
                Message = "Нужно выбрать хотя бы одну категорию";
                return false;
            }

            _category = Category.ToArray();
            Message = string.Empty;
            return true;
        }
        
        public static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj != null)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
                {
                    DependencyObject child = VisualTreeHelper.GetChild(depObj, i);
                    if (child is T typedChild)
                    {
                        yield return typedChild;
                    }

                    foreach (T otherTypedChild in FindVisualChildren<T>(child))
                    {
                        yield return otherTypedChild;
                    }
                }
            }
        }
    }
}
