using System;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("猫爪同频")]
[assembly: AssemblyProduct("猫爪同频")]
[assembly: AssemblyDescription("跟随键鼠动作的 Windows 桌面猫")]
[assembly: AssemblyVersion("2.13.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace KeyPaw
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool firstInstance;
            using (var showPet = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\KeyPaw.Show.1"))
            using (var instance = new Mutex(true, @"Local\KeyPaw.Instance.1", out firstInstance))
            {
                if (!firstInstance)
                {
                    showPet.Set();
                    return;
                }

                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                var window = new PetWindow(Settings.Load());
                RegisteredWaitHandle wait = ThreadPool.RegisterWaitForSingleObject(showPet, (state, timedOut) =>
                    app.Dispatcher.BeginInvoke((Action)window.Reveal), null, Timeout.Infinite, false);
                try
                {
                    app.Run(window);
                }
                finally
                {
                    wait.Unregister(null);
                    instance.ReleaseMutex();
                }
            }
        }
    }
}
