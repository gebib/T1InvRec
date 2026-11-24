using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Layout;

namespace T1InvRec.Client;

/// <summary>
///     Reads CPU, GPU, RAM, and connected displays for the hardware rank ladder.
///     Failures fall back to safe placeholders so menus still open.
/// </summary>
internal static class SystemHardwareProbe {
    public static HardwareProfile Collect(IntPtr window) {
        var profile = new HardwareProfile {
            CpuName = ReadCpuName(),
            GpuName = ReadGpuName(),
            RamMegabytes = ReadRamMegabytes(),
            Displays = ReadDisplays(window)
        };
        if (profile.Displays.Count == 0) {
            var desktop = DisplayPolicy.NativeDesktopSize(window);
            profile.Displays.Add(new HardwareDisplay {
                Width = Math.Max(desktop.Width, LetterboxMath.DesignWidth),
                Height = Math.Max(desktop.Height, LetterboxMath.DesignHeight),
                Primary = true
            });
        }

        return profile;
    }

    private static string ReadCpuName() {
        try {
            if (OperatingSystem.IsWindows()) {
                using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                var name = key?.GetValue("ProcessorNameString") as string;
                if (!string.IsNullOrWhiteSpace(name)) {
                    return name.Trim();
                }
            }
        } catch (Exception) {
        }

        try {
            if (File.Exists("/proc/cpuinfo")) {
                foreach (var line in File.ReadLines("/proc/cpuinfo")) {
                    if (line.StartsWith("model name", StringComparison.OrdinalIgnoreCase)) {
                        var split = line.IndexOf(':');
                        if (split >= 0) {
                            return line[(split + 1)..].Trim();
                        }
                    }
                }
            }
        } catch (Exception) {
        }

        return Environment.ProcessorCount + " logical processors";
    }

    private static string ReadGpuName() {
        try {
            var best = "";
            foreach (var adapter in GraphicsAdapter.Adapters) {
                var name = adapter.Description?.Trim() ?? "";
                if (name.Length == 0 || name.Contains("Basic Render", StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                if (best.Length == 0 || adapter == GraphicsAdapter.DefaultAdapter) {
                    best = name;
                }
            }

            if (best.Length > 0) {
                return best;
            }

            var fallback = GraphicsAdapter.DefaultAdapter?.Description?.Trim();
            if (!string.IsNullOrWhiteSpace(fallback)) {
                return fallback;
            }
        } catch (Exception) {
        }

        return "Unknown GPU";
    }

    private static int ReadRamMegabytes() {
        if (OperatingSystem.IsWindows()) {
            try {
                var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
                if (GlobalMemoryStatusEx(ref status) && status.TotalPhys > 0) {
                    return (int)Math.Min(int.MaxValue, status.TotalPhys / (1024UL * 1024UL));
                }
            } catch (Exception) {
            }
        }

        try {
            var info = GC.GetGCMemoryInfo();
            if (info.TotalAvailableMemoryBytes > 0) {
                return (int)Math.Min(int.MaxValue, info.TotalAvailableMemoryBytes / (1024L * 1024L));
            }
        } catch (Exception) {
        }

        return 0;
    }

    private static List<HardwareDisplay> ReadDisplays(IntPtr window) {
        var list = new List<HardwareDisplay>();
        try {
            var count = SdlWindow.GetNumVideoDisplays();
            var primary = 0;
            if (window != IntPtr.Zero) {
                var index = SdlWindow.GetWindowDisplayIndex(window);
                if (index >= 0) {
                    primary = index;
                }
            }

            for (var i = 0; i < count; i++) {
                if (!SdlWindow.TryGetMaxDisplayMode(i, out var width, out var height)) {
                    continue;
                }

                list.Add(new HardwareDisplay {
                    Width = width,
                    Height = height,
                    Primary = i == primary
                });
            }
        } catch (Exception) {
        }

        if (list.Count == 0) {
            try {
                var adapter = GraphicsAdapter.DefaultAdapter;
                var mode = adapter.CurrentDisplayMode;
                if (mode.Width > 0 && mode.Height > 0) {
                    list.Add(new HardwareDisplay {
                        Width = mode.Width,
                        Height = mode.Height,
                        Primary = true
                    });
                }
            } catch (Exception) {
            }
        }

        return list;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx status);
}
