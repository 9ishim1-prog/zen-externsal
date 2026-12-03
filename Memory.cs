using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using ZenExternal.M;

namespace ZenExternal.Native
{
    /// <summary>
    /// Thin wrapper around a handle to RobloxPlayerBeta with the read/write
    /// primitives the rest of the cheat uses.
    /// </summary>
    public sealed class Memory : IDisposable
    {
        public IntPtr Handle { get; private set; }
        public int Pid { get; private set; }
        public ulong ModuleBase { get; private set; }
        public IntPtr Window { get; private set; }
        public string ModuleName = "RobloxPlayerBeta.exe";

        public bool IsAttached { get { return Handle != IntPtr.Zero && ProcessAlive(); } }

        public bool Attach()
        {
            var procs = Process.GetProcessesByName("RobloxPlayerBeta");
            foreach (var proc in procs)
            {
                if (proc.MainWindowHandle == IntPtr.Zero)
                    continue;

                var handle = Win32.OpenProcess(Win32.PROCESS_ALL_ACCESS, false, proc.Id);
                if (handle == IntPtr.Zero)
                    handle = Win32.OpenProcess(Win32.PROCESS_QUERY_INFORMATION | Win32.PROCESS_VM_READ, false, proc.Id);
                if (handle == IntPtr.Zero)
                    continue;

                var baseAddr = GetModuleBase(proc.Id, ModuleName);
                if (baseAddr == 0)
                {
                    Win32.CloseHandle(handle);
                    continue;
                }

                Handle = handle;
                Pid = proc.Id;
                ModuleBase = baseAddr;
                Window = proc.MainWindowHandle;
                return true;
            }

            return false;
        }

        private bool ProcessAlive()
        {
            try
            {
                using (var p = Process.GetProcessById(Pid))
                    return !p.HasExited;
            }
            catch
            {
                return false;
            }
        }

        private static ulong GetModuleBase(int pid, string moduleName)
        {
            var snapshot = Win32.CreateToolhelp32Snapshot(Win32.TH32CS_SNAPMODULE | Win32.TH32CS_SNAPMODULE32, (uint)pid);
            if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
                return 0;

            try
            {
                var entry = new Win32.MODULEENTRY32();
                entry.dwSize = (uint)Marshal.SizeOf(typeof(Win32.MODULEENTRY32));
                if (!Win32.Module32First(snapshot, ref entry))
                    return 0;

                do
                {
                    if (string.Equals(entry.szModule, moduleName, StringComparison.OrdinalIgnoreCase))
                        return (ulong)entry.modBaseAddr.ToInt64();
                } while (Win32.Module32Next(snapshot, ref entry));
            }
            finally
            {
                Win32.CloseHandle(snapshot);
            }

            return 0;
        }

        public bool Read(ulong address, byte[] buffer, int size)
        {
            if (address < 0x10000 || buffer == null || size <= 0 || size > buffer.Length)
                return false;

            return Win32.ReadProcessMemory(Handle, address, buffer, size, out var read) && (int)read == size;
        }

        public bool Write(ulong address, byte[] buffer)
        {
            if (address < 0x10000 || buffer == null || buffer.Length == 0)
                return false;

            return Win32.WriteProcessMemory(Handle, address, buffer, buffer.Length, out var written)
                   && (int)written == buffer.Length;
        }

        public ulong ReadU64(ulong address)
        {
            var tmp = new byte[8];
            return Read(address, tmp, 8) ? BitConverter.ToUInt64(tmp, 0) : 0;
        }

        public int ReadI32(ulong address)
        {
            var tmp = new byte[4];
            return Read(address, tmp, 4) ? BitConverter.ToInt32(tmp, 0) : 0;
        }

        public float ReadF32(ulong address)
        {
            var tmp = new byte[4];
            return Read(address, tmp, 4) ? BitConverter.ToSingle(tmp, 0) : 0f;
        }

        public Vector3 ReadVector3(ulong address)
        {
            var tmp = new byte[12];
            if (!Read(address, tmp, 12))
                return default(Vector3);

            return new Vector3(
                BitConverter.ToSingle(tmp, 0),
                BitConverter.ToSingle(tmp, 4),
                BitConverter.ToSingle(tmp, 8));
        }

        public Vector2 ReadVector2(ulong address)
        {
            var tmp = new byte[8];
            if (!Read(address, tmp, 8))
                return default(Vector2);

            return new Vector2(BitConverter.ToSingle(tmp, 0), BitConverter.ToSingle(tmp, 4));
        }

        public float[] ReadFloats(ulong address, int count)
        {
            var bytes = new byte[count * 4];
            if (!Read(address, bytes, bytes.Length))
                return null;

            var result = new float[count];
            for (var i = 0; i < count; i++)
                result[i] = BitConverter.ToSingle(bytes, i * 4);
            return result;
        }

        /// <summary>
        /// Reads a MSVC std::string (data ptr at +0x00, length int32 at +0x10).
        /// Strings shorter than 16 bytes live inline in the header buffer.
        /// </summary>
        public string ReadStdString(ulong address, int maxLength = 128)
        {
            var header = new byte[24];
            if (!Read(address, header, 24))
                return null;

            var length = BitConverter.ToInt32(header, 16);
            if (length <= 0 || length > maxLength)
                return null;

            byte[] raw;
            if (length < 16)
            {
                raw = header;
            }
            else
            {
                var ptr = BitConverter.ToUInt64(header, 0);
                raw = new byte[length];
                if (!Read(ptr, raw, length))
                    return null;
            }

            for (var i = 0; i < length; i++)
            {
                if (raw[i] < 0x20 || raw[i] > 0x7E)
                    return null;
            }

            return Encoding.UTF8.GetString(raw, 0, length);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                Win32.CloseHandle(Handle);
                Handle = IntPtr.Zero;
            }
        }
    }
}
