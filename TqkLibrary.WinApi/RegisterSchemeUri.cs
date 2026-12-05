using Microsoft.Win32;
using System.Linq;

namespace TqkLibrary.WinApi
{
    /// <summary>
    /// 
    /// </summary>
    public static class RegisterSchemeUri
    {
        /// <summary>
        ///
        /// </summary>
        /// <param name="scheme"></param>
        /// <param name="exePath">Path to the executable. If it already contains <c>%1</c> it is written as-is (full command line), otherwise it is written as <c>"exePath" "%1"</c>.</param>
        /// <returns>false if exist, true when success</returns>
        /// <exception cref="System.ArgumentNullException"></exception>
        /// <exception cref="System.Security.SecurityException"></exception>
        /// <exception cref="System.ObjectDisposedException"></exception>
        /// <exception cref="System.UnauthorizedAccessException"></exception>
        /// <exception cref="System.IO.IOException"></exception>
        public static bool Register(string scheme, string exePath)
        {
            // registry key khong phan biet hoa thuong: OpenSubKey cung vay, tranh ghi de handler cua app khac
            if (Exists(scheme)) return false;
            else
            {
                using (RegistryKey key = Registry.ClassesRoot.CreateSubKey(scheme))
                {
                    using (var key_shell = key.CreateSubKey("shell"))
                    {
                        key.SetValue("", "URL: Foo Protocol");
                        key.SetValue("URL Protocol", "");
                        using (var key_open = key_shell.CreateSubKey("open"))
                        using (var key_command = key_open.CreateSubKey("command")) key_command.SetValue("", BuildCommand(exePath));
                    }
                }
            }
            return true;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="scheme"></param>
        /// <returns></returns>
        public static bool UnRegister(string scheme)
        {
            if (Exists(scheme))
            {
                Registry.ClassesRoot.DeleteSubKeyTree(scheme);
                return true;
            }
            else return false;
        }

        static bool Exists(string scheme)
        {
            using RegistryKey? key = Registry.ClassesRoot.OpenSubKey(scheme);
            return key is not null;
        }

        static string BuildCommand(string exePath)
        {
            if (exePath is null) throw new System.ArgumentNullException(nameof(exePath));
            if (exePath.Contains("%1")) return exePath;
            return $"\"{exePath.Trim('"')}\" \"%1\"";
        }
    }
}