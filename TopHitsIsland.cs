using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace TopHitsIsland
{
    public static class Program
    {
        private const string MutexName = "Local\\TopHitsIsland_SingleInstance_v1";
        public static string BaseDir = "";
        public static string LaunchScriptPath = "";

        [STAThread]
        public static int Run(string baseDir, string scriptPath)
        {
            BaseDir = baseDir;
            LaunchScriptPath = scriptPath;

            try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072; } catch { }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew) return 0;

                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                var win = new IslandWindow();
                app.MainWindow = win;
                win.Show();
                app.Run();
                return 0;
            }
        }
    }

    static class Native
    {
        [DllImport("kernel32.dll")]
        public static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int WM_INPUT = 0x00FF;
        public const uint RID_INPUT = 0x10000003;
        public const uint RIDEV_INPUTSINK = 0x00000100;
        public const uint RIM_TYPEHID = 2;
        public const uint RIDI_PREPARSEDDATA = 0x20000005;

        public const ushort USAGE_PAGE_GENERIC = 0x01;
        public const ushort USAGE_X = 0x30;
        public const ushort USAGE_Y = 0x31;
        public const ushort USAGE_PAGE_DIGITIZER = 0x0D;
        public const ushort USAGE_TOUCHPAD = 0x05;
        public const ushort USAGE_TIP_SWITCH = 0x42;
        public const ushort USAGE_CONTACT_COUNT = 0x54;

        public const int HIDP_INPUT = 0;
        public const uint HIDP_STATUS_SUCCESS = 0x00110000;

        public const int WH_MOUSE_LL = 14;
        public const int WM_MOUSEMOVE = 0x0200;

        public const byte VK_VOLUME_DOWN = 0xAE;
        public const byte VK_VOLUME_UP = 0xAF;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [StructLayout(LayoutKind.Explicit, Size = 72)]
        public struct HIDP_VALUE_CAPS
        {
            [FieldOffset(0)] public ushort UsagePage;
            [FieldOffset(2)] public byte ReportID;
            [FieldOffset(6)] public ushort LinkCollection;
            [FieldOffset(12)] public byte IsRange;
            [FieldOffset(40)] public int LogicalMin;
            [FieldOffset(44)] public int LogicalMax;
            [FieldOffset(56)] public ushort UsageMin;
            [FieldOffset(58)] public ushort UsageMax;
        }

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetCaps(IntPtr PreparsedData, out HIDP_CAPS Capabilities);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetValueCaps(int ReportType, [Out] HIDP_VALUE_CAPS[] ValueCaps, ref ushort ValueCapsLength, IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetUsageValue(int ReportType, ushort UsagePage, ushort LinkCollection, ushort Usage, out uint UsageValue, IntPtr PreparsedData, IntPtr Report, uint ReportLength);

        [DllImport("hid.dll")]
        public static extern uint HidP_GetUsages(int ReportType, ushort UsagePage, ushort LinkCollection, [Out] ushort[] UsageList, ref uint UsageLength, IntPtr PreparsedData, IntPtr Report, uint ReportLength);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        public static void SendVolumeKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void TrimMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
        }
    }

    sealed class TouchpadDeviceInfo : IDisposable
    {
        public IntPtr PreparsedData;
        public ushort ContactLinkCollection;
        public ushort ContactCountLinkCollection;
        public bool HasContactCount;
        public int MinX, MaxX;
        public int MinY, MaxY;
        public bool Valid;

        public static TouchpadDeviceInfo FromDeviceHandle(IntPtr hDevice)
        {
            var info = new TouchpadDeviceInfo();
            uint size = 0;
            Native.GetRawInputDeviceInfo(hDevice, Native.RIDI_PREPARSEDDATA, IntPtr.Zero, ref size);
            if (size == 0) return info;

            IntPtr pp = Marshal.AllocHGlobal((int)size);
            if (Native.GetRawInputDeviceInfo(hDevice, Native.RIDI_PREPARSEDDATA, pp, ref size) == unchecked((uint)-1))
            {
                Marshal.FreeHGlobal(pp);
                return info;
            }

            Native.HIDP_CAPS caps;
            if (Native.HidP_GetCaps(pp, out caps) != Native.HIDP_STATUS_SUCCESS ||
                caps.UsagePage != Native.USAGE_PAGE_DIGITIZER ||
                caps.Usage != Native.USAGE_TOUCHPAD)
            {
                Marshal.FreeHGlobal(pp);
                return info;
            }

            info.PreparsedData = pp;
            ushort valCount = caps.NumberInputValueCaps;
            bool foundX = false, foundY = false;

            if (valCount > 0)
            {
                var vcaps = new Native.HIDP_VALUE_CAPS[valCount];
                if (Native.HidP_GetValueCaps(Native.HIDP_INPUT, vcaps, ref valCount, pp) == Native.HIDP_STATUS_SUCCESS)
                {
                    for (int i = 0; i < valCount; i++)
                    {
                        var vc = vcaps[i];
                        if (vc.UsagePage == Native.USAGE_PAGE_GENERIC && vc.UsageMin == Native.USAGE_X && !foundX && vc.LogicalMax > vc.LogicalMin)
                        {
                            info.ContactLinkCollection = vc.LinkCollection;
                            info.MinX = vc.LogicalMin;
                            info.MaxX = vc.LogicalMax;
                            foundX = true;
                        }
                        else if (vc.UsagePage == Native.USAGE_PAGE_GENERIC && vc.UsageMin == Native.USAGE_Y && !foundY && vc.LogicalMax > vc.LogicalMin)
                        {
                            if (!foundX || vc.LinkCollection == info.ContactLinkCollection)
                            {
                                info.MinY = vc.LogicalMin;
                                info.MaxY = vc.LogicalMax;
                                foundY = true;
                            }
                        }
                        else if (vc.UsagePage == Native.USAGE_PAGE_DIGITIZER && vc.UsageMin == Native.USAGE_CONTACT_COUNT)
                        {
                            info.ContactCountLinkCollection = vc.LinkCollection;
                            info.HasContactCount = true;
                        }
                    }
                }
            }

            info.Valid = foundX && foundY;
            return info;
        }

        public void Dispose()
        {
            if (PreparsedData != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(PreparsedData);
                PreparsedData = IntPtr.Zero;
            }
        }
    }

    enum EdgeZone { None, Right, Top }

    sealed class TouchEdgeController : IDisposable
    {
        private readonly Dictionary<IntPtr, TouchpadDeviceInfo> _devices = new Dictionary<IntPtr, TouchpadDeviceInfo>();
        private readonly Action _onNextTrack;
        private readonly Action _onPrevTrack;
        private IntPtr _mouseHook = IntPtr.Zero;
        private Native.LowLevelMouseProc _mouseProc;

        public bool Enabled { get; set; }

        private bool _wasDown;
        private double _startX, _startY;
        private double _lastStepY;
        private EdgeZone _zone = EdgeZone.None;
        private volatile bool _gestureLocked;
        private bool _trackFired;
        private DateTime _lastTouchTime = DateTime.MinValue;

        public TouchEdgeController(Action onNextTrack, Action onPrevTrack)
        {
            Enabled = true;
            _onNextTrack = onNextTrack;
            _onPrevTrack = onPrevTrack;
        }

        public void Attach(IntPtr hwnd)
        {
            var rid = new Native.RAWINPUTDEVICE[1];
            rid[0].usUsagePage = Native.USAGE_PAGE_DIGITIZER;
            rid[0].usUsage = Native.USAGE_TOUCHPAD;
            rid[0].dwFlags = Native.RIDEV_INPUTSINK;
            rid[0].hwndTarget = hwnd;
            Native.RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));

            _mouseProc = MouseHookCallback;
            _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, Native.GetModuleHandle(null), 0);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Enabled && _gestureLocked && wParam == (IntPtr)Native.WM_MOUSEMOVE)
            {
                if ((DateTime.UtcNow - _lastTouchTime).TotalMilliseconds <= 350)
                {
                    return (IntPtr)1;
                }
                _gestureLocked = false;
            }
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        public IntPtr WndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_INPUT && Enabled)
            {
                ProcessRawInput(lParam);
            }
            return IntPtr.Zero;
        }

        private void ProcessRawInput(IntPtr hRawInput)
        {
            uint size = 0;
            uint hdrSize = (uint)Marshal.SizeOf(typeof(Native.RAWINPUTHEADER));
            Native.GetRawInputData(hRawInput, Native.RID_INPUT, IntPtr.Zero, ref size, hdrSize);
            if (size == 0 || size > 65536) return;

            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (Native.GetRawInputData(hRawInput, Native.RID_INPUT, buf, ref size, hdrSize) != size) return;

                var hdr = (Native.RAWINPUTHEADER)Marshal.PtrToStructure(buf, typeof(Native.RAWINPUTHEADER));
                if (hdr.dwType != Native.RIM_TYPEHID) return;

                TouchpadDeviceInfo dev;
                if (!_devices.TryGetValue(hdr.hDevice, out dev))
                {
                    dev = TouchpadDeviceInfo.FromDeviceHandle(hdr.hDevice);
                    _devices[hdr.hDevice] = dev;
                }
                if (!dev.Valid) return;

                uint sizeHid = (uint)Marshal.ReadInt32(buf, (int)hdrSize);
                uint count = (uint)Marshal.ReadInt32(buf, (int)hdrSize + 4);
                int dataOffset = (int)hdrSize + 8;

                for (uint i = 0; i < count; i++)
                {
                    IntPtr reportPtr = IntPtr.Add(buf, dataOffset + (int)(i * sizeHid));
                    ProcessReport(dev, reportPtr, sizeHid);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        private void ProcessReport(TouchpadDeviceInfo dev, IntPtr reportPtr, uint reportLen)
        {
            DateTime now = DateTime.UtcNow;
            // If >120ms elapsed since last touch packet, force a fresh touch start (prevents stale edge state)
            if (_wasDown && (now - _lastTouchTime).TotalMilliseconds > 120)
            {
                ResetGesture();
            }
            _lastTouchTime = now;

            if (dev.HasContactCount)
            {
                uint cc;
                if (Native.HidP_GetUsageValue(Native.HIDP_INPUT, Native.USAGE_PAGE_DIGITIZER, dev.ContactCountLinkCollection, Native.USAGE_CONTACT_COUNT, out cc, dev.PreparsedData, reportPtr, reportLen) == Native.HIDP_STATUS_SUCCESS)
                {
                    if (cc > 1) { ResetGesture(); return; }
                }
            }

            ushort[] usages = new ushort[8];
            uint uLen = (uint)usages.Length;
            bool tipDown = false;
            if (Native.HidP_GetUsages(Native.HIDP_INPUT, Native.USAGE_PAGE_DIGITIZER, dev.ContactLinkCollection, usages, ref uLen, dev.PreparsedData, reportPtr, reportLen) == Native.HIDP_STATUS_SUCCESS)
            {
                for (int i = 0; i < uLen; i++)
                {
                    if (usages[i] == Native.USAGE_TIP_SWITCH) { tipDown = true; break; }
                }
            }

            if (!tipDown) { ResetGesture(); return; }

            uint rawX, rawY;
            if (Native.HidP_GetUsageValue(Native.HIDP_INPUT, Native.USAGE_PAGE_GENERIC, dev.ContactLinkCollection, Native.USAGE_X, out rawX, dev.PreparsedData, reportPtr, reportLen) != Native.HIDP_STATUS_SUCCESS)
                return;
            if (Native.HidP_GetUsageValue(Native.HIDP_INPUT, Native.USAGE_PAGE_GENERIC, dev.ContactLinkCollection, Native.USAGE_Y, out rawY, dev.PreparsedData, reportPtr, reportLen) != Native.HIDP_STATUS_SUCCESS)
                return;

            double nx = Math.Max(0.0, Math.Min(1.0, (double)((int)rawX - dev.MinX) / Math.Max(1, dev.MaxX - dev.MinX)));
            double ny = Math.Max(0.0, Math.Min(1.0, (double)((int)rawY - dev.MinY) / Math.Max(1, dev.MaxY - dev.MinY)));

            if (!_wasDown)
            {
                _wasDown = true;
                _startX = nx;
                _startY = ny;
                _lastStepY = ny;
                _gestureLocked = false;
                _trackFired = false;

                // Strictly flush to the very outer border: Right >= 94% (6% strip), Top <= 8% (8% strip)
                if (nx >= 0.94 && ny >= 0.10 && ny <= 0.90) _zone = EdgeZone.Right;
                else if (ny <= 0.08 && nx >= 0.14 && nx <= 0.86) _zone = EdgeZone.Top;
                else _zone = EdgeZone.None;
                return;
            }

            if (_zone == EdgeZone.None) return;

            double dx = nx - _startX;
            double dy = ny - _startY;

            if (_zone == EdgeZone.Right)
            {
                // Must stay strictly inside the right border strip during the entire gesture
                if (nx < 0.90)
                {
                    _zone = EdgeZone.None;
                    _gestureLocked = false;
                    return;
                }

                if (!_gestureLocked)
                {
                    if (Math.Abs(dx) > 0.04) { _zone = EdgeZone.None; return; }
                    if (Math.Abs(dy) >= 0.035 && Math.Abs(dy) > Math.Abs(dx) * 2.0)
                    {
                        _gestureLocked = true;
                        _lastStepY = ny;
                    }
                    return;
                }

                const double stepThresh = 0.032;
                double deltaY = ny - _lastStepY;
                while (Math.Abs(deltaY) >= stepThresh)
                {
                    bool up = deltaY < 0;
                    _lastStepY += up ? -stepThresh : stepThresh;
                    deltaY = ny - _lastStepY;
                    Native.SendVolumeKey(up ? Native.VK_VOLUME_UP : Native.VK_VOLUME_DOWN);
                }
            }
            else if (_zone == EdgeZone.Top)
            {
                // Must stay strictly inside the top border strip during the entire gesture
                if (ny > 0.12)
                {
                    _zone = EdgeZone.None;
                    _gestureLocked = false;
                    return;
                }

                if (!_gestureLocked)
                {
                    if (Math.Abs(dy) > 0.04) { _zone = EdgeZone.None; return; }
                    if (Math.Abs(dx) >= 0.04 && Math.Abs(dx) > Math.Abs(dy) * 2.0)
                    {
                        _gestureLocked = true;
                    }
                    return;
                }

                if (!_trackFired && Math.Abs(dx) >= 0.14)
                {
                    _trackFired = true;
                    if (dx > 0) _onNextTrack();
                    else _onPrevTrack();
                }
            }
        }

        private void ResetGesture()
        {
            _wasDown = false;
            _zone = EdgeZone.None;
            _gestureLocked = false;
            _trackFired = false;
        }

        public void Dispose()
        {
            if (_mouseHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
            foreach (var kv in _devices) kv.Value.Dispose();
            _devices.Clear();
        }
    }

    sealed class TrackItem
    {
        public string Id;
        public string Title;
        public string Artist;
        public int Rank;
        public double DurationSec;
        public string LocalPath;
        public string StreamUrl;
        public DateTime ResolvedAt;
    }

    sealed class IslandWindow : Window
    {
        private const string PlaylistUrl = "https://www.youtube.com/playlist?list=PL4fGSI1pDJn5tdVDtIAZArERm_vv4uFCR";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "Lesyevalist";

        private const double CollapsedW = 122;
        private const double CollapsedH = 7;
        private const double ExpandedW = 356;
        private const double ExpandedH = 70;

        private readonly Border _pill;
        private readonly Grid _collapsedGrid;
        private readonly Grid _expandedGrid;
        private readonly Border _artBorder;
        private readonly Image _artImage;
        private readonly TextBlock _titleText;
        private readonly TextBlock _subText;
        private readonly TextBlock _playBtnText;
        private readonly Border _progressFill;
        private readonly Ellipse _liveDot;
        private readonly Rectangle[] _eqBars = new Rectangle[3];

        private readonly List<TrackItem> _tracks = new List<TrackItem>();
        private readonly object _trackLock = new object();
        private readonly object _ytDlpLock = new object();
        private readonly object _playerLock = new object();
        private readonly DispatcherTimer _collapseTimer;
        private readonly DispatcherTimer _uiTimer;
        private readonly Random _rng = new Random();

        private Process _ffplayProc;
        private Process _activeYtDlpProc;
        private DateTime _playStartedUtc = DateTime.MinValue;
        private double _playOffsetSec = 0;
        private double _currentDurationSec = 180;
        private int _resumeRetries = 0;
        private volatile bool _stopIntentional = false;
        private string _ffplayPath = "ffplay.exe";

        private WinForms.NotifyIcon _tray;
        private WinForms.ToolStripMenuItem _trayStatus;
        private WinForms.ToolStripMenuItem _trayPlayPause;
        private WinForms.ToolStripMenuItem _trayShuffle;
        private WinForms.ToolStripMenuItem _trayTouchpad;
        private WinForms.ToolStripMenuItem _trayAutostart;
        private TouchEdgeController _touchEdge;

        private int _currentIndex = -1;
        private int _loadGeneration = 0;
        private bool _isPlaying = false;
        private bool _isExpanded = false;
        private bool _isHovering = false;
        private bool _shuffle = true;
        private volatile bool _closing = false;
        private string _ytDlpPath = "yt-dlp.exe";

        public IslandWindow()
        {
            Title = "Lesyevalist";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = false;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;

            Width = ExpandedW + 32;
            Height = ExpandedH + 26;
            PositionTopCenter();

            // Root container keeps the pill anchored to top-center
            var root = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 0, 0),
                Background = Brushes.Transparent,
            };

            // Tight hit-zone matching the collapsed bar so it only opens when intentionally hovered on desktop
            var hoverCatch = new Border
            {
                Width = CollapsedW,
                Height = CollapsedH + 6,
                Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Cursor = Cursors.Hand,
            };
            root.Children.Add(hoverCatch);

            _pill = new Border
            {
                Width = CollapsedW,
                Height = CollapsedH,
                CornerRadius = new CornerRadius(CollapsedH / 2.0),
                Background = new SolidColorBrush(Color.FromArgb(175, 16, 18, 24)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(0.8),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                ClipToBounds = true,
                Cursor = Cursors.Hand,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 18,
                    ShadowDepth = 4,
                    Opacity = 0.45
                }
            };

            var pillContent = new Grid();

            // Collapsed minimal translucent bar with tiny breathing dot
            _collapsedGrid = new Grid { Opacity = 1 };
            _liveDot = new Ellipse
            {
                Width = 4,
                Height = 4,
                Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0),
                Opacity = 0.85,
            };
            _collapsedGrid.Children.Add(_liveDot);
            pillContent.Children.Add(_collapsedGrid);

            // Expanded Apple Dynamic Island layout
            _expandedGrid = new Grid
            {
                Opacity = 0,
                IsHitTestVisible = false,
                Margin = new Thickness(12, 0, 12, 0),
            };
            _expandedGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
            _expandedGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _expandedGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Album Art
            _artImage = new Image { Stretch = Stretch.UniformToFill };
            _artBorder = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromRgb(28, 32, 44)),
                ClipToBounds = true,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = _artImage,
            };
            Grid.SetColumn(_artBorder, 0);
            _expandedGrid.Children.Add(_artBorder);

            // Center Track Info + Progress Bar
            var infoStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0),
            };

            _titleText = new TextBlock
            {
                Text = "Lesyevalist",
                Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            _subText = new TextBlock
            {
                Text = "Liste yükleniyor…",
                Foreground = new SolidColorBrush(Color.FromArgb(185, 203, 213, 225)),
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                FontSize = 10.5,
                Margin = new Thickness(0, 1, 0, 5),
                TextTrimming = TextTrimming.CharacterEllipsis,
            };

            var progressTrack = new Border
            {
                Height = 3,
                CornerRadius = new CornerRadius(1.5),
                Background = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255)),
                ClipToBounds = true,
            };
            _progressFill = new Border
            {
                Height = 3,
                Width = 0,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(1.5),
                Background = new LinearGradientBrush(
                    Color.FromRgb(56, 189, 248),
                    Color.FromRgb(129, 140, 248),
                    0),
            };
            progressTrack.Child = _progressFill;

            infoStack.Children.Add(_titleText);
            infoStack.Children.Add(_subText);
            infoStack.Children.Add(progressTrack);
            Grid.SetColumn(infoStack, 1);
            _expandedGrid.Children.Add(infoStack);

            // Right Controls + Mini Equalizer
            var rightPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };

            var eqPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Height = 16,
            };
            for (int i = 0; i < 3; i++)
            {
                var bar = new Rectangle
                {
                    Width = 2.5,
                    Height = 4,
                    RadiusX = 1.2,
                    RadiusY = 1.2,
                    Fill = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(1, 0, 1, 0),
                };
                _eqBars[i] = bar;
                eqPanel.Children.Add(bar);
            }
            rightPanel.Children.Add(eqPanel);

            rightPanel.Children.Add(MakeIconButton("\uE892", 12, (s, e) => PrevTrack(true)));
            var playBtn = MakeIconButton("\uE768", 14, (s, e) => TogglePlayPause());
            _playBtnText = (TextBlock)playBtn.Child;
            rightPanel.Children.Add(playBtn);
            rightPanel.Children.Add(MakeIconButton("\uE893", 12, (s, e) => NextTrack(true)));

            Grid.SetColumn(rightPanel, 2);
            _expandedGrid.Children.Add(rightPanel);

            pillContent.Children.Add(_expandedGrid);
            _pill.Child = pillContent;
            _pill.SizeChanged += (s, e) =>
            {
                _pill.CornerRadius = new CornerRadius(Math.Max(3.5, _pill.ActualHeight / 2.0));
            };
            root.Children.Add(_pill);
            Content = root;

            // Hover & click behavior
            root.MouseEnter += (s, e) => { _isHovering = true; ExpandIsland(false); };
            root.MouseLeave += (s, e) => { _isHovering = false; ScheduleCollapse(1100); };

            _collapseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3400) };
            _collapseTimer.Tick += (s, e) =>
            {
                _collapseTimer.Stop();
                if (!_isHovering) CollapseIsland();
            };

            _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            Loaded += OnLoaded;
            SourceInitialized += OnSourceInitialized;
            SystemEvents.DisplaySettingsChanged += (s, e) => Dispatcher.BeginInvoke(new Action(PositionTopCenter));
        }

        private Border MakeIconButton(string glyph, double size, MouseButtonEventHandler onClick)
        {
            var tb = new TextBlock
            {
                Text = glyph,
                FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                FontSize = size,
                Foreground = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var b = new Border
            {
                Width = 26,
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Thickness(1, 0, 1, 0),
                Child = tb,
            };
            b.MouseEnter += (s, e) => b.Background = new SolidColorBrush(Color.FromArgb(42, 255, 255, 255));
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) => { e.Handled = true; onClick(s, e); };
            return b;
        }

        private void SendToDesktopLayer()
        {
            try
            {
                var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    Native.SetWindowPos(hwnd, Native.HWND_BOTTOM, 0, 0, 0, 0,
                        Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                }
            }
            catch { }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE, ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
            SendToDesktopLayer();
            Activated += (s, ev) => SendToDesktopLayer();

            _touchEdge = new TouchEdgeController(
                () => Dispatcher.BeginInvoke(new Action(() => NextTrack(true))),
                () => Dispatcher.BeginInvoke(new Action(() => PrevTrack(true)))
            );
            var src = HwndSource.FromHwnd(hwnd);
            if (src != null) src.AddHook(_touchEdge.WndProcHook);
            _touchEdge.Attach(hwnd);
        }

        private void PositionTopCenter()
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Left + (wa.Width - Width) / 2.0;
            Top = wa.Top;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _ytDlpPath = FindExe("yt-dlp.exe");
            _ffplayPath = FindExe("ffplay.exe");
            SetupTray();
            LoadPlaylistAndStart();

            // Memory trim after startup
            var trim = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            trim.Tick += (s, ev) => { trim.Stop(); Native.TrimMemory(); };
            trim.Start();
        }

        private static string FindExe(string name)
        {
            string local = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\WinGet\Links\" + name);
            if (File.Exists(local)) return local;
            return name;
        }

        private void ExpandIsland(bool autoCollapse)
        {
            _collapseTimer.Stop();
            if (!_isExpanded)
            {
                _isExpanded = true;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                var dur = TimeSpan.FromMilliseconds(260);

                _pill.BeginAnimation(WidthProperty, new DoubleAnimation(ExpandedW, dur) { EasingFunction = ease });
                _pill.BeginAnimation(HeightProperty, new DoubleAnimation(ExpandedH, dur) { EasingFunction = ease });
                _pill.Background = new SolidColorBrush(Color.FromArgb(240, 11, 13, 19));
                _pill.BorderBrush = new SolidColorBrush(Color.FromArgb(52, 255, 255, 255));

                _collapsedGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(120)));
                _expandedGrid.IsHitTestVisible = true;
                _expandedGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)));
            }
            if (autoCollapse && !_isHovering) ScheduleCollapse(3400);
        }

        private void ScheduleCollapse(int ms)
        {
            _collapseTimer.Stop();
            _collapseTimer.Interval = TimeSpan.FromMilliseconds(ms);
            _collapseTimer.Start();
        }

        private void CollapseIsland()
        {
            if (!_isExpanded) return;
            _isExpanded = false;
            var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
            var dur = TimeSpan.FromMilliseconds(260);

            _expandedGrid.IsHitTestVisible = false;
            _expandedGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(110)));
            _collapsedGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(240)));

            _pill.BeginAnimation(WidthProperty, new DoubleAnimation(CollapsedW, dur) { EasingFunction = ease });
            _pill.BeginAnimation(HeightProperty, new DoubleAnimation(CollapsedH, dur) { EasingFunction = ease });
            _pill.Background = new SolidColorBrush(Color.FromArgb(145, 16, 18, 24));
            _pill.BorderBrush = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255));
            SendToDesktopLayer();
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            if (_isPlaying)
            {
                for (int i = 0; i < 3; i++)
                {
                    _eqBars[i].Height = 4 + _rng.Next(2, 12);
                }
                _liveDot.Opacity = 0.55 + 0.45 * Math.Abs(Math.Sin(Environment.TickCount / 420.0));

                double elapsed = _playOffsetSec + (DateTime.UtcNow - _playStartedUtc).TotalSeconds;
                if (_currentDurationSec > 1)
                {
                    double frac = Math.Max(0, Math.Min(1, elapsed / _currentDurationSec));
                    var parent = _progressFill.Parent as Border;
                    if (parent != null && parent.ActualWidth > 0)
                    {
                        _progressFill.Width = parent.ActualWidth * frac;
                    }
                }
            }
            else
            {
                for (int i = 0; i < 3; i++) _eqBars[i].Height = 3;
                _liveDot.Opacity = 0.28;
            }
        }

        private static int CryptoNext(int maxExclusive)
        {
            if (maxExclusive <= 1) return 0;
            byte[] b = new byte[4];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(b);
            }
            uint val = BitConverter.ToUInt32(b, 0);
            return (int)(val % (uint)maxExclusive);
        }

        private void ShuffleList(List<TrackItem> list, string avoidFirstId = null)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = CryptoNext(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
            if (!string.IsNullOrEmpty(avoidFirstId) && list.Count > 1 && list[0].Id == avoidFirstId)
            {
                int swapIdx = 1 + CryptoNext(list.Count - 1);
                var tmp = list[0];
                list[0] = list[swapIdx];
                list[swapIdx] = tmp;
            }
        }

        private string AudioCacheDir { get { return System.IO.Path.Combine(Program.BaseDir, "audio-cache"); } }
        private volatile bool _cacheFillerRunning = false;

        private string FindLocalAudio(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            try
            {
                string dir = AudioCacheDir;
                if (!Directory.Exists(dir)) return "";
                foreach (var ext in new[] { ".m4a", ".webm", ".opus", ".mp3" })
                {
                    string p = System.IO.Path.Combine(dir, id + ext);
                    if (File.Exists(p))
                    {
                        var fi = new FileInfo(p);
                        if (fi.Length > 50000) return p;
                    }
                }
            }
            catch { }
            return "";
        }

        private bool IsTrackReady(TrackItem t)
        {
            if (t == null) return false;
            if (!string.IsNullOrEmpty(t.LocalPath) && File.Exists(t.LocalPath)) return true;
            string lp = FindLocalAudio(t.Id);
            if (!string.IsNullOrEmpty(lp)) { t.LocalPath = lp; return true; }
            return !string.IsNullOrEmpty(t.StreamUrl) && (DateTime.UtcNow - t.ResolvedAt).TotalMinutes < 180;
        }

        private string GetReadySource(TrackItem t)
        {
            if (t == null) return "";
            if (!string.IsNullOrEmpty(t.LocalPath) && File.Exists(t.LocalPath)) return t.LocalPath;
            string lp = FindLocalAudio(t.Id);
            if (!string.IsNullOrEmpty(lp)) { t.LocalPath = lp; return lp; }
            if (!string.IsNullOrEmpty(t.StreamUrl) && (DateTime.UtcNow - t.ResolvedAt).TotalMinutes < 180) return t.StreamUrl;
            return "";
        }

        private void StartBackgroundCacheFiller()
        {
            if (_cacheFillerRunning) return;
            _cacheFillerRunning = true;
            var t = new Thread(() =>
            {
                try
                {
                    Directory.CreateDirectory(AudioCacheDir);
                    while (!_closing)
                    {
                        var existing = Directory.GetFiles(AudioCacheDir);
                        // Keep max 25 cached songs (~75 MB) via LRU cleanup
                        if (existing.Length >= 25)
                        {
                            Thread.Sleep(60000);
                            continue;
                        }

                        var toDownload = new List<TrackItem>();
                        lock (_trackLock)
                        {
                            foreach (var tr in _tracks)
                            {
                                if (string.IsNullOrEmpty(FindLocalAudio(tr.Id)))
                                {
                                    toDownload.Add(tr);
                                    if (toDownload.Count >= 3) break;
                                }
                            }
                        }

                        if (toDownload.Count == 0)
                        {
                            Thread.Sleep(30000);
                            continue;
                        }

                        string outTmpl = System.IO.Path.Combine(AudioCacheDir, "%(id)s.%(ext)s");
                        var sb = new StringBuilder("-f \"bestaudio[ext=m4a]/bestaudio\" --no-warnings --no-playlist --ignore-errors -o \"" + outTmpl + "\"");
                        foreach (var tr in toDownload)
                        {
                            sb.Append(" \"https://www.youtube.com/watch?v=").Append(tr.Id).Append('"');
                        }
                        RunYtDlp(sb.ToString(), 180000);

                        foreach (var tr in toDownload)
                        {
                            string lp = FindLocalAudio(tr.Id);
                            if (!string.IsNullOrEmpty(lp)) tr.LocalPath = lp;
                        }

                        // Prune if over 28 files
                        try
                        {
                            var files = new DirectoryInfo(AudioCacheDir).GetFiles();
                            if (files.Length > 28)
                            {
                                Array.Sort(files, (a, b) => a.LastAccessTimeUtc.CompareTo(b.LastAccessTimeUtc));
                                for (int i = 0; i < files.Length - 25; i++)
                                {
                                    try { files[i].Delete(); } catch { }
                                }
                            }
                        }
                        catch { }

                        Native.TrimMemory();
                        Thread.Sleep(4000);
                    }
                }
                catch { }
                finally { _cacheFillerRunning = false; }
            }) { IsBackground = true, Name = "Lesyevalist-CacheFiller" };
            t.Start();
        }

        private void LoadPlaylistAndStart()
        {
            string cachePath = System.IO.Path.Combine(Program.BaseDir, "turkey-top100-cache.txt");
            var cached = ReadCache(cachePath);
            LoadStreamCache(cached);
            if (cached.Count > 0)
            {
                if (_shuffle) ShuffleList(cached);
                // Put already-cached (permanent local audio OR fresh URL) tracks first, randomly shuffled
                var ready = new List<TrackItem>();
                var pending = new List<TrackItem>();
                foreach (var t in cached)
                {
                    if (IsTrackReady(t))
                        ready.Add(t);
                    else
                        pending.Add(t);
                }
                var ordered = new List<TrackItem>(cached.Count);
                ordered.AddRange(ready);
                ordered.AddRange(pending);

                lock (_trackLock)
                {
                    _tracks.Clear();
                    _tracks.AddRange(ordered);
                }
                PlayIndex(0, true);
                StartBackgroundCacheFiller();
                // Refresh live chart silently in background if cache has <50 songs or is older than 6 hours
                try
                {
                    if (cached.Count < 50 || (DateTime.UtcNow - File.GetLastWriteTimeUtc(cachePath)).TotalHours > 6)
                    {
                        ThreadPool.QueueUserWorkItem(_ => FetchLiveChart(cachePath, false));
                    }
                }
                catch { }
            }
            else
            {
                ExpandIsland(false);
                ThreadPool.QueueUserWorkItem(_ => FetchLiveChart(cachePath, true));
            }
        }

        private void LoadStreamCache(List<TrackItem> list)
        {
            string scPath = System.IO.Path.Combine(Program.BaseDir, "stream-cache.txt");
            if (!File.Exists(scPath)) return;
            try
            {
                var map = new Dictionary<string, TrackItem>();
                foreach (var t in list) map[t.Id] = t;
                foreach (var line in File.ReadAllLines(scPath, Encoding.UTF8))
                {
                    var p = line.Split('\t');
                    if (p.Length < 4) continue;
                    TrackItem t;
                    if (!map.TryGetValue(p[0], out t)) continue;
                    long ticks; double dur;
                    if (long.TryParse(p[1], out ticks) && double.TryParse(p[2], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out dur))
                    {
                        var dt = new DateTime(ticks, DateTimeKind.Utc);
                        if ((DateTime.UtcNow - dt).TotalMinutes < 180 && p[3].StartsWith("https://"))
                        {
                            t.ResolvedAt = dt;
                            t.DurationSec = dur > 1 ? dur : 180;
                            t.StreamUrl = p[3];
                        }
                    }
                }
            }
            catch { }
        }

        private void SaveStreamCache()
        {
            try
            {
                string scPath = System.IO.Path.Combine(Program.BaseDir, "stream-cache.txt");
                var lines = new List<string>();
                lock (_trackLock)
                {
                    foreach (var t in _tracks)
                    {
                        if (!string.IsNullOrEmpty(t.StreamUrl) && (DateTime.UtcNow - t.ResolvedAt).TotalMinutes < 180)
                        {
                            lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}\t{1}\t{2:F0}\t{3}",
                                t.Id, t.ResolvedAt.Ticks, t.DurationSec > 1 ? t.DurationSec : 180, t.StreamUrl));
                        }
                    }
                }
                File.WriteAllLines(scPath, lines.ToArray(), Encoding.UTF8);
            }
            catch { }
        }

        private static List<TrackItem> ReadCache(string path)
        {
            var list = new List<TrackItem>();
            if (!File.Exists(path)) return list;
            try
            {
                int rank = 1;
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var parts = line.Split('\t');
                    if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]))
                    {
                        list.Add(new TrackItem
                        {
                            Id = parts[0].Trim(),
                            Title = parts[1].Trim(),
                            Artist = parts.Length >= 3 ? parts[2].Trim() : "YouTube Türkiye",
                            Rank = rank++,
                        });
                    }
                }
            }
            catch { }
            return list;
        }

        private void FetchLiveChart(string cachePath, bool autoPlayFirst)
        {
            try
            {
                string output = RunYtDlp("--flat-playlist --playlist-end 100 --no-warnings --encoding utf-8 --print \"%(id)s\t%(title)s\t%(channel)s\" \"" + PlaylistUrl + "\"", 120000);
                var fresh = new List<TrackItem>();
                int rank = 1;
                foreach (var raw in (output ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = raw.Split('\t');
                    if (parts.Length < 2) continue;
                    string id = parts[0].Trim();
                    string rawTitle = CleanTitle(parts[1].Trim());
                    string artist = parts.Length >= 3 ? parts[2].Trim() : "YouTube Türkiye";
                    if (id.Length != 11 || string.IsNullOrWhiteSpace(rawTitle)) continue;

                    // Split "Artist - Song" if present
                    string songTitle = rawTitle;
                    int dash = rawTitle.IndexOf(" - ");
                    if (dash > 0 && dash < rawTitle.Length - 3)
                    {
                        artist = rawTitle.Substring(0, dash).Trim();
                        songTitle = rawTitle.Substring(dash + 3).Trim();
                    }

                    fresh.Add(new TrackItem
                    {
                        Id = id,
                        Title = songTitle,
                        Artist = artist,
                        Rank = rank++,
                    });
                }

                if (fresh.Count > 0)
                {
                    var lines = new List<string>();
                    foreach (var t in fresh) lines.Add(t.Id + "\t" + t.Title + "\t" + t.Artist);
                    File.WriteAllLines(cachePath, lines.ToArray(), Encoding.UTF8);

                    LoadStreamCache(fresh);
                    if (_shuffle) ShuffleList(fresh);
                    lock (_trackLock)
                    {
                        _tracks.Clear();
                        _tracks.AddRange(fresh);
                    }

                    if (autoPlayFirst && !_closing)
                    {
                        Dispatcher.BeginInvoke(new Action(() => PlayIndex(0, true)));
                    }
                }
                else if (autoPlayFirst)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _subText.Text = "Liste alınamadı · Tekrar denemek için tepsiden yenile";
                    }));
                }
            }
            catch
            {
                if (autoPlayFirst)
                {
                    Dispatcher.BeginInvoke(new Action(() => _subText.Text = "Bağlantı hatası"));
                }
            }
        }

        private static string CleanTitle(string s)
        {
            s = Regex.Replace(s, @"\s*[\(\[]\s*(Official|Resmi|Music|Müzik|Video|Audio|Lyric|Klip|Visualizer|HD|4K)[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s*\|\s*(Official|Resmi)[^|]*$", "", RegexOptions.IgnoreCase);
            return s.Trim();
        }

        private string RunYtDlp(string arguments, int timeoutMs)
        {
            lock (_ytDlpLock)
            {
                if (_closing) return "";
                var psi = new ProcessStartInfo
                {
                    FileName = _ytDlpPath,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return "";
                    _activeYtDlpProc = p;
                    try
                    {
                        string stdout = p.StandardOutput.ReadToEnd();
                        p.WaitForExit(timeoutMs);
                        return stdout;
                    }
                    finally
                    {
                        _activeYtDlpProc = null;
                    }
                }
            }
        }

        private string ResolveAudioUrl(TrackItem track)
        {
            if (track == null) return "";
            if (!string.IsNullOrEmpty(track.StreamUrl) && (DateTime.UtcNow - track.ResolvedAt).TotalMinutes < 180)
            {
                return track.StreamUrl;
            }
            string outStr = RunYtDlp("-f \"bestaudio[ext=m4a]/bestaudio\" --no-warnings --no-playlist --print \"%(duration)s\" --print \"%(url)s\" \"https://www.youtube.com/watch?v=" + track.Id + "\"", 65000);
            var lines = (outStr ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            double dur = 180;
            string foundUrl = "";
            foreach (var line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    foundUrl = trimmed;
                }
                else
                {
                    double d;
                    if (double.TryParse(trimmed, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) && d > 5)
                    {
                        dur = d;
                    }
                }
            }
            if (!string.IsNullOrEmpty(foundUrl))
            {
                track.StreamUrl = foundUrl;
                track.DurationSec = dur;
                track.ResolvedAt = DateTime.UtcNow;
                SaveStreamCache();
                return foundUrl;
            }
            return "";
        }

        private void StopFfplay()
        {
            _stopIntentional = true;
            lock (_playerLock)
            {
                if (_ffplayProc != null)
                {
                    try { if (!_ffplayProc.HasExited) _ffplayProc.Kill(); } catch { }
                    try { _ffplayProc.Dispose(); } catch { }
                    _ffplayProc = null;
                }
            }
        }

        private void StartFfplay(string source, double startSec, int gen)
        {
            StopFfplay();
            _stopIntentional = false;
            bool isRemote = source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || source.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            string ssArg = startSec > 1.0 ? ("-ss " + Math.Floor(startSec).ToString(System.Globalization.CultureInfo.InvariantCulture) + " ") : "";
            string netArgs = isRemote ? "-reconnect 1 -reconnect_streamed 1 -reconnect_on_network_error 1 -reconnect_delay_max 5 " : "";
            var psi = new ProcessStartInfo
            {
                FileName = _ffplayPath,
                Arguments = netArgs + ssArg + "-nodisp -autoexit -loglevel quiet -volume 85 \"" + source + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            proc.Exited += (s, e) =>
            {
                bool wasIntentional = _stopIntentional;
                if (_closing || wasIntentional || gen != _loadGeneration) return;
                double chunkPlayed = (DateTime.UtcNow - _playStartedUtc).TotalSeconds;
                double totalPlayed = _playOffsetSec + chunkPlayed;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_closing || _stopIntentional || gen != _loadGeneration) return;
                    if (chunkPlayed < 3.0)
                    {
                        lock (_trackLock)
                        {
                            if (_currentIndex >= 0 && _currentIndex < _tracks.Count)
                                _tracks[_currentIndex].StreamUrl = "";
                        }
                        NextTrack(false);
                    }
                    else if (isRemote && _currentDurationSec > 20 && totalPlayed < (_currentDurationSec - 12.0) && _resumeRetries < 3)
                    {
                        _resumeRetries++;
                        StartFfplay(source, totalPlayed, gen);
                    }
                    else
                    {
                        NextTrack(true);
                    }
                }));
            };

            lock (_playerLock)
            {
                _ffplayProc = proc;
                _playOffsetSec = startSec;
                _playStartedUtc = DateTime.UtcNow;
                proc.Start();
            }
        }

        private void PlayIndex(int index, bool showIsland)
        {
            TrackItem track;
            int total;
            lock (_trackLock)
            {
                total = _tracks.Count;
                if (total == 0) return;
                index = ((index % total) + total) % total;
                _currentIndex = index;
                track = _tracks[index];
            }

            int gen = Interlocked.Increment(ref _loadGeneration);
            StopFfplay();
            _isPlaying = false;
            _playOffsetSec = 0;
            _resumeRetries = 0;
            _currentDurationSec = track.DurationSec > 1 ? track.DurationSec : 180;

            _titleText.Text = track.Title;
            _subText.Text = track.Artist + "  ·  #" + track.Rank + " TR Top 100";
            _progressFill.Width = 0;
            UpdateTrayLabel(track.Title + " — " + track.Artist);
            LoadThumbnail(track.Id);

            if (showIsland) ExpandIsland(true);

            // Instant playback if local audio cache or fresh stream URL exists (0ms wait!)
            string instantSrc = GetReadySource(track);
            if (!string.IsNullOrEmpty(instantSrc))
            {
                try
                {
                    StartFfplay(instantSrc, 0, gen);
                    _isPlaying = true;
                    _playBtnText.Text = "\uE769";
                    if (_trayPlayPause != null) _trayPlayPause.Text = "Duraklat";
                    return;
                }
                catch { }
            }

            _subText.Text = track.Artist + "  ·  Yükleniyor…";
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string url = ResolveAudioUrl(track);
                if (gen != _loadGeneration || _closing) return;

                if (string.IsNullOrEmpty(url))
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (gen == _loadGeneration) NextTrack(false);
                    }));
                    return;
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (gen != _loadGeneration || _closing) return;
                    try
                    {
                        _currentDurationSec = track.DurationSec > 1 ? track.DurationSec : 180;
                        StartFfplay(url, 0, gen);
                        _isPlaying = true;
                        _playBtnText.Text = "\uE769";
                        _subText.Text = track.Artist + "  ·  #" + track.Rank + " TR Top 100";
                        if (_trayPlayPause != null) _trayPlayPause.Text = "Duraklat";
                    }
                    catch
                    {
                        NextTrack(false);
                    }
                }));
            });
        }

        private void PrefetchAround(int currentIdx, int gen)
        {
            var batch = new List<TrackItem>();
            lock (_trackLock)
            {
                int total = _tracks.Count;
                if (total <= 1) return;
                int lookahead = Math.Min(8, total - 1);
                for (int offset = 1; offset <= lookahead; offset++)
                {
                    var t = _tracks[(currentIdx + offset) % total];
                    if (string.IsNullOrEmpty(t.StreamUrl) || (DateTime.UtcNow - t.ResolvedAt).TotalMinutes >= 180)
                    {
                        batch.Add(t);
                    }
                }
            }

            if (batch.Count == 0 || _closing || gen != _loadGeneration) return;

            try
            {
                var sbArgs = new StringBuilder("-f \"bestaudio[ext=m4a]/bestaudio\" --no-warnings --no-playlist --ignore-errors --print \"%(id)s\t%(duration)s\t%(url)s\"");
                var map = new Dictionary<string, TrackItem>();
                foreach (var t in batch)
                {
                    map[t.Id] = t;
                    sbArgs.Append(" \"https://www.youtube.com/watch?v=").Append(t.Id).Append('"');
                }
                string outStr = RunYtDlp(sbArgs.ToString(), 150000);
                bool anyUpdated = false;
                foreach (var raw in (outStr ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var p = raw.Split('\t');
                    if (p.Length < 3 || !p[2].StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
                    TrackItem t;
                    if (!map.TryGetValue(p[0].Trim(), out t)) continue;
                    double dur;
                    if (!double.TryParse(p[1].Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out dur) || dur < 5)
                        dur = 180;
                    t.DurationSec = dur;
                    t.StreamUrl = p[2].Trim();
                    t.ResolvedAt = DateTime.UtcNow;
                    anyUpdated = true;
                }
                if (anyUpdated) SaveStreamCache();
            }
            catch { }
            Native.TrimMemory();
        }

        private void LoadThumbnail(string videoId)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri("https://i.ytimg.com/vi/" + videoId + "/mqdefault.jpg");
                bi.DecodePixelWidth = 96;
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                _artImage.Source = bi;
            }
            catch { }
        }

        private void TogglePlayPause()
        {
            if (_currentIndex < 0)
            {
                PlayIndex(0, true);
                return;
            }
            if (_isPlaying)
            {
                _playOffsetSec += (DateTime.UtcNow - _playStartedUtc).TotalSeconds;
                StopFfplay();
                _isPlaying = false;
                _playBtnText.Text = "\uE768"; // Play icon
                if (_trayPlayPause != null) _trayPlayPause.Text = "Devam Et";
            }
            else
            {
                TrackItem cur = null;
                lock (_trackLock)
                {
                    if (_currentIndex >= 0 && _currentIndex < _tracks.Count) cur = _tracks[_currentIndex];
                }
                string resumeSrc = GetReadySource(cur);
                if (!string.IsNullOrEmpty(resumeSrc))
                {
                    StartFfplay(resumeSrc, _playOffsetSec, _loadGeneration);
                    _isPlaying = true;
                    _playBtnText.Text = "\uE769"; // Pause icon
                    if (_trayPlayPause != null) _trayPlayPause.Text = "Duraklat";
                }
                else
                {
                    PlayIndex(_currentIndex, true);
                }
            }
            ExpandIsland(true);
        }

        private void NextTrack(bool showIsland)
        {
            int targetIdx = -1;
            lock (_trackLock)
            {
                int count = _tracks.Count;
                if (count == 0) return;
                // Prefer the next immediately-ready track so switching is ALWAYS 0ms instant (never stuck on loading)
                for (int step = 1; step < count; step++)
                {
                    int cand = (_currentIndex + step) % count;
                    if (IsTrackReady(_tracks[cand]))
                    {
                        targetIdx = cand;
                        break;
                    }
                }
                if (targetIdx < 0)
                {
                    targetIdx = (_currentIndex + 1) % count;
                }
            }
            PlayIndex(targetIdx, showIsland);
        }

        private void PrevTrack(bool showIsland)
        {
            int targetIdx = -1;
            lock (_trackLock)
            {
                int count = _tracks.Count;
                if (count == 0) return;
                for (int step = 1; step < count; step++)
                {
                    int cand = (_currentIndex - step + count) % count;
                    if (IsTrackReady(_tracks[cand]))
                    {
                        targetIdx = cand;
                        break;
                    }
                }
                if (targetIdx < 0)
                {
                    targetIdx = (_currentIndex - 1 + count) % count;
                }
            }
            PlayIndex(targetIdx, showIsland);
        }

        private void SetupTray()
        {
            _trayStatus = new WinForms.ToolStripMenuItem("Lesyevalist · Hazırlanıyor…") { Enabled = false };
            _trayPlayPause = new WinForms.ToolStripMenuItem("Duraklat", null, (s, e) => Dispatcher.BeginInvoke(new Action(TogglePlayPause)));
            _trayShuffle = new WinForms.ToolStripMenuItem("Karışık Çal", null, (s, e) =>
            {
                _shuffle = !_shuffle;
                _trayShuffle.Checked = _shuffle;
                if (_shuffle)
                {
                    lock (_trackLock) { ShuffleList(_tracks); }
                }
            }) { Checked = _shuffle };
            _trayTouchpad = new WinForms.ToolStripMenuItem("Touchpad Kenar (Sağ: Ses · Üst: Parça)", null, (s, e) =>
            {
                if (_touchEdge != null)
                {
                    _touchEdge.Enabled = !_touchEdge.Enabled;
                    _trayTouchpad.Checked = _touchEdge.Enabled;
                }
            }) { Checked = true };
            _trayAutostart = new WinForms.ToolStripMenuItem("Windows Açılışında Başlat", null, (s, e) => ToggleAutostart())
            {
                Checked = IsAutostartEnabled()
            };

            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add(_trayStatus);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(_trayPlayPause);
            menu.Items.Add("Sonraki Şarkı", null, (s, e) => Dispatcher.BeginInvoke(new Action(() => NextTrack(true))));
            menu.Items.Add("Önceki Şarkı", null, (s, e) => Dispatcher.BeginInvoke(new Action(() => PrevTrack(true))));
            menu.Items.Add(_trayShuffle);
            menu.Items.Add(_trayTouchpad);
            menu.Items.Add("Listeyi Yenile (TR Top 100)", null, (s, e) =>
            {
                string cachePath = System.IO.Path.Combine(Program.BaseDir, "turkey-top100-cache.txt");
                ThreadPool.QueueUserWorkItem(_ => FetchLiveChart(cachePath, true));
            });
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(_trayAutostart);
            menu.Items.Add("Çıkış", null, (s, e) => ShutdownAll());

            _tray = new WinForms.NotifyIcon
            {
                Icon = CreateTrayIcon(),
                Text = "Lesyevalist · YouTube Türkiye Top 100",
                ContextMenuStrip = menu,
                Visible = true,
            };
            _tray.MouseClick += (s, e) =>
            {
                if (e.Button == WinForms.MouseButtons.Left)
                {
                    Dispatcher.BeginInvoke(new Action(() => ExpandIsland(true)));
                }
            };
        }

        private void UpdateTrayLabel(string text)
        {
            if (_trayStatus != null)
            {
                string shortTxt = text.Length > 42 ? text.Substring(0, 41) + "…" : text;
                _trayStatus.Text = shortTxt;
            }
            if (_tray != null)
            {
                string tip = "Lesyevalist · " + text;
                _tray.Text = tip.Length > 63 ? tip.Substring(0, 62) + "…" : tip;
            }
        }

        private void ToggleAutostart()
        {
            bool next = !IsAutostartEnabled();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key != null)
                    {
                        if (next && !string.IsNullOrEmpty(Program.LaunchScriptPath))
                        {
                            key.SetValue(AppName, "powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + Program.LaunchScriptPath + "\"");
                        }
                        else key.DeleteValue(AppName, false);
                    }
                }
            }
            catch { }
            _trayAutostart.Checked = IsAutostartEnabled();
        }

        private static bool IsAutostartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(AppName) != null;
                }
            }
            catch { return false; }
        }

        private static Drawing.Icon CreateTrayIcon()
        {
            using (var bmp = new Drawing.Bitmap(32, 32))
            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Drawing.Color.Transparent);
                using (var bg = new Drawing.SolidBrush(Drawing.Color.FromArgb(14, 16, 24)))
                using (var pen = new Drawing.Pen(Drawing.Color.FromArgb(56, 189, 248), 2f))
                {
                    g.FillEllipse(bg, 3, 3, 26, 26);
                    g.DrawEllipse(pen, 3, 3, 26, 26);
                }
                using (var br = new Drawing.SolidBrush(Drawing.Color.FromArgb(248, 250, 252)))
                {
                    var pts = new Drawing.PointF[]
                    {
                        new Drawing.PointF(13, 10),
                        new Drawing.PointF(23, 16),
                        new Drawing.PointF(13, 22),
                    };
                    g.FillPolygon(br, pts);
                }
                IntPtr hIcon = bmp.GetHicon();
                try { return (Drawing.Icon)Drawing.Icon.FromHandle(hIcon).Clone(); }
                finally { Native.DestroyIcon(hIcon); }
            }
        }

        private void ShutdownAll()
        {
            _closing = true;
            StopFfplay();
            try { if (_touchEdge != null) _touchEdge.Dispose(); } catch { }
            try { if (_activeYtDlpProc != null && !_activeYtDlpProc.HasExited) _activeYtDlpProc.Kill(); } catch { }
            try { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); } } catch { }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try { Close(); } catch { }
                Application.Current.Shutdown();
            }));
        }
    }
}
