// Finds the game's main process and switches on its Node inspector (same mechanism as process._debugProcess).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;

namespace NaTrainer
{
    public static class Native
    {
        public const string ExeName = "No Asteroids.exe";

        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr OpenFileMappingW(uint access, bool inherit, string name);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr MapViewOfFile(IntPtr h, uint access, uint hi, uint lo, UIntPtr bytes);
        [DllImport("kernel32.dll")] static extern bool UnmapViewOfFile(IntPtr p);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateRemoteThread(IntPtr proc, IntPtr attr, UIntPtr stack, IntPtr start, IntPtr param, uint flags, out uint tid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        /// <summary>PID of the Electron main process (the one without --type=), or 0.</summary>
        public static int FindMainPid()
        {
            // Fast path (no WMI): the main process is the one that owns the game window.
            try
            {
                foreach (var p in Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(ExeName)))
                    if (!p.HasExited && p.MainWindowHandle != IntPtr.Zero) return p.Id;
            }
            catch (Exception) { }
            // No window yet (game still starting): ask WMI for the process without --type=, but never wait more than 3 s.
            int found = 0;
            var t = new System.Threading.Thread(delegate ()
            {
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='" + ExeName + "'"))
                        foreach (ManagementObject o in s.Get())
                        {
                            var cl = o["CommandLine"] as string ?? "";
                            if (cl.IndexOf("--type=", StringComparison.Ordinal) < 0) { found = Convert.ToInt32(o["ProcessId"]); return; }
                        }
                }
                catch (Exception) { }
            });
            t.IsBackground = true; t.Start();
            if (!t.Join(3000)) return 0;
            return found;
        }

        /// <summary>Asks the running game to open its Node inspector on 127.0.0.1:9229 (does not touch any game file).</summary>
        public static string EnableInspector(int pid)
        {
            IntPtr proc = OpenProcess(0x2 | 0x400 | 0x8 | 0x20 | 0x10, false, pid);
            if (proc == IntPtr.Zero) return "OpenProcess failed (" + Marshal.GetLastWin32Error() + "). Run the trainer as the same user as the game.";
            IntPtr map = IntPtr.Zero, view = IntPtr.Zero;
            try
            {
                map = OpenFileMappingW(0x4, false, "node-debug-handler-" + pid);
                if (map == IntPtr.Zero) return "debug handler not found (" + Marshal.GetLastWin32Error() + ")";
                view = MapViewOfFile(map, 0x4, 0, 0, (UIntPtr)(uint)IntPtr.Size);
                if (view == IntPtr.Zero) return "MapViewOfFile failed";
                IntPtr handler = Marshal.ReadIntPtr(view);
                uint tid;
                IntPtr th = CreateRemoteThread(proc, IntPtr.Zero, UIntPtr.Zero, handler, IntPtr.Zero, 0, out tid);
                if (th == IntPtr.Zero) return "CreateRemoteThread failed (" + Marshal.GetLastWin32Error() + ")";
                CloseHandle(th);
                return null;
            }
            finally
            {
                if (view != IntPtr.Zero) UnmapViewOfFile(view);
                if (map != IntPtr.Zero) CloseHandle(map);
                CloseHandle(proc);
            }
        }
    }
}
