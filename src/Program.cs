using System;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("桌面日历清单")]
[assembly: AssemblyDescription("本地离线桌面日历与日常任务清单挂件")]
[assembly: AssemblyProduct("桌面日历清单")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DesktopCalendarTodo
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\DesktopCalendarTodoWidget_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("桌面日历清单已经在运行中（可查看桌面或右下角系统托盘图标）。", "桌面日历清单", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow mainWin = new MainWindow();
            app.Run(mainWin);

            GC.KeepAlive(_singleInstanceMutex);
        }
    }
}
