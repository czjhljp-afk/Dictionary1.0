using System.Threading;
using System.IO;
using CefSharp;
using CefSharp.WinForms;

namespace Dictionary
{
    internal static class Program
    {
        private static Mutex? mutex = null;

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 创建互斥体，确保只有一个实例运行
            bool createdNew;
            mutex = new Mutex(true, "Global\\DictionaryApp_SingleInstance_Mutex_2024", out createdNew);

            if (!createdNew)
            {
                // 如果互斥体已存在，说明已有实例在运行
                MessageBox.Show("程序已经在运行！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                mutex = null;
                return;
            }

            try
            {
                // 初始化CefSharp并设置手机User-Agent
                CefSettings settings = new CefSettings();
                settings.UserAgent = "Mozilla/5.0 (Linux; Android 10; SM-G973F) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/110.0.0.0 Mobile Safari/537.36";
                // 设置缓存路径，解决警告
                string cachePath = Path.Combine(Application.StartupPath, "cef_cache");
                settings.RootCachePath = cachePath;
                Cef.Initialize(settings);
                ApplicationConfiguration.Initialize();

                // 创建主窗口并显示
                Form1 mainForm = new Form1();
                mainForm.Show();

                // 启动消息循环，直到所有窗口都关闭
                Application.Run();
            }
            finally
            {
                // 关闭CefSharp
                Cef.Shutdown();

                // 释放互斥体
                if (mutex != null)
                {
                    mutex.ReleaseMutex();
                    mutex.Dispose();
                }
            }
        }
    }
}