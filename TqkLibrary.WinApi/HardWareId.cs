using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace TqkLibrary.WinApi
{
    /// <summary>
    /// 
    /// </summary>
    public static class HardWareId
    {
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static string? GetVolumeSerialNumber()
        {
            using ManagementObject dsk = new ManagementObject("win32_logicaldisk.deviceid=\"c:\"");
            dsk.Get();
            return dsk["VolumeSerialNumber"]?.ToString();
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static string? GetProcessorID()
        {
            return GetFirstProperty("Select ProcessorId From Win32_processor", "ProcessorId");
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static string? GetMainboardSerial()
        {
            return GetFirstProperty("Select SerialNumber From Win32_BaseBoard", "SerialNumber");
        }

        static string? GetFirstProperty(string query, string propertyName)
        {
            using ManagementObjectSearcher mbs = new ManagementObjectSearcher(query);
            using ManagementObjectCollection mbsList = mbs.Get();
            string? result = string.Empty;
            bool found = false;
            foreach (ManagementBaseObject mo in mbsList)
            {
                using (mo)
                {
                    if (!found)
                    {
                        result = mo[propertyName]?.ToString();
                        found = true;
                    }
                }
            }
            return result;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="salt"></param>
        /// <returns></returns>
        public static string? CalcHashVolumeSerialNumber(string salt)
        {
            string? volumeserial = GetVolumeSerialNumber();
            using (SHA256 sHA256 = SHA256.Create())
            {
                byte[] bytes = sHA256.ComputeHash(Encoding.ASCII.GetBytes($"{volumeserial}|{salt}"));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++) builder.Append(bytes[i].ToString("x2"));
                return builder.ToString();
            }
        }
    }
}