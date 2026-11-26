using System;
using System.Diagnostics; 
using System.Text;        
using System.Threading;   
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfApp1
{
    /// <summary>
    /// Логика взаимодействия для окна MainWindow.xaml.
    /// partial означает, что вторая часть этого класса автоматически генерируется из XAML-разметки.
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            // Инициализирует все визуальные элементы из MainWindow.xaml (кнопку, LogTextBox и т.д.)
            InitializeComponent();
        }

        // Обработчик нажатия кнопки "Запустить оба потока" (привязан в XAML через Click="BtnStart_Click")
        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            // Очищаем поле логов перед новым запуском
            LogTextBox.Clear();
            Log("[Главный поток] Старт приложения и запуск потоков.");

            // Создаём два отдельных фоновых потока, чтобы интерфейс окна не «зависал» во время ожидания
            Thread thread1 = new Thread(RunNotepadTask);
            Thread thread2 = new Thread(RunCmdTask);

            // Запускаем оба потока параллельно
            thread1.Start();
            thread2.Start();
        }

        // Метод для безопасного вывода логов из любого потока в ваш LogTextBox.
        // В WPF менять элементы интерфейса (TextBox) разрешено ТОЛЬКО из главного (UI) потока.
        private void Log(string message)
        {
            // CheckAccess() возвращает false, если метод вызван НЕ из главного потока UI
            if (!Dispatcher.CheckAccess())
            {
                // Передаём вызов Log(message) в очередь главного потока через Dispatcher и выходим
                Dispatcher.Invoke(() => Log(message));
                return;
            }

            // Здесь мы уже гарантированно в главном потоке: дописываем строку и прокручиваем вниз
            LogTextBox.AppendText(message + Environment.NewLine);
            LogTextBox.ScrollToEnd();
        }

        // Задача для Потока 1: запуск Блокнота, ожидание 3 секунды и принудительное закрытие
        private void RunNotepadTask()
        {
            Log("[Поток 1] Запуск потока.");
            try
            {
                Log("[Поток 1] Запуск Notepad.......");

                // using гарантирует освобождение системных ресурсов объекта Process после завершения блока
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "notepad.exe", // Имя запускаемой программы
                        UseShellExecute = true,   // Запуск через оболочку Windows (стандартный способ для GUI-программ)
                        CreateNoWindow = false
                    };

                    // Запускаем Блокнот
                    process.Start();

                    Log("[Поток 1] Notepad запущен и автоматическое завершение через 3 секунды");

                    // Приостанавливаем ТОЛЬКО Поток 1 на 3000 мс (3 секунды); окно приложения при этом остаётся отзывчивым
                    Thread.Sleep(3000);

                    Log("[Поток 1] Ожидание завершения Notepad...");

                    // Находим запущенный процесс по имени "Notepad" и завершаем его (Kill).
                    // Примечание: в новых версиях Windows 11 notepad.exe может запускаться как дочерний процесс,
                    // поэтому ищут реальный процесс по имени, а не закрывают стартовый объект process напрямую.
                    var realProcess = Process.GetProcessesByName("Notepad")[0];
                    realProcess.Kill();

                    Log("[Поток 1] Notepad корректно завершен");
                }
            }
            catch (Exception ex)
            {
                // Перехватываем возможные ошибки (например, если Блокнот закрыли вручную раньше 3 секунд)
                Log($"[Поток 1] Ошибка: {ex.Message}");
            }
            Log("[Поток 1] Завершение работы потока.");
        }

        // Задача для Потока 2: скрытый запуск cmd.exe с командой dir и чтение её вывода
        private void RunCmdTask()
        {
            Log("[Поток 2] Запуск потока.");
            try
            {
                Log("[Поток 2] Запуск командной строки (cmd.exe) с командой dir.");

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c dir",                      // /c — выполнить команду dir и сразу закрыть cmd
                    RedirectStandardOutput = true,             // Перенаправляем текстовый вывод команды в нашу программу
                    UseShellExecute = false,                   // Для перенаправления ввода/вывода должно быть false
                    CreateNoWindow = true,                     // Не показывать чёрное окно консоли пользователю
                    StandardOutputEncoding = Encoding.GetEncoding(866) // Кодировка CP866 для корректной кириллицы из cmd
                };

                using (Process cmdProcess = Process.Start(startInfo))
                {
                    if (cmdProcess != null)
                    {
                        // Считываем весь результат работы команды dir из перенаправленного потока вывода
                        string result = cmdProcess.StandardOutput.ReadToEnd();
                        // Ждём полного завершения процесса cmd.exe
                        cmdProcess.WaitForExit();

                        Log("[Поток 2] Результаты выполнения команды dir:");
                        Log(result);
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"[Поток 2] Ошибка: {ex.Message}");
            }
            Log("[Поток 2] Завершение работы потока.");
        }
    }
}
