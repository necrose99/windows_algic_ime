//Program.cs
using System;

namespace WindowsAlgicIme
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            App app = new App();
            app.Run();
        }
    }
}
