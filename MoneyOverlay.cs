using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Microsoft.Win32;
using System.Media;

namespace MoneyOverlay
{
    public class PriceAlarm
    {
        public string Id { get; set; }
        public string AssetKey { get; set; }
        public string Direction { get; set; } // "Below" (Compra / Entrada <=) o "Above" (Venta / Salida >=)
        public decimal TargetPrice { get; set; }
        public string DisplayTarget { get; set; }
        public string Note { get; set; }
        public bool Enabled { get; set; }
        public bool Triggered { get; set; }
        public string LastTriggeredAt { get; set; }
        public string CreatedAt { get; set; }

        public PriceAlarm()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetKey = "PEPE";
            Direction = "Below";
            TargetPrice = 0m;
            DisplayTarget = "";
            Note = "Oportunidad de Entrada";
            Enabled = true;
            Triggered = false;
            LastTriggeredAt = "";
            CreatedAt = "";
        }
    }

    public class AlertHistoryItem
    {
        public string Time { get; set; }
        public string AssetKey { get; set; }
        public string TypeLabel { get; set; }
        public string Message { get; set; }
        public bool IsEntrySignal { get; set; }
    }

    public class PriceSample
    {
        public DateTime Timestamp;
        public decimal Price;
    }

    public class OverlayConfig
    {
        public double X { get; set; }
        public double Y { get; set; }
        public int IntervalSeconds { get; set; }
        public double Opacity { get; set; }
        public string PepeFormat { get; set; }
        public string LayoutMode { get; set; }

        // Activos principales
        public bool ShowBtc { get; set; }
        public bool ShowPepe { get; set; }
        public bool ShowNdx { get; set; }
        public bool ShowUsdMxn { get; set; }

        // Nuevos activos opcionales
        public bool ShowEth { get; set; }
        public bool ShowSol { get; set; }
        public bool ShowSpx { get; set; }
        public bool ShowGold { get; set; }
        public bool ShowNq { get; set; }

        // Apariencia y comportamiento
        public double Scale { get; set; }
        public bool SleepMode { get; set; }
        public bool MinimalistMode { get; set; }
        public bool ShowHeader { get; set; }
        public bool ShowChangeBadges { get; set; }
        public bool ShowIcons { get; set; }
        public bool FlashOnUpdate { get; set; }
        public string Theme { get; set; }
        public string PositionPreset { get; set; }
        public bool StartWithWindows { get; set; }

        // Sistema de Alarmas y Trading (Multi-Moneda y Multi-Temporalidad)
        public List<PriceAlarm> Alarms { get; set; }
        public string AlarmSoundStyle { get; set; } // "WakeUpSiren", "FastPulse", "SoftBeep"
        public bool VolatilityScannerEnabled { get; set; }
        public List<string> VolatilityMonitoredAssets { get; set; }

        // 4 Ventanas de Tiempo simultáneas con su propio umbral (%)
        public bool Scan15mEnabled { get; set; }
        public decimal Threshold15mPercent { get; set; }
        public bool Scan1hEnabled { get; set; }
        public decimal Threshold1hPercent { get; set; }
        public bool Scan4hEnabled { get; set; }
        public decimal Threshold4hPercent { get; set; }
        public bool Scan24hEnabled { get; set; }
        public decimal Threshold24hPercent { get; set; }

        public decimal VolatilityThresholdPercent { get; set; }
        public int VolatilityWindowMinutes { get; set; }
        public bool AlertOnDipBuy { get; set; }
        public bool AlertOnPumpSell { get; set; }
        public int VolatilityCooldownMinutes { get; set; }

        // Modo Anti-Estorbo (Opción 3: Auto-Fade al acercar el ratón y Opción 4: Tecla personalizada + Peek en borde)
        public bool AutoFadeOnMouseHover { get; set; }
        public double HoverFadeOpacity { get; set; }
        public bool AutoPeekOnEdgeHover { get; set; }
        public uint HideHotkeyModifiers { get; set; }
        public uint HideHotkeyVk { get; set; }
        public string HideHotkeyDisplay { get; set; }

        public OverlayConfig()
        {
            X = -1;
            Y = -1;
            IntervalSeconds = 10;
            Opacity = 0.92;
            PepeFormat = "Digits"; // "Digits", "Sig4", "Compact", "Dec4"
            LayoutMode = "Grid";   // "Grid", "Vertical", "Horizontal"
            ShowBtc = true;
            ShowPepe = true;
            ShowNdx = true;
            ShowUsdMxn = true;
            ShowEth = false;
            ShowSol = false;
            ShowSpx = false;
            ShowGold = false;
            ShowNq = true;
            Scale = 1.0;
            SleepMode = false;
            MinimalistMode = false;
            ShowHeader = true;
            ShowChangeBadges = true;
            ShowIcons = true;
            FlashOnUpdate = true;
            Theme = "Obsidian";    // "Obsidian", "OLED", "Cyber", "Emerald", "Ghost"
            PositionPreset = "TopRight";
            StartWithWindows = false;

            Alarms = new List<PriceAlarm>();
            AlarmSoundStyle = "WakeUpSiren";
            VolatilityScannerEnabled = true;
            VolatilityMonitoredAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };

            Scan15mEnabled = true;
            Threshold15mPercent = 5.0m;
            Scan1hEnabled = true;
            Threshold1hPercent = 8.0m;
            Scan4hEnabled = true;
            Threshold4hPercent = 10.0m;
            Scan24hEnabled = true;
            Threshold24hPercent = 15.0m;

            VolatilityThresholdPercent = 10.0m;
            VolatilityWindowMinutes = 60;
            AlertOnDipBuy = true;
            AlertOnPumpSell = true;
            VolatilityCooldownMinutes = 20;

            AutoFadeOnMouseHover = true;
            HoverFadeOpacity = 0.08;
            AutoPeekOnEdgeHover = true;
            HideHotkeyModifiers = 0x0001 | 0x0002; // Ctrl + Alt
            HideHotkeyVk = 0x48; // 'H'
            HideHotkeyDisplay = "Ctrl + Alt + H";
        }
    }

    public class MarketData
    {
        public decimal BtcPrice;
        public decimal BtcChange;
        public decimal PepePrice;
        public decimal PepeChange;
        public string PepeRawString;
        public decimal NdxPrice;
        public decimal NdxChange;
        public decimal UsdMxnPrice;
        public decimal UsdMxnChange;
        public decimal EthPrice;
        public decimal EthChange;
        public decimal SolPrice;
        public decimal SolChange;
        public decimal SpxPrice;
        public decimal SpxChange;
        public decimal GoldPrice;
        public decimal GoldChange;
        public decimal NqPrice;
        public decimal NqChange;
        public DateTime LastUpdate;
        public bool Success;
    }

    public class AssetTileRefs
    {
        public string Key;
        public Border Card;
        public Border IconBorder;
        public TextBlock PriceText;
        public TextBlock ChangeText;
        public Border ChangeBadge;
        public TextBlock MiniChangeText;
        public System.Windows.Media.Color BrandColor;
        public decimal LastPrice;
    }

    // =========================================================================
    // SINTETIZADOR DE AUDIO WAV EN MEMORIA (ALARMA DESPERTADOR SIN ARCHIVOS EXTERNOS)
    // =========================================================================
    public static class AlarmAudioEngine
    {
        private static SoundPlayer activePlayer;
        private static MemoryStream activeStream;
        private static bool isRinging = false;

        public static bool IsRinging
        {
            get { return isRinging; }
        }

        public static void StartAlarmLoop(string style)
        {
            try
            {
                StopAlarm();
                byte[] wavBytes = GenerateWavBytes(style ?? "WakeUpSiren");
                activeStream = new MemoryStream(wavBytes);
                activePlayer = new SoundPlayer(activeStream);
                activePlayer.PlayLooping();
                isRinging = true;
            }
            catch { }
        }

        public static void PlayPreviewOnce(string style)
        {
            try
            {
                StopAlarm();
                byte[] wavBytes = GenerateWavBytes(style ?? "WakeUpSiren");
                using (var ms = new MemoryStream(wavBytes))
                using (var sp = new SoundPlayer(ms))
                {
                    sp.Play();
                }
            }
            catch { }
        }

        public static void StopAlarm()
        {
            try
            {
                isRinging = false;
                if (activePlayer != null)
                {
                    activePlayer.Stop();
                    activePlayer.Dispose();
                    activePlayer = null;
                }
                if (activeStream != null)
                {
                    activeStream.Dispose();
                    activeStream = null;
                }
            }
            catch { }
        }

        private static byte[] GenerateWavBytes(string style)
        {
            int sampleRate = 44100;
            double durationSeconds = 1.6;
            if (style == "WakeUpSiren") durationSeconds = 1.8;
            else if (style == "FastPulse") durationSeconds = 1.2;

            int numSamples = (int)(sampleRate * durationSeconds);
            int dataSize = numSamples * 2; // 16-bit mono

            using (var ms = new MemoryStream(44 + dataSize))
            using (var bw = new BinaryWriter(ms))
            {
                // RIFF WAVE Header
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataSize);

                for (int i = 0; i < numSamples; i++)
                {
                    double t = (double)i / sampleRate;
                    double sample = 0.0;

                    if (style == "WakeUpSiren")
                    {
                        // Sirena despertador de alta penetración: alterna 960 Hz y 1520 Hz con armónico
                        int block = (int)(t / 0.18);
                        bool silencedGap = (t > 1.45);
                        if (!silencedGap)
                        {
                            double freq = (block % 2 == 0) ? 960.0 : 1520.0;
                            double w1 = Math.Sin(2.0 * Math.PI * freq * t);
                            double w2 = 0.38 * Math.Sin(2.0 * Math.PI * (freq * 2.0) * t);
                            sample = (w1 + w2) * 0.72;
                        }
                    }
                    else if (style == "FastPulse")
                    {
                        // Pulso rápido estilo terminal Bloomberg / Trading
                        double cycle = t % 0.22;
                        if (t < 0.88 && cycle < 0.13)
                        {
                            double freq = (t < 0.44) ? 1046.5 : 1318.5;
                            sample = (Math.Sin(2.0 * Math.PI * freq * t) + 0.25 * Math.Sin(2.0 * Math.PI * freq * 2.0 * t)) * 0.65;
                        }
                    }
                    else // "SoftBeep"
                    {
                        if (t < 0.35)
                        {
                            double env = Math.Sin((t / 0.35) * Math.PI);
                            sample = Math.Sin(2.0 * Math.PI * 659.25 * t) * env * 0.55;
                        }
                        else if (t >= 0.40 && t < 0.90)
                        {
                            double env = Math.Sin(((t - 0.40) / 0.50) * Math.PI);
                            sample = Math.Sin(2.0 * Math.PI * 880.0 * t) * env * 0.55;
                        }
                    }

                    if (sample > 1.0) sample = 1.0;
                    if (sample < -1.0) sample = -1.0;
                    short pcmVal = (short)(sample * 31000);
                    bw.Write(pcmVal);
                }

                return ms.ToArray();
            }
        }
    }

    // =========================================================================
    // VENTANA EMERGENTE INTERACTIVA MULTI-ALERTA (CON BOTÓN GIGANTE APAGAR ALARMA)
    // =========================================================================
    public class AlarmPopupWindow : Window
    {
        private Border outerCard;
        private Border headerBadge;
        private TextBlock headerBadgeText;
        private StackPanel alertsContainerStack;
        private TextBlock timeText;
        private System.Windows.Threading.DispatcherTimer pulseTimer;
        private bool pulseState = false;
        private bool isEntrySignal = true;
        private int activeAlertCount = 0;
        private Action onStopAlarm;
        private Action onOpenDashboard;

        public AlarmPopupWindow(Action stopCallback, Action openDashCallback)
        {
            this.onStopAlarm = stopCallback;
            this.onOpenDashboard = openDashCallback;

            this.Title = "🚨 Alerta de Trading — Money Overlay";
            this.Width = 590;
            this.SizeToContent = SizeToContent.Height;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = System.Windows.Media.Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = true;
            this.ResizeMode = ResizeMode.NoResize;

            BuildPopupUI();

            this.Loaded += (s, e) => PositionTopCenter();

            pulseTimer = new System.Windows.Threading.DispatcherTimer();
            pulseTimer.Interval = TimeSpan.FromMilliseconds(450);
            pulseTimer.Tick += (s, e) =>
            {
                pulseState = !pulseState;
                var accent = isEntrySignal
                    ? System.Windows.Media.Color.FromRgb(16, 185, 129) // Verde Compra
                    : System.Windows.Media.Color.FromRgb(239, 68, 68); // Rojo/Ámbar Venta
                var bright = isEntrySignal
                    ? System.Windows.Media.Color.FromRgb(110, 231, 183)
                    : System.Windows.Media.Color.FromRgb(252, 165, 165);

                outerCard.BorderBrush = new SolidColorBrush(pulseState ? bright : accent);
            };
        }

        private void PositionTopCenter()
        {
            double screenW = SystemParameters.WorkArea.Width;
            this.Left = SystemParameters.WorkArea.Left + Math.Max(20, (screenW - this.Width) / 2);
            this.Top = SystemParameters.WorkArea.Top + 32;
        }

        private void BuildPopupUI()
        {
            outerCard = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(252, 11, 15, 25)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)),
                BorderThickness = new Thickness(3),
                Padding = new Thickness(26, 22, 26, 22),
                Margin = new Thickness(16),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 32,
                    ShadowDepth = 6,
                    Opacity = 0.85
                }
            };

            outerCard.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    this.DragMove();
                }
            };

            var stack = new StackPanel();

            headerBadge = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 6, 14, 6),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 12)
            };
            headerBadgeText = new TextBlock
            {
                Text = "🚨 SEÑAL DE TRADING DETECTADA",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            headerBadge.Child = headerBadgeText;
            stack.Children.Add(headerBadge);

            // Contenedor scrollable para acumular múltiples alertas si varias monedas se disparan
            var alertsScroll = new ScrollViewer
            {
                MaxHeight = 270,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(0, 0, 0, 10)
            };
            alertsContainerStack = new StackPanel();
            alertsScroll.Content = alertsContainerStack;
            stack.Children.Add(alertsScroll);

            timeText = new TextBlock
            {
                Text = "",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 2, 0, 18),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            stack.Children.Add(timeText);

            // Giant Stop Alarm Button
            var stopBtn = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 38, 38)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(252, 165, 165)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 16, 20, 16),
                Cursor = System.Windows.Input.Cursors.Hand,
                Margin = new Thickness(0, 0, 0, 10)
            };
            stopBtn.Child = new TextBlock
            {
                Text = "🔕  APAGAR ALARMA AHORA  [Ctrl + Alt + S]",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            stopBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (onStopAlarm != null) onStopAlarm();
            };
            stack.Children.Add(stopBtn);

            // Secondary Button to open Trading Dashboard
            var openDashBtn = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 41, 59)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            openDashBtn.Child = new TextBlock
            {
                Text = "📊  Ver en Panel de Alarmas y Oportunidades",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(226, 232, 240)),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            openDashBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                if (onStopAlarm != null) onStopAlarm();
                if (onOpenDashboard != null) onOpenDashboard();
            };
            stack.Children.Add(openDashBtn);

            outerCard.Child = stack;
            this.Content = outerCard;
        }

        public void ShowAlert(string badgeText, string title, string detail, bool isBuyEntry)
        {
            if (!this.IsVisible)
            {
                alertsContainerStack.Children.Clear();
                activeAlertCount = 0;
            }

            activeAlertCount++;
            this.isEntrySignal = isBuyEntry;

            if (activeAlertCount == 1)
            {
                headerBadgeText.Text = badgeText;
            }
            else
            {
                headerBadgeText.Text = "🚨 " + activeAlertCount + " OPORTUNIDADES DETECTADAS EN VIVO";
            }

            headerBadge.Background = new SolidColorBrush(isBuyEntry
                ? System.Windows.Media.Color.FromRgb(5, 150, 105)
                : System.Windows.Media.Color.FromRgb(185, 28, 28));

            var itemBorder = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, 19, 27, 46)),
                BorderBrush = new SolidColorBrush(isBuyEntry
                    ? System.Windows.Media.Color.FromRgb(16, 185, 129)
                    : System.Windows.Media.Color.FromRgb(239, 68, 68)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var itemStack = new StackPanel();
            itemStack.Children.Add(new TextBlock
            {
                Text = "[" + DateTime.Now.ToString("HH:mm:ss") + "]  " + badgeText,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(isBuyEntry
                    ? System.Windows.Media.Color.FromRgb(110, 231, 183)
                    : System.Windows.Media.Color.FromRgb(252, 165, 165)),
                Margin = new Thickness(0, 0, 0, 3),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            itemStack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            itemStack.Children.Add(new TextBlock
            {
                Text = detail,
                FontSize = 13.5,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(203, 213, 225)),
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            itemBorder.Child = itemStack;
            alertsContainerStack.Children.Insert(0, itemBorder);

            timeText.Text = "Último disparo a las " + DateTime.Now.ToString("HH:mm:ss") + " • Sirena en bucle hasta que apagues la alarma";

            PositionTopCenter();
            this.Show();
            this.Activate();
            pulseTimer.Start();
        }

        public void HideAlert()
        {
            pulseTimer.Stop();
            alertsContainerStack.Children.Clear();
            activeAlertCount = 0;
            this.Hide();
        }
    }

    public class OverlayWindow : Window
    {
        #region Win32 API
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 9000;
        private const int HOTKEY_SLEEP_ID = 9001;
        private const int HOTKEY_HIDE_ID = 9002;
        private const int HOTKEY_SILENCE_ID = 9003;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint VK_M = 0x4D; // M: Mover / Lock
        private const uint VK_D = 0x44; // D: Dormir / Sleep mode
        private const uint VK_H = 0x48; // H: Hide / Show overlay
        private const uint VK_S = 0x53; // S: Silenciar Alarma

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        #endregion

        private const string RUN_REGISTRY_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string APP_REGISTRY_NAME = "MoneyOverlay";

        private bool isLocked = true;
        private bool isSleepMode = false;
        private bool isOverlayHidden = false;
        private bool isMouseHoverFaded = false;
        private bool isEdgePeeking = false;
        private double preSleepX = -1;
        private double preSleepY = -1;
        private double preSleepScale = 1.0;
        private string preSleepLayout = "Grid";
        private bool preSleepMinimalist = false;

        private IntPtr hwnd;
        private OverlayConfig config;
        private string configPath;

        // UI Containers & Transform
        private ScaleTransform scaleTransform;
        private Border outerBorder;
        private StackPanel mainStack;
        private Border moveHeader;
        private Border sleepHeader;
        private DockPanel headerRow;
        private System.Windows.Shapes.Ellipse statusDotTop;
        private System.Windows.Shapes.Ellipse statusDotInline;
        private Border contentContainer;

        // Asset Tiles Map
        private Dictionary<string, AssetTileRefs> tiles = new Dictionary<string, AssetTileRefs>();
        private readonly string[] assetOrder = new string[] { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };

        // Minimal Tray Icon & Menu Items
        private NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private ToolStripMenuItem openDashboardMenuItem;
        private ToolStripMenuItem silenceAlarmMenuItem;
        private ToolStripMenuItem lockMenuItem;
        private ToolStripMenuItem sleepMenuItem;
        private ToolStripMenuItem hideOverlayMenuItem;

        // Dashboard & Alarm Popup References
        private DashboardWindow dashboardWindow;
        private AlarmPopupWindow alarmPopup;

        // Historical Price Samples & Alert Cooldowns
        private Dictionary<string, List<PriceSample>> priceHistory = new Dictionary<string, List<PriceSample>>();
        private Dictionary<string, DateTime> lastVolatilityAlertTime = new Dictionary<string, DateTime>();
        private Dictionary<string, DateTime> lastKlineSeedTime = new Dictionary<string, DateTime>();
        private List<AlertHistoryItem> alertHistory = new List<AlertHistoryItem>();

        // Events to notify Dashboard of state changes
        public event Action OverlayStateChanged;
        public event Action<MarketData> MarketDataUpdated;

        // Cached Data & Timers
        private MarketData lastMarketData;
        private System.Windows.Threading.DispatcherTimer fetchTimer;
        private System.Windows.Threading.DispatcherTimer keepTopTimer;
        private System.Windows.Threading.DispatcherTimer mouseProximityTimer;
        private JavaScriptSerializer jsonSerializer = new JavaScriptSerializer();

        public OverlayConfig Config { get { return config; } }
        public bool IsLocked { get { return isLocked; } }
        public bool IsSleepMode { get { return isSleepMode; } }
        public bool IsOverlayHidden { get { return isOverlayHidden; } }
        public MarketData LastMarketData { get { return lastMarketData; } }
        public List<AlertHistoryItem> AlertHistory { get { return alertHistory; } }

        public OverlayWindow()
        {
            configPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "overlay_config.json");
            LoadConfig();

            InitializeWindow();
            BuildUI();
            InitializeTray();

            this.Loaded += OnWindowLoaded;
            this.Closing += OnWindowClosing;
        }

        private void NotifyStateChanged()
        {
            UpdateTrayMenuChecks();
            if (OverlayStateChanged != null)
            {
                OverlayStateChanged();
            }
        }

        private void InitializeWindow()
        {
            this.Title = "Money Overlay HUD";
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = System.Windows.Media.Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.ResizeMode = ResizeMode.NoResize;
            this.Opacity = config.Opacity;

            if (string.IsNullOrEmpty(config.PositionPreset))
            {
                config.PositionPreset = "TopRight";
            }

            if (config.PositionPreset == "Custom" && config.X >= 0 && config.Y >= 0)
            {
                this.Left = config.X;
                this.Top = config.Y;
            }
            else
            {
                this.Left = SystemParameters.WorkArea.Left + Math.Max(16, SystemParameters.WorkArea.Width - 360 - 16);
                this.Top = SystemParameters.WorkArea.Top + 16;
            }

            this.MouseDown += (s, e) =>
            {
                if (!isLocked && !isSleepMode && e.LeftButton == MouseButtonState.Pressed)
                {
                    this.DragMove();
                    config.PositionPreset = "Custom";
                    config.X = this.Left;
                    config.Y = this.Top;
                    SaveConfig();
                    NotifyStateChanged();
                }
            };

            this.MouseWheel += (s, e) =>
            {
                if (!isLocked && !isSleepMode)
                {
                    double step = e.Delta > 0 ? 0.05 : -0.05;
                    double newScale = Math.Round(config.Scale + step, 2);
                    SetScale(newScale);
                }
            };

            this.SizeChanged += OnWindowSizeChanged;
        }

        private void BuildUI()
        {
            scaleTransform = new ScaleTransform(config.Scale, config.Scale);

            outerBorder = new Border
            {
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(8, 6, 8, 6),
                LayoutTransform = scaleTransform,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 22,
                    ShadowDepth = 4,
                    Opacity = 0.65
                }
            };

            mainStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Vertical
            };

            // 1. Move Header (Shown only when unlocked)
            moveHeader = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(225, 14, 116, 144)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 0, 4),
                Visibility = Visibility.Collapsed,
                Cursor = System.Windows.Input.Cursors.SizeAll
            };

            var moveHeaderText = new TextBlock
            {
                Text = "🔓 MODO MOVER | Arrastra para mover • Rueda: tamaño • Ctrl+Alt+M: fijar",
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 9.5,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            moveHeader.Child = moveHeaderText;
            mainStack.Children.Add(moveHeader);

            // 2. Sleep Header (Shown only in Sleep Mode)
            sleepHeader = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 79, 70, 229)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 0, 4),
                Visibility = Visibility.Collapsed,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            var sleepHeaderText = new TextBlock
            {
                Text = "🌙 MODO DORMIR (Pantalla Gigante) | Presiona Ctrl+Alt+D o clic aquí para salir",
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 9.5,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            sleepHeader.Child = sleepHeaderText;
            sleepHeader.MouseDown += (s, e) => ToggleSleepMode();
            mainStack.Children.Add(sleepHeader);

            // 3. Micro Top Header
            headerRow = new DockPanel
            {
                LastChildFill = false,
                Margin = new Thickness(3, 1, 3, 3)
            };

            var statusStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            statusDotTop = CreateStatusDot();
            statusStack.Children.Add(statusDotTop);

            var titleLabel = new TextBlock
            {
                Text = "MONEY OVERLAY",
                FontSize = 8.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            statusStack.Children.Add(titleLabel);
            DockPanel.SetDock(statusStack, Dock.Left);
            headerRow.Children.Add(statusStack);
            mainStack.Children.Add(headerRow);

            // 4. Create All Asset Tiles (Solo nombre corto salvo USD / MXN)
            RegisterAssetTile("BTC", "₿", System.Windows.Media.Color.FromRgb(255, 159, 10), "BTC");
            RegisterAssetTile("PEPE", "🐸", System.Windows.Media.Color.FromRgb(0, 230, 118), "PEPE");
            RegisterAssetTile("ETH", "Ξ", System.Windows.Media.Color.FromRgb(129, 140, 248), "ETH");
            RegisterAssetTile("SOL", "◎", System.Windows.Media.Color.FromRgb(192, 132, 252), "SOL");
            RegisterAssetTile("NDX", "📈", System.Windows.Media.Color.FromRgb(56, 189, 248), "NDX");
            RegisterAssetTile("NQ", "⚡", System.Windows.Media.Color.FromRgb(6, 182, 212), "NQ");
            RegisterAssetTile("SPX", "📊", System.Windows.Media.Color.FromRgb(251, 146, 60), "SPX");
            RegisterAssetTile("MXN", "💵", System.Windows.Media.Color.FromRgb(52, 211, 153), "USD / MXN");
            RegisterAssetTile("GOLD", "🥇", System.Windows.Media.Color.FromRgb(250, 204, 21), "GOLD");

            // 5. Content Container
            contentContainer = new Border();
            mainStack.Children.Add(contentContainer);

            outerBorder.Child = mainStack;
            this.Content = outerBorder;

            ApplyTheme();
            RebuildLayout();
        }

        private void RegisterAssetTile(string key, string icon, System.Windows.Media.Color brandColor, string title)
        {
            Border iconBorder;
            TextBlock priceText;
            TextBlock changeText;
            Border changeBadge;
            TextBlock miniChangeText;
            Border card = CreateAssetTile(icon, brandColor, title, out iconBorder, out priceText, out changeText, out changeBadge, out miniChangeText);

            tiles[key] = new AssetTileRefs
            {
                Key = key,
                Card = card,
                IconBorder = iconBorder,
                PriceText = priceText,
                ChangeText = changeText,
                ChangeBadge = changeBadge,
                MiniChangeText = miniChangeText,
                BrandColor = brandColor,
                LastPrice = 0m
            };
        }

        private Border CreateAssetTile(string icon, System.Windows.Media.Color brandColor, string title,
            out Border iconBorder, out TextBlock priceText, out TextBlock changeText, out Border changeBadge, out TextBlock miniChangeText)
        {
            var tile = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(28, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, brandColor.R, brandColor.G, brandColor.B)),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(3),
                VerticalAlignment = VerticalAlignment.Center
            };

            var dock = new DockPanel { LastChildFill = true };

            iconBorder = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, brandColor.R, brandColor.G, brandColor.B)),
                BorderBrush = new SolidColorBrush(brandColor),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var iconText = new TextBlock
            {
                Text = icon,
                FontSize = 11,
                Foreground = new SolidColorBrush(brandColor),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Segoe UI")
            };
            iconBorder.Child = iconText;
            DockPanel.SetDock(iconBorder, Dock.Left);
            dock.Children.Add(iconBorder);

            changeBadge = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 2, 5, 2),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            changeText = new TextBlock
            {
                Text = "--%",
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            changeBadge.Child = changeText;
            DockPanel.SetDock(changeBadge, Dock.Right);
            dock.Children.Add(changeBadge);

            var textStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 2, 0)
            };

            // Fila superior dentro de la tarjeta: Título a la izquierda y Mini % en la esquina superior derecha (para Modo Minimalista)
            var topTitleDock = new DockPanel { LastChildFill = false };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(brandColor),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                Effect = new DropShadowEffect
                {
                    Color = brandColor,
                    BlurRadius = 4,
                    ShadowDepth = 0,
                    Opacity = 0.50
                }
            };
            DockPanel.SetDock(titleBlock, Dock.Left);
            topTitleDock.Children.Add(titleBlock);

            miniChangeText = new TextBlock
            {
                Text = "",
                FontSize = 8.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(6, 0, 0, 0),
                Visibility = Visibility.Collapsed,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            DockPanel.SetDock(miniChangeText, Dock.Right);
            topTitleDock.Children.Add(miniChangeText);

            textStack.Children.Add(topTitleDock);

            priceText = new TextBlock
            {
                Text = "Cargando...",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255)),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            textStack.Children.Add(priceText);
            dock.Children.Add(textStack);

            tile.Child = dock;
            return tile;
        }

        private System.Windows.Shapes.Ellipse CreateStatusDot()
        {
            return new System.Windows.Shapes.Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)),
                Margin = new Thickness(2, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(16, 185, 129),
                    BlurRadius = 6,
                    ShadowDepth = 0,
                    Opacity = 0.85
                }
            };
        }

        public bool IsAssetEnabled(string key)
        {
            switch (key)
            {
                case "BTC": return config.ShowBtc;
                case "PEPE": return config.ShowPepe;
                case "ETH": return config.ShowEth;
                case "SOL": return config.ShowSol;
                case "NDX": return config.ShowNdx;
                case "SPX": return config.ShowSpx;
                case "MXN": return config.ShowUsdMxn;
                case "GOLD": return config.ShowGold;
                case "NQ": return config.ShowNq;
                default: return false;
            }
        }

        public void SetAssetEnabled(string key, bool value)
        {
            switch (key)
            {
                case "BTC": config.ShowBtc = value; break;
                case "PEPE": config.ShowPepe = value; break;
                case "ETH": config.ShowEth = value; break;
                case "SOL": config.ShowSol = value; break;
                case "NDX": config.ShowNdx = value; break;
                case "SPX": config.ShowSpx = value; break;
                case "MXN": config.ShowUsdMxn = value; break;
                case "GOLD": config.ShowGold = value; break;
                case "NQ": config.ShowNq = value; break;
            }
        }

        public int GetVisibleAssetCount()
        {
            int count = 0;
            for (int i = 0; i < assetOrder.Length; i++)
            {
                if (IsAssetEnabled(assetOrder[i])) count++;
            }
            return count;
        }

        public void ApplyTheme()
        {
            if (outerBorder == null) return;

            if (isSleepMode)
            {
                outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(248, 8, 10, 15));
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, 99, 102, 241));
                outerBorder.BorderThickness = new Thickness(1.5);
                return;
            }

            if (!isLocked)
            {
                outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, 13, 17, 23));
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 229, 255));
                outerBorder.BorderThickness = new Thickness(1.5);
                return;
            }

            string theme = config.Theme ?? "Obsidian";
            byte tileAlpha = 28;

            switch (theme)
            {
                case "OLED":
                    outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(252, 0, 0, 0));
                    outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, 38, 38, 38));
                    outerBorder.BorderThickness = new Thickness(1.0);
                    tileAlpha = 18;
                    break;
                case "Cyber":
                    outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(238, 7, 15, 30));
                    outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, 14, 165, 233));
                    outerBorder.BorderThickness = new Thickness(1.4);
                    tileAlpha = 35;
                    break;
                case "Emerald":
                    outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(238, 6, 20, 16));
                    outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 16, 185, 129));
                    outerBorder.BorderThickness = new Thickness(1.3);
                    tileAlpha = 32;
                    break;
                case "Ghost":
                    outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(10, 0, 0, 0));
                    outerBorder.BorderBrush = System.Windows.Media.Brushes.Transparent;
                    outerBorder.BorderThickness = new Thickness(0);
                    tileAlpha = 45;
                    break;
                case "Obsidian":
                default:
                    outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 13, 17, 23));
                    outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 48, 54, 69));
                    outerBorder.BorderThickness = new Thickness(1.2);
                    tileAlpha = 28;
                    break;
            }

            foreach (var kv in tiles)
            {
                kv.Value.Card.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(tileAlpha, 255, 255, 255));
            }
        }

        public void RebuildLayout()
        {
            var activeCards = new List<Border>();
            for (int i = 0; i < assetOrder.Length; i++)
            {
                string key = assetOrder[i];
                if (IsAssetEnabled(key) && tiles.ContainsKey(key))
                {
                    activeCards.Add(tiles[key].Card);
                }
            }

            if (activeCards.Count == 0)
            {
                config.ShowBtc = true;
                activeCards.Add(tiles["BTC"].Card);
            }

            foreach (var kv in tiles)
            {
                var p = kv.Value.Card.Parent as System.Windows.Controls.Panel;
                if (p != null) p.Children.Remove(kv.Value.Card);
            }

            ApplyCardElementsVisibility();
            ApplyTheme();

            contentContainer.Child = null;
            string mode = config.LayoutMode ?? "Grid";

            bool compactTile = config.MinimalistMode || (!config.ShowIcons && !config.ShowChangeBadges);

            if (mode == "Horizontal")
            {
                headerRow.Visibility = Visibility.Collapsed;

                var hPanel = new StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                if (statusDotInline == null)
                {
                    statusDotInline = CreateStatusDot();
                    statusDotInline.Margin = new Thickness(2, 0, 6, 0);
                }
                else
                {
                    var p = statusDotInline.Parent as System.Windows.Controls.Panel;
                    if (p != null) p.Children.Remove(statusDotInline);
                }

                statusDotInline.Visibility = config.ShowHeader ? Visibility.Visible : Visibility.Collapsed;
                hPanel.Children.Add(statusDotInline);

                for (int i = 0; i < activeCards.Count; i++)
                {
                    activeCards[i].MinWidth = compactTile ? 80 : 140;
                    hPanel.Children.Add(activeCards[i]);
                }

                contentContainer.Child = hPanel;
            }
            else if (mode == "Vertical")
            {
                headerRow.Visibility = config.ShowHeader ? Visibility.Visible : Visibility.Collapsed;

                var vPanel = new StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Vertical,
                    VerticalAlignment = VerticalAlignment.Center
                };

                for (int i = 0; i < activeCards.Count; i++)
                {
                    activeCards[i].MinWidth = compactTile ? 90 : 160;
                    vPanel.Children.Add(activeCards[i]);
                }

                contentContainer.Child = vPanel;
            }
            else // Default: "Grid" (2 Columnas)
            {
                headerRow.Visibility = config.ShowHeader ? Visibility.Visible : Visibility.Collapsed;

                var grid = new System.Windows.Controls.Grid();
                int n = activeCards.Count;
                int columns = n == 1 ? 1 : 2;
                int rows = (n + 1) / 2;

                for (int c = 0; c < columns; c++)
                {
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                }
                for (int r = 0; r < rows; r++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                for (int i = 0; i < n; i++)
                {
                    var card = activeCards[i];
                    card.MinWidth = compactTile ? 85 : 150;
                    int r = i / 2;
                    int c = i % 2;
                    System.Windows.Controls.Grid.SetRow(card, r);
                    System.Windows.Controls.Grid.SetColumn(card, c);
                    System.Windows.Controls.Grid.SetColumnSpan(card, (n % 2 == 1 && i == n - 1 && n > 1) ? 2 : 1);
                    grid.Children.Add(card);
                }

                contentContainer.Child = grid;
            }

            if (lastMarketData != null)
            {
                UpdateUI(lastMarketData, false);
            }
        }

        private void ApplyCardElementsVisibility()
        {
            bool showIcons = !config.MinimalistMode && config.ShowIcons;
            bool showBadges = !config.MinimalistMode && config.ShowChangeBadges;
            bool showMiniCorner = config.MinimalistMode && config.ShowChangeBadges;

            var iconVis = showIcons ? Visibility.Visible : Visibility.Collapsed;
            var badgeVis = showBadges ? Visibility.Visible : Visibility.Collapsed;
            var miniVis = showMiniCorner ? Visibility.Visible : Visibility.Collapsed;

            foreach (var kv in tiles)
            {
                if (kv.Value.IconBorder != null) kv.Value.IconBorder.Visibility = iconVis;
                if (kv.Value.ChangeBadge != null) kv.Value.ChangeBadge.Visibility = badgeVis;
                if (kv.Value.MiniChangeText != null) kv.Value.MiniChangeText.Visibility = miniVis;
            }
        }

        private void SetStatusColor(System.Windows.Media.Color color, string tooltip)
        {
            var brush = new SolidColorBrush(color);
            var effect = new DropShadowEffect
            {
                Color = color,
                BlurRadius = 6,
                ShadowDepth = 0,
                Opacity = 0.85
            };

            if (statusDotTop != null)
            {
                statusDotTop.Fill = brush;
                statusDotTop.Effect = effect;
                statusDotTop.ToolTip = tooltip;
            }
            if (statusDotInline != null)
            {
                statusDotInline.Fill = brush;
                statusDotInline.Effect = effect;
                statusDotInline.ToolTip = tooltip;
            }
        }

        private void EnsureVisibleOnScreen()
        {
            this.UpdateLayout();
            double areaLeft = SystemParameters.WorkArea.Left;
            double areaTop = SystemParameters.WorkArea.Top;
            double areaWidth = SystemParameters.WorkArea.Width;
            double areaHeight = SystemParameters.WorkArea.Height;

            double w = this.ActualWidth > 0 ? this.ActualWidth : 330;
            double h = this.ActualHeight > 0 ? this.ActualHeight : 90;

            if (this.Left + w > areaLeft + areaWidth)
            {
                this.Left = Math.Max(areaLeft + 10, areaLeft + areaWidth - w - 16);
            }
            if (this.Left < areaLeft)
            {
                this.Left = areaLeft + 10;
            }

            if (this.Top + h > areaTop + areaHeight)
            {
                this.Top = Math.Max(areaTop + 10, areaTop + areaHeight - h - 16);
            }
            if (this.Top < areaTop)
            {
                this.Top = areaTop + 10;
            }
        }

        private void ApplyScale(double scale)
        {
            config.Scale = scale;
            if (scaleTransform != null)
            {
                scaleTransform.ScaleX = scale;
                scaleTransform.ScaleY = scale;
            }
        }

        public void SetScale(double scale, bool save = true)
        {
            if (isSleepMode) return;
            scale = Math.Max(0.50, Math.Min(scale, 3.00));
            ApplyScale(scale);
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            if (save) SaveConfig();
            NotifyStateChanged();
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (isSleepMode && e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                double screenW = SystemParameters.PrimaryScreenWidth;
                double screenH = SystemParameters.PrimaryScreenHeight;
                this.Left = Math.Max(0, (screenW - e.NewSize.Width) / 2);
                this.Top = Math.Max(0, (screenH - e.NewSize.Height) / 2);
            }
        }

        public void ToggleSleepMode()
        {
            isSleepMode = !isSleepMode;
            if (isSleepMode)
            {
                if (isOverlayHidden)
                {
                    ToggleOverlayVisibility();
                }

                preSleepX = this.Left;
                preSleepY = this.Top;
                preSleepScale = config.Scale;
                preSleepLayout = config.LayoutMode ?? "Grid";
                preSleepMinimalist = config.MinimalistMode;

                this.Left = 0;
                this.Top = 0;

                config.LayoutMode = "Grid";
                config.MinimalistMode = false;

                sleepHeader.Visibility = Visibility.Visible;
                ApplyTheme();
                RebuildLayout();

                scaleTransform.ScaleX = 1.0;
                scaleTransform.ScaleY = 1.0;
                outerBorder.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

                double baseW = outerBorder.DesiredSize.Width > 0 ? outerBorder.DesiredSize.Width : 350;
                double baseH = outerBorder.DesiredSize.Height > 0 ? outerBorder.DesiredSize.Height : 220;

                double screenW = SystemParameters.PrimaryScreenWidth;
                double screenH = SystemParameters.PrimaryScreenHeight;

                double fitScaleW = (screenW * 0.82) / baseW;
                double fitScaleH = (screenH * 0.78) / baseH;
                double giantScale = Math.Min(fitScaleW, fitScaleH);
                giantScale = Math.Max(1.6, Math.Min(giantScale, 5.0));

                ApplyScale(giantScale);

                outerBorder.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                this.UpdateLayout();

                double scaledW = outerBorder.DesiredSize.Width > 0 ? outerBorder.DesiredSize.Width : this.ActualWidth;
                double scaledH = outerBorder.DesiredSize.Height > 0 ? outerBorder.DesiredSize.Height : this.ActualHeight;

                this.Left = Math.Max(0, (screenW - scaledW) / 2);
                this.Top = Math.Max(0, (screenH - scaledH) / 2);

                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(CenterSleepWindow));
            }
            else
            {
                sleepHeader.Visibility = Visibility.Collapsed;

                config.LayoutMode = preSleepLayout;
                config.MinimalistMode = preSleepMinimalist;
                ApplyTheme();
                RebuildLayout();

                ApplyScale(preSleepScale > 0 ? preSleepScale : 1.0);

                if (config.PositionPreset == "Custom" && preSleepX >= 0 && preSleepY >= 0)
                {
                    this.Left = preSleepX;
                    this.Top = preSleepY;
                    EnsureVisibleOnScreen();
                }
                else
                {
                    RepositionWindow();
                }

                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!isSleepMode)
                    {
                        if (config.PositionPreset == "Custom" && preSleepX >= 0 && preSleepY >= 0)
                        {
                            this.Left = preSleepX;
                            this.Top = preSleepY;
                            EnsureVisibleOnScreen();
                        }
                        else
                        {
                            RepositionWindow();
                        }
                    }
                }));
            }

            SaveConfig();
            NotifyStateChanged();
        }

        private void CenterSleepWindow()
        {
            if (!isSleepMode) return;

            this.UpdateLayout();

            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;

            double w = this.ActualWidth > 0 ? this.ActualWidth : outerBorder.DesiredSize.Width;
            double h = this.ActualHeight > 0 ? this.ActualHeight : outerBorder.DesiredSize.Height;

            if (w > 0 && h > 0)
            {
                this.Left = Math.Max(0, (screenW - w) / 2);
                this.Top = Math.Max(0, (screenH - h) / 2);
            }
        }

        public void ToggleOverlayVisibility()
        {
            isOverlayHidden = !isOverlayHidden;
            isEdgePeeking = false;
            isMouseHoverFaded = false;
            this.Opacity = config.Opacity;
            this.Visibility = isOverlayHidden ? Visibility.Hidden : Visibility.Visible;
            NotifyStateChanged();
        }

        public bool UpdateHideHotkey(uint modifiers, uint vk, string displayStr)
        {
            if (hwnd != IntPtr.Zero)
            {
                UnregisterHotKey(hwnd, HOTKEY_HIDE_ID);
                bool ok = RegisterHotKey(hwnd, HOTKEY_HIDE_ID, modifiers, vk);
                if (!ok)
                {
                    // Restaurar la anterior si la tecla elegida está reservada por otro programa
                    RegisterHotKey(hwnd, HOTKEY_HIDE_ID, config.HideHotkeyModifiers, config.HideHotkeyVk);
                    return false;
                }
            }

            config.HideHotkeyModifiers = modifiers;
            config.HideHotkeyVk = vk;
            config.HideHotkeyDisplay = displayStr;
            SaveConfig();
            NotifyStateChanged();
            return true;
        }

        private void CheckMouseProximityAndPeek()
        {
            if (!isLocked || isSleepMode)
            {
                if (isMouseHoverFaded)
                {
                    isMouseHoverFaded = false;
                    this.Opacity = config.Opacity;
                }
                return;
            }

            POINT pt;
            if (!GetCursorPos(out pt)) return;

            double cursorX = pt.X;
            double cursorY = pt.Y;
            try
            {
                PresentationSource source = PresentationSource.FromVisual(this);
                if (source != null && source.CompositionTarget != null)
                {
                    System.Windows.Media.Matrix m = source.CompositionTarget.TransformFromDevice;
                    System.Windows.Point dipPt = m.Transform(new System.Windows.Point(pt.X, pt.Y));
                    cursorX = dipPt.X;
                    cursorY = dipPt.Y;
                }
            }
            catch { }

            double winW = this.ActualWidth > 0 ? this.ActualWidth : 330;
            double winH = this.ActualHeight > 0 ? this.ActualHeight : 95;
            double pad = 14;

            bool cursorOverOverlay = (cursorX >= this.Left - pad && cursorX <= this.Left + winW + pad &&
                                      cursorY >= this.Top - pad && cursorY <= this.Top + winH + pad);

            // Caso A: El overlay está oculto con la tecla y el usuario tiene activo el Modo Borde Retráctil (Peek)
            if (isOverlayHidden)
            {
                if (!config.AutoPeekOnEdgeHover)
                {
                    if (isEdgePeeking)
                    {
                        isEdgePeeking = false;
                        this.Visibility = Visibility.Hidden;
                    }
                    return;
                }

                if (!isEdgePeeking)
                {
                    double screenW = SystemParameters.PrimaryScreenWidth;
                    double screenH = SystemParameters.PrimaryScreenHeight;
                    bool nearScreenEdge = (cursorX <= 6 || cursorY <= 6 || cursorX >= screenW - 6 || cursorY >= screenH - 6);

                    if (cursorOverOverlay && nearScreenEdge)
                    {
                        isEdgePeeking = true;
                        this.Opacity = config.Opacity;
                        this.Visibility = Visibility.Visible;
                    }
                }
                else
                {
                    if (!cursorOverOverlay)
                    {
                        isEdgePeeking = false;
                        this.Visibility = Visibility.Hidden;
                    }
                }
                return;
            }

            // Caso B: El overlay está visible -> Modo Fantasma al Acercar el Ratón (Opción 3)
            if (config.AutoFadeOnMouseHover)
            {
                if (cursorOverOverlay && !isMouseHoverFaded)
                {
                    isMouseHoverFaded = true;
                    this.Opacity = Math.Max(0.02, Math.Min(0.45, config.HoverFadeOpacity));
                }
                else if (!cursorOverOverlay && isMouseHoverFaded)
                {
                    isMouseHoverFaded = false;
                    this.Opacity = config.Opacity;
                }
            }
            else if (isMouseHoverFaded)
            {
                isMouseHoverFaded = false;
                this.Opacity = config.Opacity;
            }
        }

        public void ToggleMinimalistMode()
        {
            config.MinimalistMode = !config.MinimalistMode;
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
            NotifyStateChanged();
        }

        public void RefreshAppearance()
        {
            this.Opacity = config.Opacity;
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
            NotifyStateChanged();
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            hwnd = new WindowInteropHelper(this).Handle;

            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(HwndHook);
            }

            // 1. Ctrl + Alt + M (Move / Lock)
            bool mRegistered = RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_M);
            if (!mRegistered)
            {
                RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | 0x0004, 0x4F);
            }

            // 2. Ctrl + Alt + D (Sleep Mode)
            RegisterHotKey(hwnd, HOTKEY_SLEEP_ID, MOD_CONTROL | MOD_ALT, VK_D);

            // 3. Tecla configurable por el usuario para Ocultar / Mostrar el Overlay (por defecto Ctrl + Alt + H)
            uint hideMods = config.HideHotkeyVk > 0 ? config.HideHotkeyModifiers : (MOD_CONTROL | MOD_ALT);
            uint hideVk = config.HideHotkeyVk > 0 ? config.HideHotkeyVk : VK_H;
            if (!RegisterHotKey(hwnd, HOTKEY_HIDE_ID, hideMods, hideVk))
            {
                RegisterHotKey(hwnd, HOTKEY_HIDE_ID, MOD_CONTROL | MOD_ALT, VK_H);
            }

            // 4. Ctrl + Alt + S (Silence Active Alarm)
            RegisterHotKey(hwnd, HOTKEY_SILENCE_ID, MOD_CONTROL | MOD_ALT, VK_S);

            ApplyClickThrough(true);

            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));

            // Timer de detección de proximidad del ratón (Modo Fantasma + Borde Retráctil Peek)
            mouseProximityTimer = new System.Windows.Threading.DispatcherTimer();
            mouseProximityTimer.Interval = TimeSpan.FromMilliseconds(90);
            mouseProximityTimer.Tick += (s, ev) => CheckMouseProximityAndPeek();
            mouseProximityTimer.Start();

            keepTopTimer = new System.Windows.Threading.DispatcherTimer();
            keepTopTimer.Interval = TimeSpan.FromSeconds(3);
            keepTopTimer.Tick += (s, ev) =>
            {
                if (hwnd != IntPtr.Zero && (!isOverlayHidden || isEdgePeeking))
                {
                    SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            };
            keepTopTimer.Start();

            fetchTimer = new System.Windows.Threading.DispatcherTimer();
            fetchTimer.Interval = TimeSpan.FromSeconds(config.IntervalSeconds);
            fetchTimer.Tick += (s, ev) => TriggerDataFetch();
            fetchTimer.Start();

            TriggerDataFetch();
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID)
                {
                    ToggleLockMode();
                    handled = true;
                }
                else if (id == HOTKEY_SLEEP_ID)
                {
                    ToggleSleepMode();
                    handled = true;
                }
                else if (id == HOTKEY_HIDE_ID)
                {
                    ToggleOverlayVisibility();
                    handled = true;
                }
                else if (id == HOTKEY_SILENCE_ID)
                {
                    StopActiveAlarm();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void ApplyClickThrough(bool locked)
        {
            isLocked = locked;
            if (hwnd != IntPtr.Zero)
            {
                int style = GetWindowLong(hwnd, GWL_EXSTYLE);
                if (isLocked)
                {
                    SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW);
                }
                else
                {
                    SetWindowLong(hwnd, GWL_EXSTYLE, (style & ~WS_EX_TRANSPARENT) | WS_EX_LAYERED | WS_EX_TOOLWINDOW);
                }
            }

            if (isLocked)
            {
                moveHeader.Visibility = Visibility.Collapsed;
                outerBorder.Cursor = System.Windows.Input.Cursors.Arrow;
                SaveConfig();
            }
            else
            {
                if (isOverlayHidden)
                {
                    ToggleOverlayVisibility();
                }
                moveHeader.Visibility = Visibility.Visible;
                outerBorder.Cursor = System.Windows.Input.Cursors.SizeAll;
            }

            ApplyTheme();
            NotifyStateChanged();
        }

        public void ToggleLockMode()
        {
            ApplyClickThrough(!isLocked);
        }

        #region Data Fetching
        public bool IsAssetMonitoredForVolatility(string key)
        {
            if (config.VolatilityMonitoredAssets == null) return true;
            return config.VolatilityMonitoredAssets.Contains(key);
        }

        public void ToggleAssetVolatilityMonitoring(string key)
        {
            if (config.VolatilityMonitoredAssets == null)
            {
                config.VolatilityMonitoredAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };
            }
            if (config.VolatilityMonitoredAssets.Contains(key))
            {
                config.VolatilityMonitoredAssets.Remove(key);
            }
            else
            {
                config.VolatilityMonitoredAssets.Add(key);
            }
            SaveConfig();
            TriggerDataFetch();
            NotifyStateChanged();
        }

        private bool ShouldFetchAsset(string key)
        {
            if (IsAssetEnabled(key)) return true;
            if (config.VolatilityScannerEnabled && IsAssetMonitoredForVolatility(key)) return true;
            if (config.Alarms != null)
            {
                for (int i = 0; i < config.Alarms.Count; i++)
                {
                    var a = config.Alarms[i];
                    if (a != null && a.Enabled && a.AssetKey == key)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void TriggerDataFetch()
        {
            SetStatusColor(System.Windows.Media.Color.FromRgb(245, 158, 11), "Actualizando cotizaciones...");

            ThreadPool.QueueUserWorkItem(state =>
            {
                var data = FetchAllMarketData();
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    UpdateUI(data, true);
                    EvaluateTradingAlarmsAndVolatility(data);
                    if (MarketDataUpdated != null)
                    {
                        MarketDataUpdated(data);
                    }
                }));
            });
        }

        private MarketData FetchAllMarketData()
        {
            var data = new MarketData();
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2

            // 1. BTC
            if (ShouldFetchAsset("BTC"))
            {
                FetchBinancePair("BTCUSDT", "bitcoin", out data.BtcPrice, out data.BtcChange);
                SeedBinanceKlinesIfNeeded("BTC", "BTCUSDT");
            }

            // 2. PEPE
            if (ShouldFetchAsset("PEPE"))
            {
                try
                {
                    string pepeJson = HttpGet("https://api.binance.com/api/v3/ticker/24hr?symbol=PEPEUSDT", 4000);
                    var pepeObj = jsonSerializer.Deserialize<Dictionary<string, object>>(pepeJson);
                    data.PepeRawString = (string)pepeObj["lastPrice"];
                    data.PepePrice = decimal.Parse(data.PepeRawString, CultureInfo.InvariantCulture);
                    data.PepeChange = decimal.Parse((string)pepeObj["priceChangePercent"], CultureInfo.InvariantCulture);
                }
                catch
                {
                    try
                    {
                        string cgJson = HttpGet("https://api.coingecko.com/api/v3/simple/price?ids=pepe&vs_currencies=usd&include_24hr_change=true", 4000);
                        var cgObj = jsonSerializer.Deserialize<Dictionary<string, object>>(cgJson);
                        var pepe = (Dictionary<string, object>)cgObj["pepe"];
                        data.PepePrice = Convert.ToDecimal(pepe["usd"], CultureInfo.InvariantCulture);
                        data.PepeRawString = data.PepePrice.ToString(CultureInfo.InvariantCulture);
                        if (pepe.ContainsKey("usd_24h_change"))
                            data.PepeChange = Convert.ToDecimal(pepe["usd_24h_change"], CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
                SeedBinanceKlinesIfNeeded("PEPE", "PEPEUSDT");
            }

            // 3. ETH
            if (ShouldFetchAsset("ETH"))
            {
                FetchBinancePair("ETHUSDT", "ethereum", out data.EthPrice, out data.EthChange);
                SeedBinanceKlinesIfNeeded("ETH", "ETHUSDT");
            }

            // 4. SOL
            if (ShouldFetchAsset("SOL"))
            {
                FetchBinancePair("SOLUSDT", "solana", out data.SolPrice, out data.SolChange);
                SeedBinanceKlinesIfNeeded("SOL", "SOLUSDT");
            }

            // 5. NASDAQ 100
            if (ShouldFetchAsset("NDX"))
            {
                FetchYahooSymbol("%5ENDX", "QQQ", out data.NdxPrice, out data.NdxChange);
            }

            // 6. S&P 500
            if (ShouldFetchAsset("SPX"))
            {
                FetchYahooSymbol("%5EGSPC", "SPY", out data.SpxPrice, out data.SpxChange);
            }

            // 7. USD / MXN
            if (ShouldFetchAsset("MXN"))
            {
                FetchYahooSymbol("USDMXN=X", null, out data.UsdMxnPrice, out data.UsdMxnChange);
                if (data.UsdMxnPrice <= 0)
                {
                    try
                    {
                        string fxJson = HttpGet("https://open.er-api.com/v6/latest/USD", 4000);
                        var fxObj = jsonSerializer.Deserialize<Dictionary<string, object>>(fxJson);
                        var rates = (Dictionary<string, object>)fxObj["rates"];
                        data.UsdMxnPrice = Convert.ToDecimal(rates["MXN"], CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
            }

            // 8. GOLD (XAU/USD via Yahoo GC=F or Binance PAXGUSDT fallback)
            if (ShouldFetchAsset("GOLD"))
            {
                FetchYahooSymbol("GC=F", null, out data.GoldPrice, out data.GoldChange);
                if (data.GoldPrice <= 0)
                {
                    FetchBinancePair("PAXGUSDT", "pax-gold", out data.GoldPrice, out data.GoldChange);
                }
            }

            // 9. NQ (Nasdaq 100 Futures via Yahoo NQ=F)
            if (ShouldFetchAsset("NQ"))
            {
                FetchYahooSymbol("NQ=F", null, out data.NqPrice, out data.NqChange);
            }

            data.LastUpdate = DateTime.Now;
            data.Success = (data.BtcPrice > 0 ||
                            data.PepePrice > 0 ||
                            data.EthPrice > 0 ||
                            data.SolPrice > 0 ||
                            data.NdxPrice > 0 ||
                            data.NqPrice > 0 ||
                            data.SpxPrice > 0 ||
                            data.UsdMxnPrice > 0 ||
                            data.GoldPrice > 0);
            return data;
        }

        private void SeedBinanceKlinesIfNeeded(string assetKey, string binanceSymbol)
        {
            try
            {
                if (!config.VolatilityScannerEnabled) return;

                lock (lastKlineSeedTime)
                {
                    if (lastKlineSeedTime.ContainsKey(assetKey) &&
                        (DateTime.Now - lastKlineSeedTime[assetKey]).TotalMinutes < 3.0)
                    {
                        return;
                    }
                    lastKlineSeedTime[assetKey] = DateTime.Now;
                }

                // Traemos las últimas 96 velas de 15 minutos (cubre 24 horas completas: 15m, 1h, 4h y 24h con máximos y mínimos reales)
                string klineJson = HttpGet("https://api.binance.com/api/v3/klines?symbol=" + binanceSymbol + "&interval=15m&limit=96", 4000);
                var candles = jsonSerializer.Deserialize<ArrayList>(klineJson);
                if (candles == null || candles.Count == 0) return;

                var seededSamples = new List<PriceSample>();
                DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

                for (int i = 0; i < candles.Count; i++)
                {
                    var c = candles[i] as ArrayList;
                    if (c != null && c.Count >= 5)
                    {
                        long openTimeMs = Convert.ToInt64(c[0], CultureInfo.InvariantCulture);
                        DateTime candleTime = epoch.AddMilliseconds(openTimeMs).ToLocalTime();
                        decimal highPrice = decimal.Parse((string)c[2], CultureInfo.InvariantCulture);
                        decimal lowPrice = decimal.Parse((string)c[3], CultureInfo.InvariantCulture);
                        decimal closePrice = decimal.Parse((string)c[4], CultureInfo.InvariantCulture);

                        seededSamples.Add(new PriceSample { Timestamp = candleTime, Price = highPrice });
                        seededSamples.Add(new PriceSample { Timestamp = candleTime.AddMinutes(7), Price = lowPrice });
                        seededSamples.Add(new PriceSample { Timestamp = candleTime.AddMinutes(14), Price = closePrice });
                    }
                }

                lock (priceHistory)
                {
                    priceHistory[assetKey] = seededSamples;
                }
            }
            catch { }
        }

        private void FetchBinancePair(string binanceSymbol, string coingeckoId, out decimal price, out decimal change)
        {
            price = 0m;
            change = 0m;
            try
            {
                string json = HttpGet("https://api.binance.com/api/v3/ticker/24hr?symbol=" + binanceSymbol, 4000);
                var obj = jsonSerializer.Deserialize<Dictionary<string, object>>(json);
                price = decimal.Parse((string)obj["lastPrice"], CultureInfo.InvariantCulture);
                change = decimal.Parse((string)obj["priceChangePercent"], CultureInfo.InvariantCulture);
            }
            catch
            {
                if (!string.IsNullOrEmpty(coingeckoId))
                {
                    try
                    {
                        string cgJson = HttpGet("https://api.coingecko.com/api/v3/simple/price?ids=" + coingeckoId + "&vs_currencies=usd&include_24hr_change=true", 4000);
                        var cgObj = jsonSerializer.Deserialize<Dictionary<string, object>>(cgJson);
                        var item = (Dictionary<string, object>)cgObj[coingeckoId];
                        price = Convert.ToDecimal(item["usd"], CultureInfo.InvariantCulture);
                        if (item.ContainsKey("usd_24h_change"))
                            change = Convert.ToDecimal(item["usd_24h_change"], CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
            }
        }

        private void FetchYahooSymbol(string primarySymbol, string fallbackSymbol, out decimal price, out decimal change)
        {
            price = 0m;
            change = 0m;
            if (!TryFetchSingleYahoo(primarySymbol, out price, out change) && !string.IsNullOrEmpty(fallbackSymbol))
            {
                TryFetchSingleYahoo(fallbackSymbol, out price, out change);
            }
        }

        private bool TryFetchSingleYahoo(string symbol, out decimal price, out decimal change)
        {
            price = 0m;
            change = 0m;
            try
            {
                string json = HttpGet("https://query1.finance.yahoo.com/v8/finance/chart/" + symbol + "?interval=1d", 4500);
                var obj = jsonSerializer.Deserialize<Dictionary<string, object>>(json);
                var chart = (Dictionary<string, object>)obj["chart"];
                var results = (ArrayList)chart["result"];
                var meta = (Dictionary<string, object>)((Dictionary<string, object>)results[0])["meta"];
                price = Convert.ToDecimal(meta["regularMarketPrice"], CultureInfo.InvariantCulture);

                if (meta.ContainsKey("regularMarketChangePercent") && meta["regularMarketChangePercent"] != null)
                {
                    change = Convert.ToDecimal(meta["regularMarketChangePercent"], CultureInfo.InvariantCulture);
                }
                else if (meta.ContainsKey("chartPreviousClose") && meta["chartPreviousClose"] != null)
                {
                    decimal prev = Convert.ToDecimal(meta["chartPreviousClose"], CultureInfo.InvariantCulture);
                    if (prev > 0)
                        change = ((price - prev) / prev) * 100m;
                }
                return price > 0;
            }
            catch
            {
                return false;
            }
        }

        private string HttpGet(string url, int timeoutMs)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";
            req.Accept = "application/json, text/plain, */*";
            req.Headers.Add("Accept-Language", "en-US,en;q=0.9");
            req.Timeout = timeoutMs;
            using (var resp = req.GetResponse())
            using (var reader = new StreamReader(resp.GetResponseStream()))
            {
                return reader.ReadToEnd();
            }
        }

        private void UpdateUI(MarketData data, bool allowFlash)
        {
            lastMarketData = data;
            if (data == null) return;

            if (data.Success)
            {
                SetStatusColor(System.Windows.Media.Color.FromRgb(16, 185, 129),
                    "Última actualización: " + data.LastUpdate.ToString("HH:mm:ss"));

                if (config.ShowBtc && data.BtcPrice > 0)
                    UpdateSingleTile("BTC", "$" + data.BtcPrice.ToString("N0", CultureInfo.InvariantCulture), data.BtcPrice, data.BtcChange, allowFlash);

                if (config.ShowPepe && data.PepePrice > 0)
                    UpdateSingleTile("PEPE", FormatPepePrice(data.PepePrice, data.PepeRawString, config.PepeFormat), data.PepePrice, data.PepeChange, allowFlash);

                if (config.ShowEth && data.EthPrice > 0)
                    UpdateSingleTile("ETH", "$" + data.EthPrice.ToString("N0", CultureInfo.InvariantCulture), data.EthPrice, data.EthChange, allowFlash);

                if (config.ShowSol && data.SolPrice > 0)
                    UpdateSingleTile("SOL", "$" + data.SolPrice.ToString("N2", CultureInfo.InvariantCulture), data.SolPrice, data.SolChange, allowFlash);

                if (config.ShowNdx && data.NdxPrice > 0)
                    UpdateSingleTile("NDX", data.NdxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts", data.NdxPrice, data.NdxChange, allowFlash);

                if (config.ShowNq && data.NqPrice > 0)
                    UpdateSingleTile("NQ", data.NqPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts", data.NqPrice, data.NqChange, allowFlash);

                if (config.ShowSpx && data.SpxPrice > 0)
                    UpdateSingleTile("SPX", data.SpxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts", data.SpxPrice, data.SpxChange, allowFlash);

                if (config.ShowUsdMxn && data.UsdMxnPrice > 0)
                    UpdateSingleTile("MXN", "$" + data.UsdMxnPrice.ToString("N2", CultureInfo.InvariantCulture) + " MXN", data.UsdMxnPrice, data.UsdMxnChange, allowFlash);

                if (config.ShowGold && data.GoldPrice > 0)
                    UpdateSingleTile("GOLD", "$" + data.GoldPrice.ToString("N0", CultureInfo.InvariantCulture), data.GoldPrice, data.GoldChange, allowFlash);
            }
            else
            {
                SetStatusColor(System.Windows.Media.Color.FromRgb(239, 68, 68),
                    "Error al sincronizar datos. Reintentando...");
            }
        }

        private void UpdateSingleTile(string key, string formattedPrice, decimal numericPrice, decimal change, bool allowFlash)
        {
            if (!tiles.ContainsKey(key)) return;
            var t = tiles[key];
            t.PriceText.Text = formattedPrice;
            ApplyBadgeChange(t.ChangeText, t.ChangeBadge, t.MiniChangeText, change);

            if (allowFlash && config.FlashOnUpdate && t.LastPrice > 0m && numericPrice != t.LastPrice)
            {
                bool up = numericPrice > t.LastPrice;
                var flashColor = up
                    ? System.Windows.Media.Color.FromRgb(74, 222, 128)
                    : System.Windows.Media.Color.FromRgb(248, 113, 113);

                var brush = new SolidColorBrush(flashColor);
                t.PriceText.Foreground = brush;
                var anim = new ColorAnimation(
                    flashColor,
                    Colors.White,
                    new Duration(TimeSpan.FromMilliseconds(750)));
                brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
            }
            t.LastPrice = numericPrice;
        }

        public string FormatPepePrice(decimal price, string rawString, string mode)
        {
            if (price <= 0) return "0";

            if (mode == "Dec4")
            {
                return "$" + price.ToString("F4", CultureInfo.InvariantCulture);
            }

            if (mode == "Compact")
            {
                string s = price.ToString("0.0000000000", CultureInfo.InvariantCulture);
                int dot = s.IndexOf('.');
                string frac = dot != -1 ? s.Substring(dot + 1) : "";
                int zeros = 0;
                while (zeros < frac.Length && frac[zeros] == '0') zeros++;
                string[] subDigits = { "₀", "₁", "₂", "₃", "₄", "₅", "₆", "₇", "₈", "₉" };
                string zeroSub = zeros < 10 ? subDigits[zeros] : zeros.ToString();
                int roundDecimals = zeros + 4;
                decimal rounded = Math.Round(price, roundDecimals);
                string rStr = rounded.ToString("0.0000000000", CultureInfo.InvariantCulture);
                string activeDigits = rStr.Substring(dot + 1 + zeros);
                if (activeDigits.Length > 4) activeDigits = activeDigits.Substring(0, 4);
                return "$0.0" + zeroSub + activeDigits;
            }

            if (mode == "Sig4")
            {
                string s = price.ToString("0.0000000000", CultureInfo.InvariantCulture);
                int dot = s.IndexOf('.');
                string frac = dot != -1 ? s.Substring(dot + 1) : "";
                int zeros = 0;
                while (zeros < frac.Length && frac[zeros] == '0') zeros++;
                int sigDecimals = zeros + 4;
                decimal sigRounded = Math.Round(price, Math.Min(sigDecimals, 12));
                return "$" + sigRounded.ToString("0." + new string('0', sigDecimals), CultureInfo.InvariantCulture);
            }

            string strToParse = !string.IsNullOrEmpty(rawString) ? rawString : price.ToString("0.################", CultureInfo.InvariantCulture);
            int dotIdx = strToParse.IndexOf('.');
            if (dotIdx != -1)
            {
                string fracPart = strToParse.Substring(dotIdx + 1);
                string active = fracPart.TrimStart('0');
                if (!string.IsNullOrEmpty(active))
                {
                    return active;
                }
            }
            return price.ToString(CultureInfo.InvariantCulture);
        }

        private void ApplyBadgeChange(TextBlock textBlock, Border badgeBorder, TextBlock miniChangeText, decimal change)
        {
            if (change > 0)
            {
                string pctStr = "+" + change.ToString("F2", CultureInfo.InvariantCulture) + "%";
                var upColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 197, 94));
                textBlock.Text = "▲ " + pctStr;
                textBlock.Foreground = upColor;
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 34, 197, 94));
                if (miniChangeText != null)
                {
                    miniChangeText.Text = pctStr;
                    miniChangeText.Foreground = upColor;
                }
            }
            else if (change < 0)
            {
                string pctStr = change.ToString("F2", CultureInfo.InvariantCulture) + "%";
                var downColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
                textBlock.Text = "▼ " + pctStr;
                textBlock.Foreground = downColor;
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 239, 68, 68));
                if (miniChangeText != null)
                {
                    miniChangeText.Text = pctStr;
                    miniChangeText.Foreground = downColor;
                }
            }
            else
            {
                var neutralColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184));
                textBlock.Text = "  0.00%";
                textBlock.Foreground = neutralColor;
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 148, 163, 184));
                if (miniChangeText != null)
                {
                    miniChangeText.Text = "0.00%";
                    miniChangeText.Foreground = neutralColor;
                }
            }
        }

        public decimal GetAssetPrice(MarketData d, string key)
        {
            if (d == null) return 0m;
            switch (key)
            {
                case "BTC": return d.BtcPrice;
                case "PEPE": return d.PepePrice;
                case "ETH": return d.EthPrice;
                case "SOL": return d.SolPrice;
                case "NDX": return d.NdxPrice;
                case "SPX": return d.SpxPrice;
                case "MXN": return d.UsdMxnPrice;
                case "GOLD": return d.GoldPrice;
                case "NQ": return d.NqPrice;
                default: return 0m;
            }
        }

        public decimal GetAsset24hChange(MarketData d, string key)
        {
            if (d == null) return 0m;
            switch (key)
            {
                case "BTC": return d.BtcChange;
                case "PEPE": return d.PepeChange;
                case "ETH": return d.EthChange;
                case "SOL": return d.SolChange;
                case "NDX": return d.NdxChange;
                case "SPX": return d.SpxChange;
                case "MXN": return d.UsdMxnChange;
                case "GOLD": return d.GoldChange;
                case "NQ": return d.NqChange;
                default: return 0m;
            }
        }

        public string FormatAssetPrice(string key, decimal price)
        {
            if (price <= 0m) return "--";
            if (key == "PEPE")
            {
                string active = FormatPepePrice(price, null, "Digits");
                return active + " ($" + price.ToString("0.00000000", CultureInfo.InvariantCulture) + ")";
            }
            if (key == "SOL" || key == "MXN")
            {
                return "$" + price.ToString("N2", CultureInfo.InvariantCulture);
            }
            if (key == "NDX" || key == "SPX" || key == "NQ")
            {
                return price.ToString("N0", CultureInfo.InvariantCulture) + " pts";
            }
            return "$" + price.ToString("N0", CultureInfo.InvariantCulture);
        }

        public bool TryParseUserTargetPrice(string assetKey, string rawInput, out decimal targetPrice, out string displayStr)
        {
            targetPrice = 0m;
            displayStr = "";
            if (string.IsNullOrEmpty(rawInput)) return false;

            string clean = rawInput.Trim().Replace("$", "").Replace(",", "").Replace("pts", "").Trim();
            decimal val;
            if (!decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out val) || val <= 0m)
            {
                return false;
            }

            if (assetKey == "PEPE" && val >= 1m)
            {
                // El usuario escribió dígitos activos como "427" o "1427"
                decimal currentPepe = (lastMarketData != null && lastMarketData.PepePrice > 0m)
                    ? lastMarketData.PepePrice
                    : 0.00000500m;

                string curDigits = FormatPepePrice(currentPepe, lastMarketData != null ? lastMarketData.PepeRawString : null, "Digits");
                decimal curInt;
                if (decimal.TryParse(curDigits, NumberStyles.Any, CultureInfo.InvariantCulture, out curInt) && curInt > 0m)
                {
                    decimal unitStep = currentPepe / curInt;
                    targetPrice = val * unitStep;
                }
                else
                {
                    targetPrice = val * 0.00000001m;
                }
                displayStr = clean + " ($" + targetPrice.ToString("0.00000000", CultureInfo.InvariantCulture) + ")";
                return true;
            }

            targetPrice = val;
            displayStr = FormatAssetPrice(assetKey, targetPrice);
            return true;
        }

        public bool GetTimeframeRadarMetrics(string key, int winMinutes, decimal thresholdPct,
            out decimal curPrice, out decimal maxInWin, out decimal minInWin,
            out decimal buyTriggerPrice, out decimal sellTriggerPrice,
            out decimal pctToBuy, out decimal pctToSell)
        {
            curPrice = GetAssetPrice(lastMarketData, key);
            maxInWin = curPrice;
            minInWin = curPrice;
            buyTriggerPrice = 0m;
            sellTriggerPrice = 0m;
            pctToBuy = 0m;
            pctToSell = 0m;

            if (curPrice <= 0m) return false;

            DateTime now = DateTime.Now;
            lock (priceHistory)
            {
                if (priceHistory.ContainsKey(key))
                {
                    DateTime winStart = now.AddMinutes(-winMinutes);
                    var samples = priceHistory[key];
                    for (int s = 0; s < samples.Count; s++)
                    {
                        if (samples[s].Timestamp >= winStart && samples[s].Price > 0m)
                        {
                            if (samples[s].Price > maxInWin) maxInWin = samples[s].Price;
                            if (samples[s].Price < minInWin) minInWin = samples[s].Price;
                        }
                    }
                }
            }

            if (winMinutes >= 1440 && lastMarketData != null)
            {
                decimal chg24 = GetAsset24hChange(lastMarketData, key);
                if (chg24 > 0m)
                {
                    decimal approxOpen = curPrice / (1m + (chg24 / 100m));
                    if (approxOpen < minInWin) minInWin = approxOpen;
                }
                else if (chg24 < 0m)
                {
                    decimal approxOpen = curPrice / (1m + (chg24 / 100m));
                    if (approxOpen > maxInWin) maxInWin = approxOpen;
                }
            }

            buyTriggerPrice = maxInWin * (1m - (thresholdPct / 100m));
            sellTriggerPrice = minInWin * (1m + (thresholdPct / 100m));

            pctToBuy = ((buyTriggerPrice - curPrice) / curPrice) * 100m;
            pctToSell = ((sellTriggerPrice - curPrice) / curPrice) * 100m;

            return true;
        }

        private void EvaluateTradingAlarmsAndVolatility(MarketData data)
        {
            if (data == null || !data.Success) return;

            DateTime now = DateTime.Now;

            // 1. Registrar muestra de precio actual en el historial circular
            lock (priceHistory)
            {
                for (int i = 0; i < assetOrder.Length; i++)
                {
                    string k = assetOrder[i];
                    decimal p = GetAssetPrice(data, k);
                    if (p <= 0m) continue;

                    if (!priceHistory.ContainsKey(k))
                    {
                        priceHistory[k] = new List<PriceSample>();
                    }
                    var list = priceHistory[k];
                    list.Add(new PriceSample { Timestamp = now, Price = p });

                    // Limpiar muestras de más de 25 horas
                    DateTime cutoff = now.AddHours(-25);
                    list.RemoveAll(s => s.Timestamp < cutoff);
                }
            }

            // 2. Evaluar Alarmas de Precio Objetivo (Entrada / Venta)
            if (config.Alarms != null)
            {
                bool anyChanged = false;
                for (int i = 0; i < config.Alarms.Count; i++)
                {
                    var alarm = config.Alarms[i];
                    if (alarm == null || !alarm.Enabled || alarm.TargetPrice <= 0m) continue;

                    decimal curPrice = GetAssetPrice(data, alarm.AssetKey);
                    if (curPrice <= 0m) continue;

                    bool hitBelow = (alarm.Direction == "Below" && curPrice <= alarm.TargetPrice);
                    bool hitAbove = (alarm.Direction == "Above" && curPrice >= alarm.TargetPrice);

                    if (hitBelow || hitAbove)
                    {
                        alarm.Enabled = false;
                        alarm.Triggered = true;
                        alarm.LastTriggeredAt = now.ToString("HH:mm:ss");
                        anyChanged = true;

                        bool isEntry = (alarm.Direction == "Below");
                        string badge = isEntry
                            ? "🟢 OPORTUNIDAD DE ENTRADA (COMPRA)"
                            : "🔴 OPORTUNIDAD DE VENTA (SALIDA)";
                        string title = alarm.AssetKey + (isEntry ? " bajó a tu zona de compra: " : " subió a tu zona de venta: ") + FormatAssetPrice(alarm.AssetKey, curPrice);
                        string detail = "Objetivo configurado: " + (string.IsNullOrEmpty(alarm.DisplayTarget) ? FormatAssetPrice(alarm.AssetKey, alarm.TargetPrice) : alarm.DisplayTarget)
                            + (string.IsNullOrEmpty(alarm.Note) ? "" : " • Nota: " + alarm.Note);

                        FireTradingAlert(badge, title, detail, isEntry, alarm.AssetKey, isEntry ? "Alarma Entrada" : "Alarma Venta");
                    }
                }
                if (anyChanged)
                {
                    SaveConfig();
                    NotifyStateChanged();
                }
            }

            // 3. Evaluar Movimientos Bruscos / Escáner Multi-Moneda y Multi-Tiempo Simultáneo
            if (config.VolatilityScannerEnabled && (config.AlertOnDipBuy || config.AlertOnPumpSell))
            {
                int cooldownMin = config.VolatilityCooldownMinutes > 0 ? config.VolatilityCooldownMinutes : 20;

                int[] winList = new int[] { 15, 60, 240, 1440 };
                bool[] winActive = new bool[]
                {
                    config.Scan15mEnabled,
                    config.Scan1hEnabled,
                    config.Scan4hEnabled,
                    config.Scan24hEnabled
                };
                decimal[] winThresholds = new decimal[]
                {
                    config.Threshold15mPercent > 0m ? config.Threshold15mPercent : 5.0m,
                    config.Threshold1hPercent > 0m ? config.Threshold1hPercent : 8.0m,
                    config.Threshold4hPercent > 0m ? config.Threshold4hPercent : 10.0m,
                    config.Threshold24hPercent > 0m ? config.Threshold24hPercent : 15.0m
                };

                for (int i = 0; i < assetOrder.Length; i++)
                {
                    string key = assetOrder[i];
                    if (!IsAssetMonitoredForVolatility(key)) continue;

                    decimal curPrice = GetAssetPrice(data, key);
                    if (curPrice <= 0m) continue;

                    for (int wIdx = 0; wIdx < winList.Length; wIdx++)
                    {
                        if (!winActive[wIdx]) continue;

                        int winMinutes = winList[wIdx];
                        decimal threshold = winThresholds[wIdx];
                        string cooldownKey = key + "_" + winMinutes;

                        if (lastVolatilityAlertTime.ContainsKey(cooldownKey) &&
                            (now - lastVolatilityAlertTime[cooldownKey]).TotalMinutes < cooldownMin)
                        {
                            continue;
                        }

                        decimal maxInWin = curPrice;
                        decimal minInWin = curPrice;

                        lock (priceHistory)
                        {
                            if (priceHistory.ContainsKey(key))
                            {
                                DateTime winStart = now.AddMinutes(-winMinutes);
                                var samples = priceHistory[key];
                                for (int s = 0; s < samples.Count; s++)
                                {
                                    if (samples[s].Timestamp >= winStart && samples[s].Price > 0m)
                                    {
                                        if (samples[s].Price > maxInWin) maxInWin = samples[s].Price;
                                        if (samples[s].Price < minInWin) minInWin = samples[s].Price;
                                    }
                                }
                            }
                        }

                        decimal dropFromHighPct = maxInWin > 0m ? ((curPrice - maxInWin) / maxInWin) * 100m : 0m;
                        decimal pumpFromLowPct = minInWin > 0m ? ((curPrice - minInWin) / minInWin) * 100m : 0m;

                        if (winMinutes >= 1440)
                        {
                            decimal chg24 = GetAsset24hChange(data, key);
                            if (chg24 < dropFromHighPct) dropFromHighPct = chg24;
                            if (chg24 > pumpFromLowPct) pumpFromLowPct = chg24;
                        }

                        string winLabel = FormatWindowLabel(winMinutes);
                        string displayKey = (key == "MXN") ? "USD/MXN" : key;

                        if (config.AlertOnDipBuy && dropFromHighPct <= -threshold)
                        {
                            lastVolatilityAlertTime[cooldownKey] = now;
                            string title = "📉 " + displayKey + " cayó " + dropFromHighPct.ToString("F1", CultureInfo.InvariantCulture) + "% en " + winLabel;
                            string detail = "Precio actual: " + FormatAssetPrice(key, curPrice) + " (cayó desde " + FormatAssetPrice(key, maxInWin) + " en " + winLabel + "). Posible oportunidad de entrada / rebote.";
                            FireTradingAlert("🟢 CAÍDA BRUSCA (" + winLabel.ToUpper() + ") — POSIBLE ENTRADA", title, detail, true, key, "Caída " + dropFromHighPct.ToString("F1", CultureInfo.InvariantCulture) + "% (" + winLabel + ")");
                        }
                        else if (config.AlertOnPumpSell && pumpFromLowPct >= threshold)
                        {
                            lastVolatilityAlertTime[cooldownKey] = now;
                            string title = "🚀 " + displayKey + " subió +" + pumpFromLowPct.ToString("F1", CultureInfo.InvariantCulture) + "% en " + winLabel;
                            string detail = "Precio actual: " + FormatAssetPrice(key, curPrice) + " (subió desde " + FormatAssetPrice(key, minInWin) + " en " + winLabel + "). Posible oportunidad de venta / Take Profit.";
                            FireTradingAlert("🔴 SUBIDA BRUSCA (" + winLabel.ToUpper() + ") — POSIBLE VENTA", title, detail, false, key, "Subida +" + pumpFromLowPct.ToString("F1", CultureInfo.InvariantCulture) + "% (" + winLabel + ")");
                        }
                    }
                }
            }
        }

        public static string FormatWindowLabel(int minutes)
        {
            if (minutes <= 15) return "15 min";
            if (minutes <= 60) return "1 hora";
            if (minutes <= 240) return "4 horas";
            return "24 horas";
        }

        public void FireTradingAlert(string badgeText, string title, string detail, bool isBuyEntry, string assetKey, string typeLabel)
        {
            alertHistory.Insert(0, new AlertHistoryItem
            {
                Time = DateTime.Now.ToString("HH:mm:ss"),
                AssetKey = assetKey,
                TypeLabel = typeLabel,
                Message = title + " — " + detail,
                IsEntrySignal = isBuyEntry
            });
            if (alertHistory.Count > 30)
            {
                alertHistory.RemoveAt(alertHistory.Count - 1);
            }

            AlarmAudioEngine.StartAlarmLoop(config.AlarmSoundStyle ?? "WakeUpSiren");

            if (alarmPopup == null)
            {
                alarmPopup = new AlarmPopupWindow(
                    () => StopActiveAlarm(),
                    () => OpenDashboardToTab("Alarms"));
            }

            alarmPopup.ShowAlert(badgeText, title, detail, isBuyEntry);
            NotifyStateChanged();
        }

        public void StopActiveAlarm()
        {
            AlarmAudioEngine.StopAlarm();
            if (alarmPopup != null)
            {
                alarmPopup.HideAlert();
            }
            NotifyStateChanged();
        }
        #endregion

        #region Minimal System Tray & Dashboard Launcher
        private void InitializeTray()
        {
            trayMenu = new System.Windows.Forms.ContextMenuStrip();
            trayMenu.ShowImageMargin = false;
            trayMenu.BackColor = System.Drawing.Color.FromArgb(18, 24, 36);
            trayMenu.ForeColor = System.Drawing.Color.FromArgb(241, 245, 249);
            trayMenu.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Regular);

            // 0. Botón de emergencia para apagar alarma si está sonando
            silenceAlarmMenuItem = new ToolStripMenuItem("🔕  APAGAR ALARMA SONANDO [Ctrl+Alt+S]", null, (s, e) => StopActiveAlarm());
            silenceAlarmMenuItem.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold);
            silenceAlarmMenuItem.ForeColor = System.Drawing.Color.FromArgb(248, 113, 113);
            silenceAlarmMenuItem.Visible = false;
            trayMenu.Items.Add(silenceAlarmMenuItem);

            // 1. Abrir Dashboard (Destacado en negrita)
            openDashboardMenuItem = new ToolStripMenuItem("⚙️  Abrir Dashboard (Panel de Control)", null, (s, e) => OpenDashboard());
            openDashboardMenuItem.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold);
            trayMenu.Items.Add(openDashboardMenuItem);

            // 1b. Ir directo a Alarmas de Trading
            trayMenu.Items.Add(new ToolStripMenuItem("🔔  Configurar Alarmas y Oportunidades", null, (s, e) => OpenDashboardToTab("Alarms")));

            trayMenu.Items.Add(new ToolStripSeparator());

            // 2. Bloquear / Desbloquear rápido
            lockMenuItem = new ToolStripMenuItem("🔓  Mover Overlay [Ctrl+Alt+M]", null, (s, e) => ToggleLockMode());
            trayMenu.Items.Add(lockMenuItem);

            // 3. Modo Dormir rápido
            sleepMenuItem = new ToolStripMenuItem("🌙  Modo Dormir [Ctrl+Alt+D]", null, (s, e) => ToggleSleepMode());
            trayMenu.Items.Add(sleepMenuItem);

            // 4. Mostrar / Ocultar Overlay rápido
            hideOverlayMenuItem = new ToolStripMenuItem("👁️  Ocultar Overlay [Ctrl+Alt+H]", null, (s, e) => ToggleOverlayVisibility());
            trayMenu.Items.Add(hideOverlayMenuItem);

            // 5. Actualizar Ahora
            trayMenu.Items.Add(new ToolStripMenuItem("🔄  Actualizar Cotizaciones", null, (s, e) => TriggerDataFetch()));

            trayMenu.Items.Add(new ToolStripSeparator());

            // 6. Salir
            var exitItem = new ToolStripMenuItem("❌  Salir", null, (s, e) =>
            {
                StopActiveAlarm();
                SaveConfig();
                if (dashboardWindow != null)
                {
                    dashboardWindow.Close();
                }
                if (alarmPopup != null)
                {
                    alarmPopup.Close();
                }
                System.Windows.Application.Current.Shutdown();
            });
            trayMenu.Items.Add(exitItem);

            UpdateTrayMenuChecks();

            trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                ContextMenuStrip = trayMenu,
                Text = "Money Overlay — Doble clic para abrir el Dashboard",
                Visible = true
            };

            // Doble clic en el icono de la bandeja abre el Dashboard
            trayIcon.DoubleClick += (s, e) => OpenDashboard();
        }

        public void OpenDashboard()
        {
            OpenDashboardToTab(null);
        }

        public void OpenDashboardToTab(string tabKey)
        {
            if (dashboardWindow == null || !dashboardWindow.IsLoaded)
            {
                dashboardWindow = new DashboardWindow(this);
                dashboardWindow.Closed += (s, e) => { dashboardWindow = null; };
                if (!string.IsNullOrEmpty(tabKey))
                {
                    dashboardWindow.NavigateToTab(tabKey);
                }
                dashboardWindow.Show();
                dashboardWindow.Activate();
            }
            else
            {
                if (dashboardWindow.WindowState == WindowState.Minimized)
                {
                    dashboardWindow.WindowState = WindowState.Normal;
                }
                if (!string.IsNullOrEmpty(tabKey))
                {
                    dashboardWindow.NavigateToTab(tabKey);
                }
                dashboardWindow.Show();
                dashboardWindow.Activate();
                dashboardWindow.Focus();
            }
        }

        private void UpdateTrayMenuChecks()
        {
            if (silenceAlarmMenuItem != null)
            {
                silenceAlarmMenuItem.Visible = AlarmAudioEngine.IsRinging;
            }
            if (lockMenuItem != null)
            {
                lockMenuItem.Text = isLocked
                    ? "🔓  Mover Overlay [Ctrl+Alt+M]"
                    : "🔒  Fijar Overlay (Click-Through) [Ctrl+Alt+M]";
            }
            if (sleepMenuItem != null)
            {
                sleepMenuItem.Checked = isSleepMode;
            }
            if (hideOverlayMenuItem != null)
            {
                string hkLabel = !string.IsNullOrEmpty(config.HideHotkeyDisplay) ? config.HideHotkeyDisplay : "Ctrl + Alt + H";
                hideOverlayMenuItem.Text = isOverlayHidden
                    ? "👁️  Mostrar Overlay [" + hkLabel + "]"
                    : "🙈  Ocultar Overlay [" + hkLabel + "]";
            }
        }

        private System.Drawing.Icon CreateTrayIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillEllipse(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(16, 185, 129)), 2, 2, 28, 28);
                    using (var font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold))
                    {
                        g.DrawString("$", font, System.Drawing.Brushes.White, new PointF(6, 1));
                    }
                }
                return System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }
        #endregion

        #region Settings Actions Used by Dashboard
        public void SetLayoutMode(string mode)
        {
            config.LayoutMode = mode;
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
            NotifyStateChanged();
        }

        public void SetTheme(string theme)
        {
            config.Theme = theme;
            ApplyTheme();
            SaveConfig();
            NotifyStateChanged();
        }

        public bool ToggleAssetVisibility(string assetKey)
        {
            int visibleCount = GetVisibleAssetCount();
            bool currentlyEnabled = IsAssetEnabled(assetKey);

            if (currentlyEnabled && visibleCount <= 1)
            {
                System.Windows.Forms.MessageBox.Show(
                    "Debes mantener al menos un activo visible en el overlay.",
                    "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            bool newState = !currentlyEnabled;
            SetAssetEnabled(assetKey, newState);

            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
            NotifyStateChanged();

            if (newState)
            {
                TriggerDataFetch();
            }
            return true;
        }

        public void SetPositionPreset(string preset)
        {
            config.PositionPreset = preset;
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            NotifyStateChanged();
        }

        public void RepositionWindow()
        {
            if (isSleepMode)
            {
                CenterSleepWindow();
                return;
            }

            this.UpdateLayout();

            double areaLeft = SystemParameters.WorkArea.Left;
            double areaTop = SystemParameters.WorkArea.Top;
            double areaWidth = SystemParameters.WorkArea.Width;
            double areaHeight = SystemParameters.WorkArea.Height;

            double winW = this.ActualWidth > 0 ? this.ActualWidth : 330;
            double winH = this.ActualHeight > 0 ? this.ActualHeight : 95;

            double pad = 16;
            string preset = config.PositionPreset;
            if (string.IsNullOrEmpty(preset))
            {
                preset = "TopRight";
                config.PositionPreset = preset;
            }

            switch (preset)
            {
                case "TopLeft":
                    this.Left = areaLeft + pad;
                    this.Top = areaTop + pad;
                    break;
                case "TopCenter":
                    this.Left = areaLeft + Math.Max(pad, (areaWidth - winW) / 2);
                    this.Top = areaTop + pad;
                    break;
                case "TopRight":
                    this.Left = areaLeft + Math.Max(pad, areaWidth - winW - pad);
                    this.Top = areaTop + pad;
                    break;
                case "LeftCenter":
                    this.Left = areaLeft + pad;
                    this.Top = areaTop + Math.Max(pad, (areaHeight - winH) / 2);
                    break;
                case "CenterCenter":
                    this.Left = areaLeft + Math.Max(pad, (areaWidth - winW) / 2);
                    this.Top = areaTop + Math.Max(pad, (areaHeight - winH) / 2);
                    break;
                case "RightCenter":
                    this.Left = areaLeft + Math.Max(pad, areaWidth - winW - pad);
                    this.Top = areaTop + Math.Max(pad, (areaHeight - winH) / 2);
                    break;
                case "BottomLeft":
                    this.Left = areaLeft + pad;
                    this.Top = areaTop + Math.Max(pad, areaHeight - winH - pad);
                    break;
                case "BottomCenter":
                    this.Left = areaLeft + Math.Max(pad, (areaWidth - winW) / 2);
                    this.Top = areaTop + Math.Max(pad, areaHeight - winH - pad);
                    break;
                case "BottomRight":
                    this.Left = areaLeft + Math.Max(pad, areaWidth - winW - pad);
                    this.Top = areaTop + Math.Max(pad, areaHeight - winH - pad);
                    break;
                case "Custom":
                default:
                    EnsureVisibleOnScreen();
                    break;
            }

            SaveConfig();
        }

        public void SetInterval(int seconds)
        {
            config.IntervalSeconds = seconds;
            if (fetchTimer != null)
            {
                fetchTimer.Interval = TimeSpan.FromSeconds(seconds);
            }
            SaveConfig();
            NotifyStateChanged();
        }

        public void SetPepeFormat(string mode)
        {
            config.PepeFormat = mode;
            if (lastMarketData != null)
            {
                UpdateUI(lastMarketData, false);
            }
            SaveConfig();
            NotifyStateChanged();
        }

        public void SetOpacity(double op, bool save = true)
        {
            op = Math.Max(0.20, Math.Min(1.0, op));
            config.Opacity = op;
            this.Opacity = op;
            if (save) SaveConfig();
            NotifyStateChanged();
        }

        public bool IsStartWithWindowsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RUN_REGISTRY_KEY, false))
                {
                    if (key != null && key.GetValue(APP_REGISTRY_NAME) != null)
                    {
                        return true;
                    }
                }
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = System.IO.Path.Combine(startupFolder, "MoneyOverlay.lnk");
                if (File.Exists(shortcutPath))
                {
                    return true;
                }
            }
            catch { }
            return false;
        }

        public void SetStartWithWindows(bool enable, bool save = true)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RUN_REGISTRY_KEY, true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string exePath = System.Windows.Forms.Application.ExecutablePath;
                            key.SetValue(APP_REGISTRY_NAME, "\"" + exePath + "\"");
                        }
                        else
                        {
                            key.DeleteValue(APP_REGISTRY_NAME, false);
                        }
                    }
                }

                if (!enable)
                {
                    string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                    string shortcutPath = System.IO.Path.Combine(startupFolder, "MoneyOverlay.lnk");
                    if (File.Exists(shortcutPath))
                    {
                        File.Delete(shortcutPath);
                    }
                }

                config.StartWithWindows = enable;
                if (save) SaveConfig();
                NotifyStateChanged();
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    "No se pudo cambiar la configuración de inicio automático:\n" + ex.Message,
                    "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void ResetToDefaults()
        {
            bool autoStart = IsStartWithWindowsEnabled();
            config = new OverlayConfig();
            config.StartWithWindows = autoStart;
            if (isSleepMode)
            {
                ToggleSleepMode();
            }
            if (!isLocked)
            {
                ApplyClickThrough(true);
            }
            ApplyScale(config.Scale);
            this.Opacity = config.Opacity;
            SetInterval(config.IntervalSeconds);
            RebuildLayout();
            RepositionWindow();
            TriggerDataFetch();
            SaveConfig();
            NotifyStateChanged();
        }
        #endregion

        #region Config Persistence
        private void LoadConfig()
        {
            try
            {
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    config = jsonSerializer.Deserialize<OverlayConfig>(json) ?? new OverlayConfig();
                    if (!json.Contains("\"ShowNq\""))
                    {
                        config.ShowNq = true;
                    }
                    if (string.IsNullOrEmpty(config.LayoutMode)) config.LayoutMode = "Grid";
                    if (string.IsNullOrEmpty(config.Theme)) config.Theme = "Obsidian";
                    if (config.Scale < 0.4 || config.Scale > 3.0) config.Scale = 1.0;
                    if (config.Opacity < 0.2 || config.Opacity > 1.0) config.Opacity = 0.92;
                    if (config.Alarms == null) config.Alarms = new List<PriceAlarm>();
                    if (string.IsNullOrEmpty(config.AlarmSoundStyle)) config.AlarmSoundStyle = "WakeUpSiren";
                    if (config.VolatilityMonitoredAssets == null || config.VolatilityMonitoredAssets.Count == 0)
                    {
                        config.VolatilityMonitoredAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };
                    }
                    else if (!config.VolatilityMonitoredAssets.Contains("NQ"))
                    {
                        config.VolatilityMonitoredAssets.Add("NQ");
                    }
                    if (config.Threshold15mPercent <= 0m && config.Threshold1hPercent <= 0m && config.Threshold4hPercent <= 0m && config.Threshold24hPercent <= 0m)
                    {
                        config.Scan15mEnabled = true;
                        config.Threshold15mPercent = 5.0m;
                        config.Scan1hEnabled = true;
                        config.Threshold1hPercent = 8.0m;
                        config.Scan4hEnabled = true;
                        config.Threshold4hPercent = 10.0m;
                        config.Scan24hEnabled = true;
                        config.Threshold24hPercent = 15.0m;
                    }
                    else
                    {
                        if (config.Threshold15mPercent <= 0m) config.Threshold15mPercent = 5.0m;
                        if (config.Threshold1hPercent <= 0m) config.Threshold1hPercent = 8.0m;
                        if (config.Threshold4hPercent <= 0m) config.Threshold4hPercent = 10.0m;
                        if (config.Threshold24hPercent <= 0m) config.Threshold24hPercent = 15.0m;
                    }
                    if (config.VolatilityThresholdPercent <= 0m) config.VolatilityThresholdPercent = 10.0m;
                    if (config.VolatilityWindowMinutes <= 0) config.VolatilityWindowMinutes = 60;
                    if (config.VolatilityCooldownMinutes <= 0) config.VolatilityCooldownMinutes = 20;
                    if (config.HoverFadeOpacity <= 0.0)
                    {
                        // Si era un config anterior sin estos campos, inicializar con valores recomendados
                        config.AutoFadeOnMouseHover = true;
                        config.HoverFadeOpacity = 0.08;
                        config.AutoPeekOnEdgeHover = true;
                    }
                    else if (config.HoverFadeOpacity < 0.02 || config.HoverFadeOpacity > 0.45)
                    {
                        config.HoverFadeOpacity = 0.08;
                    }
                    if (config.HideHotkeyVk == 0 || string.IsNullOrEmpty(config.HideHotkeyDisplay))
                    {
                        config.HideHotkeyModifiers = MOD_CONTROL | MOD_ALT;
                        config.HideHotkeyVk = VK_H;
                        config.HideHotkeyDisplay = "Ctrl + Alt + H";
                    }
                    if (string.IsNullOrEmpty(config.PositionPreset))
                    {
                        if (config.Y > 250 && config.Y < 550 && config.X > 1000)
                        {
                            config.PositionPreset = "RightCenter";
                        }
                        else
                        {
                            config.PositionPreset = "TopRight";
                        }
                    }
                    if (GetVisibleAssetCount() == 0)
                    {
                        config.ShowBtc = true;
                        config.ShowPepe = true;
                        config.ShowNdx = true;
                        config.ShowUsdMxn = true;
                    }
                    if (config.StartWithWindows)
                    {
                        SetStartWithWindows(true, false);
                    }
                    else
                    {
                        config.StartWithWindows = IsStartWithWindowsEnabled();
                    }
                    return;
                }
            }
            catch { }
            config = new OverlayConfig();
            config.StartWithWindows = IsStartWithWindowsEnabled();
        }

        public void SaveConfig()
        {
            try
            {
                if (!isSleepMode && !double.IsNaN(this.Left) && !double.IsNaN(this.Top))
                {
                    config.X = this.Left;
                    config.Y = this.Top;
                }
                string json = jsonSerializer.Serialize(config);
                File.WriteAllText(configPath, json);
            }
            catch { }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopActiveAlarm();
            SaveConfig();
            if (hwnd != IntPtr.Zero)
            {
                UnregisterHotKey(hwnd, HOTKEY_ID);
                UnregisterHotKey(hwnd, HOTKEY_SLEEP_ID);
                UnregisterHotKey(hwnd, HOTKEY_HIDE_ID);
                UnregisterHotKey(hwnd, HOTKEY_SILENCE_ID);
            }
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
        }
        #endregion
    }

    // =========================================================================
    // MODERN DASHBOARD / CONTROL CENTER WINDOW
    // =========================================================================
    public class DashboardWindow : Window
    {
        private OverlayWindow overlay;
        private string currentTab = "General";
        private bool isSyncingUI = false;

        // Navigation Sidebar Buttons
        private Dictionary<string, Border> navButtons = new Dictionary<string, Border>();
        private Dictionary<string, UIElement> tabPages = new Dictionary<string, UIElement>();
        private Border contentHost;

        // Top Bar Status Elements
        private TextBlock lastSyncLabel;
        private Border topBarStopAlarmBtn;
        private Border quickLockBtn;
        private TextBlock quickLockText;
        private Border quickSleepBtn;
        private TextBlock quickSleepText;
        private Border quickHideBtn;
        private TextBlock quickHideText;

        // Tab 1: Activos & Cotizaciones
        private Dictionary<string, Border> assetSwitchTracks = new Dictionary<string, Border>();
        private Dictionary<string, Border> assetSwitchThumbs = new Dictionary<string, Border>();
        private Dictionary<string, TextBlock> assetLivePriceLabels = new Dictionary<string, TextBlock>();
        private Dictionary<string, Border> pepeFormatButtons = new Dictionary<string, Border>();

        // Tab 2: Alarmas y Oportunidades de Trading (Multi-Moneda y Multi-Tiempo)
        private List<string> selectedAlarmAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL" };
        private bool alarmDirBelowSelected = true;
        private bool alarmDirAboveSelected = false;
        private Dictionary<string, Border> alarmAssetButtons = new Dictionary<string, Border>();
        private Border alarmDirBelowBtn, alarmDirAboveBtn;
        private TextBlock alarmCurrentPriceHint;
        private System.Windows.Controls.TextBox alarmTargetInput;
        private System.Windows.Controls.TextBox alarmNoteInput;
        private StackPanel alarmsListStack;

        // Controles del Escáner Multi-Moneda y Multi-Tiempo
        private Border swVolScannerTrack, swVolScannerThumb;
        private Border swDipBuyTrack, swDipBuyThumb;
        private Border swPumpSellTrack, swPumpSellThumb;
        private Dictionary<string, Border> volMonitoredAssetButtons = new Dictionary<string, Border>();
        private Border swScan15mTrack, swScan15mThumb;
        private Border swScan1hTrack, swScan1hThumb;
        private Border swScan4hTrack, swScan4hThumb;
        private Border swScan24hTrack, swScan24hThumb;
        private Dictionary<decimal, Border> thresh15mButtons = new Dictionary<decimal, Border>();
        private Dictionary<decimal, Border> thresh1hButtons = new Dictionary<decimal, Border>();
        private Dictionary<decimal, Border> thresh4hButtons = new Dictionary<decimal, Border>();
        private Dictionary<decimal, Border> thresh24hButtons = new Dictionary<decimal, Border>();

        // Monitoreo en Vivo de Precios Gatillo del Radar
        private int selectedRadarInspectWindow = 15; // 15, 60, 240, 1440
        private Dictionary<int, Border> radarInspectWindowButtons = new Dictionary<int, Border>();
        private StackPanel liveTriggersContainerStack;

        private Dictionary<string, Border> soundStyleButtons = new Dictionary<string, Border>();
        private StackPanel alertHistoryStack;

        // Tab 3: Apariencia & Diseño
        private Dictionary<string, Border> layoutCardButtons = new Dictionary<string, Border>();
        private Dictionary<string, Border> themeCardButtons = new Dictionary<string, Border>();
        private Slider scaleSlider;
        private TextBlock scaleValueLabel;
        private Slider opacitySlider;
        private TextBlock opacityValueLabel;
        private Border swMinimalistTrack, swMinimalistThumb;
        private Border swIconsTrack, swIconsThumb;
        private Border swBadgesTrack, swBadgesThumb;
        private Border swHeaderTrack, swHeaderThumb;
        private Border swFlashTrack, swFlashThumb;

        // Tab 4: Posición en Pantalla
        private Dictionary<string, Border> posGridCells = new Dictionary<string, Border>();
        private TextBlock currentPosSummaryText;

        // Tab 5: Sistema & Inicio + Modo Anti-Estorbo (Opción 3 y 4)
        private Border swAutoStartTrack, swAutoStartThumb;
        private Dictionary<int, Border> intervalButtons = new Dictionary<int, Border>();
        private Border swAutoFadeHoverTrack, swAutoFadeHoverThumb;
        private Dictionary<double, Border> hoverFadeOpacityButtons = new Dictionary<double, Border>();
        private Border swAutoPeekEdgeTrack, swAutoPeekEdgeThumb;
        private Border recordHideKeyBtn;
        private TextBlock recordHideKeyBtnText;
        private TextBlock currentHideKeyBadgeText;
        private TextBlock tableHideHotkeyBadgeText;
        private bool isRecordingHideKey = false;

        public DashboardWindow(OverlayWindow overlayWindow)
        {
            this.overlay = overlayWindow;

            this.Title = "Money Overlay — Dashboard";
            this.Width = Math.Min(1180, SystemParameters.WorkArea.Width * 0.92);
            this.Height = Math.Min(840, SystemParameters.WorkArea.Height * 0.92);
            this.MinWidth = 980;
            this.MinHeight = 700;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = System.Windows.Media.Brushes.Transparent;
            this.ResizeMode = ResizeMode.CanResizeWithGrip;

            BuildDashboardUI();

            this.PreviewKeyDown += OnDashboardPreviewKeyDown;

            overlay.OverlayStateChanged += OnOverlayStateChanged;
            overlay.MarketDataUpdated += OnMarketDataUpdated;

            this.Closed += (s, e) =>
            {
                this.PreviewKeyDown -= OnDashboardPreviewKeyDown;
                overlay.OverlayStateChanged -= OnOverlayStateChanged;
                overlay.MarketDataUpdated -= OnMarketDataUpdated;
            };

            SyncUIFromConfig();
            UpdateLivePrices(overlay.LastMarketData);
        }

        public void NavigateToTab(string tabKey)
        {
            SwitchTab(tabKey);
        }

        private void OnOverlayStateChanged()
        {
            Dispatcher.BeginInvoke(new Action(SyncUIFromConfig));
        }

        private void OnMarketDataUpdated(MarketData data)
        {
            Dispatcher.BeginInvoke(new Action(() => UpdateLivePrices(data)));
        }

        private void ToggleMaximize()
        {
            this.WindowState = (this.WindowState == WindowState.Maximized)
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void BuildDashboardUI()
        {
            var rootBorder = new Border
            {
                CornerRadius = new CornerRadius(18),
                Background = BrushFromHex("#0B0F17"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(14),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 28,
                    ShadowDepth = 6,
                    Opacity = 0.75
                }
            };

            var rootGrid = new System.Windows.Controls.Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(82) }); // Top Bar
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Main Area

            // -----------------------------------------------------------------
            // 1. TOP HEADER BAR (Draggable + Double-click to Maximize)
            // -----------------------------------------------------------------
            var topBar = new Border
            {
                Background = BrushFromHex("#0F1521"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                CornerRadius = new CornerRadius(18, 18, 0, 0),
                Padding = new Thickness(26, 0, 22, 0)
            };
            topBar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    ToggleMaximize();
                }
                else if (e.LeftButton == MouseButtonState.Pressed)
                {
                    this.DragMove();
                }
            };

            var topDock = new DockPanel { LastChildFill = false };

            // Brand Logo + Title
            var brandStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var logoBadge = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(12),
                Background = BrushFromHex("#10B981"),
                Margin = new Thickness(0, 0, 14, 0),
                Effect = new DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(16, 185, 129),
                    BlurRadius = 14,
                    ShadowDepth = 0,
                    Opacity = 0.55
                }
            };
            logoBadge.Child = new TextBlock
            {
                Text = "$",
                FontSize = 25,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            brandStack.Children.Add(logoBadge);

            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "Money Overlay",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            lastSyncLabel = new TextBlock
            {
                Text = "Centro de Control • En tiempo real",
                FontSize = 13,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 2, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            titleStack.Children.Add(lastSyncLabel);
            brandStack.Children.Add(titleStack);

            DockPanel.SetDock(brandStack, Dock.Left);
            topDock.Children.Add(brandStack);

            // Window Controls + Quick Action Pills on Right
            var rightHeaderStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Botón de emergencia para apagar alarma en la barra superior
            topBarStopAlarmBtn = CreateActionPill("🔕 APAGAR ALARMA SONANDO", "#DC2626", "#FFFFFF", () => overlay.StopActiveAlarm());
            topBarStopAlarmBtn.BorderBrush = BrushFromHex("#FCA5A5");
            topBarStopAlarmBtn.Margin = new Thickness(0, 0, 12, 0);
            topBarStopAlarmBtn.Visibility = Visibility.Collapsed;
            rightHeaderStack.Children.Add(topBarStopAlarmBtn);

            // Quick Refresh Button
            var refreshBtn = CreateActionPill("🔄 Actualizar Ahora", "#1E293B", "#F8FAFC", () => overlay.TriggerDataFetch());
            refreshBtn.Margin = new Thickness(0, 0, 12, 0);
            rightHeaderStack.Children.Add(refreshBtn);

            // Minimize Button
            var minBtn = CreateWindowControlButton("—", "#1E293B", () => { this.WindowState = WindowState.Minimized; });
            minBtn.Margin = new Thickness(4, 0, 6, 0);
            rightHeaderStack.Children.Add(minBtn);

            // Maximize / Restore Button
            var maxBtn = CreateWindowControlButton("▢", "#1E293B", () => ToggleMaximize());
            maxBtn.Margin = new Thickness(0, 0, 6, 0);
            rightHeaderStack.Children.Add(maxBtn);

            // Close Button
            var closeBtn = CreateWindowControlButton("✕", "#EF4444", () => { this.Close(); });
            rightHeaderStack.Children.Add(closeBtn);

            DockPanel.SetDock(rightHeaderStack, Dock.Right);
            topDock.Children.Add(rightHeaderStack);

            topBar.Child = topDock;
            System.Windows.Controls.Grid.SetRow(topBar, 0);
            rootGrid.Children.Add(topBar);

            // -----------------------------------------------------------------
            // 2. BODY AREA (Sidebar + Content Area)
            // -----------------------------------------------------------------
            var bodyGrid = new System.Windows.Controls.Grid();
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left Sidebar
            var sidebar = new Border
            {
                Background = BrushFromHex("#0D121C"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(0, 0, 1, 0),
                CornerRadius = new CornerRadius(0, 0, 0, 18),
                Padding = new Thickness(18, 22, 18, 22)
            };

            var sidebarDock = new DockPanel { LastChildFill = false };

            var navStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Vertical };
            navStack.Children.Add(CreateSectionHeader("PANEL DE TRADING Y AJUSTES"));
            navStack.Children.Add(CreateNavButton("General", "📊", "Activos y Monedas"));
            navStack.Children.Add(CreateNavButton("Alarms", "🔔", "Alarmas y Oportunidades"));
            navStack.Children.Add(CreateNavButton("Appearance", "🎨", "Apariencia y Diseño"));
            navStack.Children.Add(CreateNavButton("Position", "📍", "Posición en Pantalla"));
            navStack.Children.Add(CreateNavButton("System", "⚙️", "Sistema y Atajos"));

            navStack.Children.Add(new Border { Height = 20 });
            navStack.Children.Add(CreateSectionHeader("ACCIONES RÁPIDAS"));

            // Quick Toggle: Mover / Fijar
            quickLockBtn = CreateSidebarActionCard("🔓", "Mover Overlay", "#0E7490", out quickLockText, () => overlay.ToggleLockMode());
            navStack.Children.Add(quickLockBtn);

            // Quick Toggle: Modo Dormir
            quickSleepBtn = CreateSidebarActionCard("🌙", "Modo Dormir", "#4F46E5", out quickSleepText, () => overlay.ToggleSleepMode());
            navStack.Children.Add(quickSleepBtn);

            // Quick Toggle: Mostrar / Ocultar
            quickHideBtn = CreateSidebarActionCard("👁️", "Ocultar Overlay", "#334155", out quickHideText, () => overlay.ToggleOverlayVisibility());
            navStack.Children.Add(quickHideBtn);

            DockPanel.SetDock(navStack, Dock.Top);
            sidebarDock.Children.Add(navStack);

            sidebar.Child = sidebarDock;
            System.Windows.Controls.Grid.SetColumn(sidebar, 0);
            bodyGrid.Children.Add(sidebar);

            // Right Content Area
            contentHost = new Border
            {
                Padding = new Thickness(32, 26, 32, 26)
            };

            // Build all 5 tab pages
            tabPages["General"] = BuildAssetsTab();
            tabPages["Alarms"] = BuildAlarmsTab();
            tabPages["Appearance"] = BuildAppearanceTab();
            tabPages["Position"] = BuildPositionTab();
            tabPages["System"] = BuildSystemTab();

            System.Windows.Controls.Grid.SetColumn(contentHost, 1);
            bodyGrid.Children.Add(contentHost);

            System.Windows.Controls.Grid.SetRow(bodyGrid, 1);
            rootGrid.Children.Add(bodyGrid);

            rootBorder.Child = rootGrid;
            this.Content = rootBorder;

            SwitchTab("General");
        }

        // =====================================================================
        // TAB 1: ACTIVOS Y MONEDAS (ASSETS & LIVE QUOTES)
        // =====================================================================
        private UIElement BuildAssetsTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("📊 Activos y Monedas Visibles",
                "Elige qué criptomonedas, índices y divisas quieres mostrar en tu overlay en tiempo real."));

            // Grid of 2 columns for Asset Toggle Cards
            var assetsGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 6, 0, 22) };

            assetsGrid.Children.Add(CreateAssetToggleCard("BTC", "₿", "BTC", "Bitcoin • Cripto", "#FF9F0A"));
            assetsGrid.Children.Add(CreateAssetToggleCard("PEPE", "🐸", "PEPE", "Pepe • Meme", "#00E676"));
            assetsGrid.Children.Add(CreateAssetToggleCard("ETH", "Ξ", "ETH", "Ethereum • Cripto", "#818CF8"));
            assetsGrid.Children.Add(CreateAssetToggleCard("SOL", "◎", "SOL", "Solana • Cripto", "#C084FC"));
            assetsGrid.Children.Add(CreateAssetToggleCard("NDX", "📈", "NDX", "Nasdaq 100 • Índice Tech", "#38BDF8"));
            assetsGrid.Children.Add(CreateAssetToggleCard("NQ", "⚡", "NQ", "Futuros Nasdaq 100 • CME 24/5", "#06B6D4"));
            assetsGrid.Children.Add(CreateAssetToggleCard("SPX", "📊", "SPX", "S&P 500 • Índice EE.UU.", "#FB923C"));
            assetsGrid.Children.Add(CreateAssetToggleCard("MXN", "💵", "USD / MXN", "Dólar a Peso • Divisa", "#34D399"));
            assetsGrid.Children.Add(CreateAssetToggleCard("GOLD", "🥇", "GOLD", "Oro • Materia Prima", "#FACC15"));

            stack.Children.Add(assetsGrid);

            // Formato de visualización de Pepe Card
            var pepeCard = CreateSectionCard("🐸 Formato de Precio para PEPE",
                "Personaliza cómo se muestran los decimales pequeños de PEPE en el widget.");

            var pepeGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 10, 0, 0) };
            pepeGrid.Children.Add(CreatePepeFormatOption("Digits", "Solo Dígitos Activos", "Ej: 427 o 1427 (Más limpio)"));
            pepeGrid.Children.Add(CreatePepeFormatOption("Compact", "Subíndice Compacto", "Ej: $0.0₅427 (Notación cripto)"));
            pepeGrid.Children.Add(CreatePepeFormatOption("Sig4", "4 Dígitos Significativos", "Ej: $0.00000427 (Completo)"));
            pepeGrid.Children.Add(CreatePepeFormatOption("Dec4", "4 Decimales Fijos", "Ej: $0.0000 (Clásico)"));

            ((StackPanel)pepeCard.Child).Children.Add(pepeGrid);
            stack.Children.Add(pepeCard);

            scroll.Content = stack;
            return scroll;
        }

        private UIElement CreateAssetToggleCard(string key, string icon, string name, string subtitle, string hexColor)
        {
            var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hexColor);

            var card = new Border
            {
                Background = BrushFromHex("#131B2E"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 15, 18, 15),
                Margin = new Thickness(6),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var dock = new DockPanel { LastChildFill = true };

            // Icon Circle
            var iconBadge = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(23),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, color.R, color.G, color.B)),
                BorderBrush = new SolidColorBrush(color),
                BorderThickness = new Thickness(1.2),
                Margin = new Thickness(0, 0, 14, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBadge.Child = new TextBlock
            {
                Text = icon,
                FontSize = 20,
                Foreground = new SolidColorBrush(color),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Segoe UI")
            };
            DockPanel.SetDock(iconBadge, Dock.Left);
            dock.Children.Add(iconBadge);

            // Switch on Right
            Border swTrack, swThumb;
            var sw = CreateToggleSwitch(out swTrack, out swThumb);
            assetSwitchTracks[key] = swTrack;
            assetSwitchThumbs[key] = swThumb;
            DockPanel.SetDock(sw, Dock.Right);
            dock.Children.Add(sw);

            // Text Info + Live Price
            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            nameRow.Children.Add(new TextBlock
            {
                Text = name,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            var livePrice = new TextBlock
            {
                Text = "",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(color),
                Margin = new Thickness(10, 1, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            assetLivePriceLabels[key] = livePrice;
            nameRow.Children.Add(livePrice);
            infoStack.Children.Add(nameRow);

            infoStack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12.5,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 3, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            dock.Children.Add(infoStack);
            card.Child = dock;

            card.MouseLeftButtonDown += (s, e) =>
            {
                overlay.ToggleAssetVisibility(key);
            };

            return card;
        }

        private UIElement CreatePepeFormatOption(string modeKey, string title, string desc)
        {
            var card = new Border
            {
                Background = BrushFromHex("#0F1523"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(6),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            stack.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 12.5,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 3, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            card.Child = stack;
            pepeFormatButtons[modeKey] = card;

            card.MouseLeftButtonDown += (s, e) =>
            {
                overlay.SetPepeFormat(modeKey);
            };

            return card;
        }

        // =====================================================================
        // TAB 2: ALARMAS Y OPORTUNIDADES DE TRADING (MULTI-MONEDA Y MULTI-TIEMPO)
        // =====================================================================
        private UIElement BuildAlarmsTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("🔔 Alarmas y Oportunidades de Trading (Multi-Moneda y Multi-Tiempo)",
                "Vigila todas tus monedas y todos los marcos de tiempo (15m, 1h, 4h y 24h) simultáneamente sin limitaciones."));

            string[] keys = new string[] { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };
            string[] labels = new string[] { "₿ BTC", "🐸 PEPE", "Ξ ETH", "◎ SOL", "📈 NDX", "⚡ NQ", "📊 SPX", "💵 USD / MXN", "🥇 GOLD" };

            // -----------------------------------------------------------------
            // CARD 1: DETECTOR AUTOMÁTICO MULTI-TIEMPO Y MULTI-MONEDA SIMULTÁNEO
            // -----------------------------------------------------------------
            var volCard = CreateSectionCard("⚡ Radar Automático de Movimientos Bruscos (Todas las Monedas y Tiempos a la Vez)",
                "Vigila en segundo plano todas las monedas y todas las temporalidades marcadas al mismo tiempo para avisarte de caídas fuertes (Entrada/Rebote) o subidas explosivas (Venta/Take Profit).");
            var volStack = (StackPanel)volCard.Child;

            volStack.Children.Add(CreateSettingToggleRow(
                "Activar Radar Multi-Tiempo y Multi-Moneda",
                "Analiza continuamente las 4 ventanas de tiempo a la vez (precargando 24h de velas de 15m desde Binance al iniciar).",
                out swVolScannerTrack, out swVolScannerThumb,
                () =>
                {
                    overlay.Config.VolatilityScannerEnabled = !overlay.Config.VolatilityScannerEnabled;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            var signalTypesGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 6, 0, 12) };
            signalTypesGrid.Children.Add(CreateSettingToggleRow(
                "🟢 Avisar Caídas Bruscas (Entrada / Dip)",
                "Sonar cuando caiga fuerte en cualquiera de los tiempos activos.",
                out swDipBuyTrack, out swDipBuyThumb,
                () =>
                {
                    overlay.Config.AlertOnDipBuy = !overlay.Config.AlertOnDipBuy;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));
            signalTypesGrid.Children.Add(CreateSettingToggleRow(
                "🔴 Avisar Subidas Bruscas (Venta / Profit)",
                "Sonar cuando suba fuerte en cualquiera de los tiempos activos.",
                out swPumpSellTrack, out swPumpSellThumb,
                () =>
                {
                    overlay.Config.AlertOnPumpSell = !overlay.Config.AlertOnPumpSell;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));
            volStack.Children.Add(signalTypesGrid);

            // Selección Múltiple de Monedas Vigiladas por el Radar
            var monHeaderDock = new DockPanel { Margin = new Thickness(0, 8, 0, 6) };
            monHeaderDock.Children.Add(new TextBlock
            {
                Text = "🪙 Monedas Vigiladas por el Radar (Puedes marcar TODAS a la vez, aunque estén ocultas en el overlay):",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center
            });

            var monQuickBtns = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            var btnAllMon = CreateActionPill("✅ Vigilar Todas", "#1E293B", "#4ADE80", () =>
            {
                overlay.Config.VolatilityMonitoredAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };
                overlay.SaveConfig();
                overlay.TriggerDataFetch();
                SyncUIFromConfig();
            });
            btnAllMon.Padding = new Thickness(10, 5, 10, 5);
            btnAllMon.Margin = new Thickness(0, 0, 6, 0);
            monQuickBtns.Children.Add(btnAllMon);

            var btnCryptoMon = CreateActionPill("⚡ Solo Cripto", "#1E293B", "#38BDF8", () =>
            {
                overlay.Config.VolatilityMonitoredAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL" };
                overlay.SaveConfig();
                overlay.TriggerDataFetch();
                SyncUIFromConfig();
            });
            btnCryptoMon.Padding = new Thickness(10, 5, 10, 5);
            monQuickBtns.Children.Add(btnCryptoMon);

            DockPanel.SetDock(monQuickBtns, Dock.Right);
            monHeaderDock.Children.Add(monQuickBtns);
            volStack.Children.Add(monHeaderDock);

            var volAssetsGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 14) };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                string lbl = labels[i];
                var btn = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.4),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(10, 9, 10, 9),
                    Margin = new Thickness(4),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Child = new TextBlock
                {
                    Text = lbl,
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                };
                volMonitoredAssetButtons[k] = btn;
                btn.MouseLeftButtonDown += (s, e) =>
                {
                    overlay.ToggleAssetVolatilityMonitoring(k);
                };
                volAssetsGrid.Children.Add(btn);
            }
            volStack.Children.Add(volAssetsGrid);

            // Matriz Multi-Tiempo Simultánea (15m, 1h, 4h, 24h activas a la vez)
            volStack.Children.Add(new TextBlock
            {
                Text = "⏱️ Ventanas de Tiempo Activas Simultáneamente (Configura el % de cada temporalidad):",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Margin = new Thickness(0, 4, 0, 8)
            });

            volStack.Children.Add(CreateTimeframeConfigRow(
                "⚡ Ventana de 15 Minutos",
                "Detecta mechazos rápidos y movimientos de scalping.",
                new decimal[] { 2m, 3m, 5m, 8m, 10m },
                thresh15mButtons,
                out swScan15mTrack, out swScan15mThumb,
                () =>
                {
                    overlay.Config.Scan15mEnabled = !overlay.Config.Scan15mEnabled;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                },
                (val) =>
                {
                    overlay.Config.Threshold15mPercent = val;
                    overlay.Config.Scan15mEnabled = true;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            volStack.Children.Add(CreateTimeframeConfigRow(
                "🕐 Ventana de 1 Hora",
                "Detecta impulsos o caídas intradía en corto plazo.",
                new decimal[] { 3m, 5m, 8m, 10m, 15m },
                thresh1hButtons,
                out swScan1hTrack, out swScan1hThumb,
                () =>
                {
                    overlay.Config.Scan1hEnabled = !overlay.Config.Scan1hEnabled;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                },
                (val) =>
                {
                    overlay.Config.Threshold1hPercent = val;
                    overlay.Config.Scan1hEnabled = true;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            volStack.Children.Add(CreateTimeframeConfigRow(
                "🕓 Ventana de 4 Horas",
                "Ideal para trading de varias horas (swing corto).",
                new decimal[] { 5m, 8m, 10m, 15m, 20m },
                thresh4hButtons,
                out swScan4hTrack, out swScan4hThumb,
                () =>
                {
                    overlay.Config.Scan4hEnabled = !overlay.Config.Scan4hEnabled;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                },
                (val) =>
                {
                    overlay.Config.Threshold4hPercent = val;
                    overlay.Config.Scan4hEnabled = true;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            volStack.Children.Add(CreateTimeframeConfigRow(
                "📅 Ventana de 24 Horas",
                "Detecta tendencias fuertes o desplomes de un día a otro.",
                new decimal[] { 8m, 10m, 15m, 20m, 25m },
                thresh24hButtons,
                out swScan24hTrack, out swScan24hThumb,
                () =>
                {
                    overlay.Config.Scan24hEnabled = !overlay.Config.Scan24hEnabled;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                },
                (val) =>
                {
                    overlay.Config.Threshold24hPercent = val;
                    overlay.Config.Scan24hEnabled = true;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            stack.Children.Add(volCard);

            // -----------------------------------------------------------------
            // CARD 1B: MONITOREO EN VIVO: PRECIOS GATILLO DEL RADAR Y DISTANCIA AL OBJETIVO
            // -----------------------------------------------------------------
            var triggersCard = CreateSectionCard("🎯 Monitoreo en Vivo: Precios Gatillo del Radar y Distancia al Objetivo",
                "Muestra en tiempo real a qué precio exacto sonará la alarma para cada moneda y cuánto porcentaje le falta caer o subir según el máximo y mínimo reciente.");
            var triggersStack = (StackPanel)triggersCard.Child;

            // Selector de Ventana de Tiempo a inspeccionar
            var winSelectDock = new DockPanel { Margin = new Thickness(0, 4, 0, 10) };
            winSelectDock.Children.Add(new TextBlock
            {
                Text = "Ver precios gatillo para la temporalidad:",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center
            });

            var winBtnRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            int[] inspectWindows = new int[] { 15, 60, 240, 1440 };
            string[] inspectLabels = new string[] { "⚡ 15 Min", "🕐 1 Hora", "🕓 4 Horas", "📅 24 Horas" };
            for (int i = 0; i < inspectWindows.Length; i++)
            {
                int w = inspectWindows[i];
                string wLbl = inspectLabels[i];
                var wBtn = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 6, 12, 6),
                    Margin = new Thickness(4, 0, 0, 0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                wBtn.Child = new TextBlock
                {
                    Text = wLbl,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White
                };
                radarInspectWindowButtons[w] = wBtn;
                wBtn.MouseLeftButtonDown += (s, e) =>
                {
                    selectedRadarInspectWindow = w;
                    SyncRadarInspectWindowButtons();
                    RebuildLiveTriggersUI();
                };
                winBtnRow.Children.Add(wBtn);
            }
            DockPanel.SetDock(winBtnRow, Dock.Right);
            winSelectDock.Children.Add(winBtnRow);
            triggersStack.Children.Add(winSelectDock);

            liveTriggersContainerStack = new StackPanel();
            triggersStack.Children.Add(liveTriggersContainerStack);

            stack.Children.Add(triggersCard);

            // -----------------------------------------------------------------
            // CARD 2: CREAR ALARMAS DE PRECIO OBJETIVO (MULTI-MONEDA Y MULTI-DIRECCIÓN)
            // -----------------------------------------------------------------
            var createCard = CreateSectionCard("🎯 Crear Alarmas de Precio Objetivo (Individuales o Masivas Multi-Moneda)",
                "Puedes seleccionar una, varias o TODAS las monedas a la vez para crear alarmas por porcentaje de un solo clic, o escribir un precio fijo exacto.");
            var createStack = (StackPanel)createCard.Child;

            // Paso 1: Elegir Moneda(s) con Multi-Selección
            var step1Dock = new DockPanel { Margin = new Thickness(0, 8, 0, 6) };
            step1Dock.Children.Add(new TextBlock
            {
                Text = "1. Selecciona una o varias monedas (Clic para marcar/desmarcar varias a la vez):",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center
            });

            var selQuickRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            var selAllBtn = CreateActionPill("✅ Todas", "#1E293B", "#4ADE80", () =>
            {
                selectedAlarmAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL", "NDX", "NQ", "SPX", "MXN", "GOLD" };
                RefreshAlarmBuilderSelection();
            });
            selAllBtn.Padding = new Thickness(10, 5, 10, 5);
            selAllBtn.Margin = new Thickness(0, 0, 6, 0);
            selQuickRow.Children.Add(selAllBtn);

            var selCryptoBtn = CreateActionPill("⚡ Solo Cripto", "#1E293B", "#38BDF8", () =>
            {
                selectedAlarmAssets = new List<string> { "BTC", "PEPE", "ETH", "SOL" };
                RefreshAlarmBuilderSelection();
            });
            selCryptoBtn.Padding = new Thickness(10, 5, 10, 5);
            selQuickRow.Children.Add(selCryptoBtn);

            DockPanel.SetDock(selQuickRow, Dock.Right);
            step1Dock.Children.Add(selQuickRow);
            createStack.Children.Add(step1Dock);

            var assetSelGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                string label = labels[i];
                var btn = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.4),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(10, 10, 10, 10),
                    Margin = new Thickness(4),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btn.Child = new TextBlock
                {
                    Text = label,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                };
                alarmAssetButtons[k] = btn;
                btn.MouseLeftButtonDown += (s, e) =>
                {
                    if (selectedAlarmAssets.Contains(k))
                    {
                        if (selectedAlarmAssets.Count > 1)
                        {
                            selectedAlarmAssets.Remove(k);
                        }
                    }
                    else
                    {
                        selectedAlarmAssets.Add(k);
                    }
                    RefreshAlarmBuilderSelection();
                };
                assetSelGrid.Children.Add(btn);
            }
            createStack.Children.Add(assetSelGrid);

            alarmCurrentPriceHint = new TextBlock
            {
                Text = "Cotizaciones en vivo cargando...",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 2, 0, 12)
            };
            createStack.Children.Add(alarmCurrentPriceHint);

            // Paso 2: Tipo de Oportunidad (Se pueden marcar una o AMBAS direcciones a la vez)
            createStack.Children.Add(new TextBlock
            {
                Text = "2. Tipo de Oportunidad (Puedes marcar Entrada, Venta o AMBAS a la vez):",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            var dirGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 12) };

            alarmDirBelowBtn = new Border
            {
                Background = BrushFromHex("#0F1523"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(4),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            var belowStack = new StackPanel();
            belowStack.Children.Add(new TextBlock
            {
                Text = "🟢 Oportunidad de Entrada (Compra <=)",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#4ADE80")
            });
            belowStack.Children.Add(new TextBlock
            {
                Text = "Sonar cuando el precio BAJE al objetivo",
                FontSize = 12,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 2, 0, 0)
            });
            alarmDirBelowBtn.Child = belowStack;
            alarmDirBelowBtn.MouseLeftButtonDown += (s, e) =>
            {
                alarmDirBelowSelected = !alarmDirBelowSelected;
                if (!alarmDirBelowSelected && !alarmDirAboveSelected) alarmDirAboveSelected = true;
                RefreshAlarmBuilderSelection();
            };
            dirGrid.Children.Add(alarmDirBelowBtn);

            alarmDirAboveBtn = new Border
            {
                Background = BrushFromHex("#0F1523"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(4),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            var aboveStack = new StackPanel();
            aboveStack.Children.Add(new TextBlock
            {
                Text = "🔴 Oportunidad de Venta (Salida >=)",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#F87171")
            });
            aboveStack.Children.Add(new TextBlock
            {
                Text = "Sonar cuando el precio SUBA al objetivo",
                FontSize = 12,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 2, 0, 0)
            });
            alarmDirAboveBtn.Child = aboveStack;
            alarmDirAboveBtn.MouseLeftButtonDown += (s, e) =>
            {
                alarmDirAboveSelected = !alarmDirAboveSelected;
                if (!alarmDirAboveSelected && !alarmDirBelowSelected) alarmDirBelowSelected = true;
                RefreshAlarmBuilderSelection();
            };
            dirGrid.Children.Add(alarmDirAboveBtn);
            createStack.Children.Add(dirGrid);

            // Paso 3: Creación Rápida por Porcentaje para TODAS las monedas seleccionadas o Precio Manual
            createStack.Children.Add(new TextBlock
            {
                Text = "3A. Creación Rápida por Porcentaje (Aplica a TODAS las monedas marcadas arriba de un solo clic):",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            var quickPctGrid = new UniformGrid { Columns = 6, Margin = new Thickness(0, 0, 0, 12) };
            decimal[] pctOffsets = new decimal[] { -10m, -5m, -3m, 3m, 5m, 10m };
            for (int i = 0; i < pctOffsets.Length; i++)
            {
                decimal pct = pctOffsets[i];
                string pctLabel = (pct > 0 ? "+" : "") + pct.ToString("0") + "%";
                string fgHex = pct < 0 ? "#4ADE80" : "#F87171";
                var pctBtn = CreateActionPill("➕ " + pctLabel + " (" + (pct < 0 ? "Entrada" : "Venta") + ")", "#131B2E", fgHex, () => ApplyQuickPercentOffset(pct));
                pctBtn.Margin = new Thickness(3);
                pctBtn.Padding = new Thickness(6, 9, 6, 9);
                ((TextBlock)pctBtn.Child).HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
                quickPctGrid.Children.Add(pctBtn);
            }
            createStack.Children.Add(quickPctGrid);

            createStack.Children.Add(new TextBlock
            {
                Text = "3B. O escribe un Precio Objetivo Exacto (ej: 68500 para BTC o 420 para PEPE) + Nota opcional:",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#CBD5E1"),
                Margin = new Thickness(0, 2, 0, 6)
            });

            var inputGrid = new System.Windows.Controls.Grid { Margin = new Thickness(0, 2, 0, 4) };
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            alarmTargetInput = new System.Windows.Controls.TextBox
            {
                Background = BrushFromHex("#0B0F17"),
                Foreground = System.Windows.Media.Brushes.White,
                CaretBrush = System.Windows.Media.Brushes.White,
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1.2),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            System.Windows.Controls.Grid.SetColumn(alarmTargetInput, 0);
            inputGrid.Children.Add(alarmTargetInput);

            alarmNoteInput = new System.Windows.Controls.TextBox
            {
                Background = BrushFromHex("#0B0F17"),
                Foreground = BrushFromHex("#E2E8F0"),
                CaretBrush = System.Windows.Media.Brushes.White,
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1.2),
                FontSize = 14,
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                Text = ""
            };
            System.Windows.Controls.Grid.SetColumn(alarmNoteInput, 1);
            inputGrid.Children.Add(alarmNoteInput);

            var addAlarmBtn = CreateActionPill("➕ Agregar Alarma Exacta", "#10B981", "#FFFFFF", () => AddNewAlarmFromInputs());
            addAlarmBtn.Padding = new Thickness(20, 12, 20, 12);
            addAlarmBtn.BorderBrush = BrushFromHex("#34D399");
            System.Windows.Controls.Grid.SetColumn(addAlarmBtn, 2);
            inputGrid.Children.Add(addAlarmBtn);

            createStack.Children.Add(inputGrid);

            // Encabezado de Lista de Alarmas Configuradas + Botón Limpiar Disparadas
            var listHeaderDock = new DockPanel { Margin = new Thickness(0, 12, 0, 8) };
            listHeaderDock.Children.Add(new TextBlock
            {
                Text = "📋 Tus Alarmas de Precio Configuradas:",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            });

            var clearAlarmsBtn = CreateActionPill("🗑 Borrar Todas las Alarmas", "#1E293B", "#F87171", () =>
            {
                if (overlay.Config.Alarms != null && overlay.Config.Alarms.Count > 0)
                {
                    overlay.Config.Alarms.Clear();
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }
            });
            clearAlarmsBtn.Padding = new Thickness(10, 5, 10, 5);
            DockPanel.SetDock(clearAlarmsBtn, Dock.Right);
            listHeaderDock.Children.Add(clearAlarmsBtn);
            createStack.Children.Add(listHeaderDock);

            alarmsListStack = new StackPanel();
            createStack.Children.Add(alarmsListStack);

            stack.Children.Add(createCard);

            // -----------------------------------------------------------------
            // CARD 3: SONIDO DESPERTADOR Y HISTORIAL RECIENTE
            // -----------------------------------------------------------------
            var soundCard = CreateSectionCard("🔊 Sonido de Alarma Despertador y Prueba",
                "El sonido se repite en bucle continuo hasta que presiones 'Apagar Alarma' en la ventana emergente o uses el atajo Ctrl + Alt + S.");
            var soundStack = (StackPanel)soundCard.Child;

            var soundGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 8, 0, 12) };
            soundGrid.Children.Add(CreateSelectableCard("WakeUpSiren", "🚨 Sirena Despertador", "Doble tono intenso para despertarte", soundStyleButtons, () =>
            {
                overlay.Config.AlarmSoundStyle = "WakeUpSiren";
                overlay.SaveConfig();
                SyncUIFromConfig();
            }));
            soundGrid.Children.Add(CreateSelectableCard("FastPulse", "🔔 Pulso Trading Rápido", "Pitidos rápidos de alerta aguda", soundStyleButtons, () =>
            {
                overlay.Config.AlarmSoundStyle = "FastPulse";
                overlay.SaveConfig();
                SyncUIFromConfig();
            }));
            soundGrid.Children.Add(CreateSelectableCard("SoftBeep", "🎵 Radar Suave", "Tono armónico para cuando estás frente al PC", soundStyleButtons, () =>
            {
                overlay.Config.AlarmSoundStyle = "SoftBeep";
                overlay.SaveConfig();
                SyncUIFromConfig();
            }));
            soundStack.Children.Add(soundGrid);

            var testRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 14) };
            var testPopupBtn = CreateActionPill("🔊 Probar Alarma + Ventana Emergente", "#0E7490", "#FFFFFF", () =>
            {
                string sampleCoin = (selectedAlarmAssets.Count > 0) ? selectedAlarmAssets[0] : "BTC";
                overlay.FireTradingAlert(
                    "🟢 PRUEBA DE ALARMA DE TRADING",
                    "Simulación de Oportunidad en " + sampleCoin,
                    "Así sonará y se apilarán las oportunidades cuando tus monedas se muevan en 15m, 1h, 4h o 24h.",
                    true,
                    sampleCoin,
                    "Prueba Manual");
            });
            testPopupBtn.Margin = new Thickness(0, 0, 12, 0);
            testRow.Children.Add(testPopupBtn);

            var stopTestBtn = CreateActionPill("🔕 Apagar Alarma [Ctrl + Alt + S]", "#DC2626", "#FFFFFF", () => overlay.StopActiveAlarm());
            testRow.Children.Add(stopTestBtn);
            soundStack.Children.Add(testRow);

            soundStack.Children.Add(new TextBlock
            {
                Text = "🕒 Últimas Alertas Disparadas:",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                Margin = new Thickness(0, 6, 0, 6)
            });

            alertHistoryStack = new StackPanel();
            soundStack.Children.Add(alertHistoryStack);

            stack.Children.Add(soundCard);

            scroll.Content = stack;
            return scroll;
        }

        private UIElement CreateTimeframeConfigRow(string title, string subtitle, decimal[] pctOptions,
            Dictionary<decimal, Border> btnMap, out Border swTrack, out Border swThumb, Action onToggle, Action<decimal> onSelectPct)
        {
            var rowBorder = new Border
            {
                Background = BrushFromHex("#0D1320"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var dock = new DockPanel { LastChildFill = true };

            // Switch a la derecha
            var sw = CreateToggleSwitch(out swTrack, out swThumb);
            sw.Cursor = System.Windows.Input.Cursors.Hand;
            sw.Margin = new Thickness(14, 0, 0, 0);
            sw.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onToggle();
            };
            DockPanel.SetDock(sw, Dock.Right);
            dock.Children.Add(sw);

            // Botones de porcentaje a la derecha (antes del switch)
            var pctStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            for (int i = 0; i < pctOptions.Length; i++)
            {
                decimal p = pctOptions[i];
                var pBtn = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(11, 7, 11, 7),
                    Margin = new Thickness(3, 0, 3, 0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                pBtn.Child = new TextBlock
                {
                    Text = "±" + p.ToString("0") + "%",
                    FontSize = 13.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White
                };
                btnMap[p] = pBtn;
                pBtn.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    onSelectPct(p);
                };
                pctStack.Children.Add(pBtn);
            }
            DockPanel.SetDock(pctStack, Dock.Right);
            dock.Children.Add(pctStack);

            // Título y subtítulo a la izquierda
            var leftStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            leftStack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White
            });
            leftStack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 2, 0, 0)
            });
            dock.Children.Add(leftStack);

            rowBorder.Child = dock;
            return rowBorder;
        }

        private void ApplyQuickPercentOffset(decimal pctOffset)
        {
            if (selectedAlarmAssets == null || selectedAlarmAssets.Count == 0) return;

            if (overlay.Config.Alarms == null)
            {
                overlay.Config.Alarms = new List<PriceAlarm>();
            }

            string dir = pctOffset < 0m ? "Below" : "Above";
            string noteText = (alarmNoteInput != null && !string.IsNullOrEmpty(alarmNoteInput.Text.Trim()))
                ? alarmNoteInput.Text.Trim()
                : ((pctOffset > 0 ? "+" : "") + pctOffset.ToString("0") + "% desde precio actual");

            int addedCount = 0;
            for (int i = 0; i < selectedAlarmAssets.Count; i++)
            {
                string assetKey = selectedAlarmAssets[i];
                decimal curPrice = overlay.GetAssetPrice(overlay.LastMarketData, assetKey);
                if (curPrice <= 0m) continue;

                decimal target = curPrice * (1m + (pctOffset / 100m));
                if (assetKey != "PEPE" && assetKey != "SOL" && assetKey != "MXN")
                {
                    target = Math.Round(target, 0);
                }
                else if (assetKey == "SOL" || assetKey == "MXN")
                {
                    target = Math.Round(target, 2);
                }

                var alarm = new PriceAlarm
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    AssetKey = assetKey,
                    Direction = dir,
                    TargetPrice = target,
                    DisplayTarget = overlay.FormatAssetPrice(assetKey, target),
                    Note = noteText,
                    Enabled = true,
                    Triggered = false,
                    CreatedAt = DateTime.Now.ToString("HH:mm")
                };

                overlay.Config.Alarms.Insert(0, alarm);
                addedCount++;
            }

            if (addedCount > 0)
            {
                overlay.SaveConfig();
                overlay.TriggerDataFetch();
                SyncUIFromConfig();
            }
        }

        private void AddNewAlarmFromInputs()
        {
            if (selectedAlarmAssets == null || selectedAlarmAssets.Count == 0) return;

            string primaryAsset = selectedAlarmAssets[0];
            string rawTarget = alarmTargetInput != null ? alarmTargetInput.Text : "";
            decimal parsedPrice;
            string displayTarget;

            if (!overlay.TryParseUserTargetPrice(primaryAsset, rawTarget, out parsedPrice, out displayTarget))
            {
                System.Windows.Forms.MessageBox.Show(
                    "Ingresa un precio objetivo válido mayor a 0 para " + primaryAsset + " (o usa los botones rápidos de % arriba para crear alarmas en múltiples monedas a la vez).\n\nEjemplo para BTC: 68500\nEjemplo para PEPE: 410 o 0.00000410",
                    "Precio Inválido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (overlay.Config.Alarms == null)
            {
                overlay.Config.Alarms = new List<PriceAlarm>();
            }

            List<string> dirs = new List<string>();
            if (alarmDirBelowSelected) dirs.Add("Below");
            if (alarmDirAboveSelected) dirs.Add("Above");
            if (dirs.Count == 0) dirs.Add("Below");

            for (int d = 0; d < dirs.Count; d++)
            {
                var alarm = new PriceAlarm
                {
                    Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                    AssetKey = primaryAsset,
                    Direction = dirs[d],
                    TargetPrice = parsedPrice,
                    DisplayTarget = displayTarget,
                    Note = alarmNoteInput != null ? alarmNoteInput.Text.Trim() : "",
                    Enabled = true,
                    Triggered = false,
                    CreatedAt = DateTime.Now.ToString("HH:mm")
                };
                overlay.Config.Alarms.Insert(0, alarm);
            }

            if (alarmTargetInput != null) alarmTargetInput.Text = "";
            if (alarmNoteInput != null) alarmNoteInput.Text = "";

            overlay.SaveConfig();
            overlay.TriggerDataFetch();
            SyncUIFromConfig();
        }

        private void RefreshAlarmBuilderSelection()
        {
            foreach (var kv in alarmAssetButtons)
            {
                HighlightCard(kv.Value, selectedAlarmAssets.Contains(kv.Key), "#38BDF8");
            }

            if (alarmDirBelowBtn != null)
            {
                HighlightCard(alarmDirBelowBtn, alarmDirBelowSelected, "#10B981");
            }
            if (alarmDirAboveBtn != null)
            {
                HighlightCard(alarmDirAboveBtn, alarmDirAboveSelected, "#EF4444");
            }

            if (alarmCurrentPriceHint != null)
            {
                var parts = new List<string>();
                for (int i = 0; i < selectedAlarmAssets.Count; i++)
                {
                    string k = selectedAlarmAssets[i];
                    decimal cur = overlay.GetAssetPrice(overlay.LastMarketData, k);
                    string name = (k == "MXN") ? "USD/MXN" : k;
                    if (cur > 0m)
                    {
                        parts.Add(name + ": " + overlay.FormatAssetPrice(k, cur));
                    }
                    else
                    {
                        parts.Add(name + ": ...");
                    }
                }
                alarmCurrentPriceHint.Text = "Seleccionadas (" + selectedAlarmAssets.Count + "):  " + string.Join("   |   ", parts.ToArray());
            }
        }

        private void RebuildAlarmsListUI()
        {
            if (alarmsListStack == null) return;
            alarmsListStack.Children.Clear();

            var alarms = overlay.Config.Alarms;
            if (alarms == null || alarms.Count == 0)
            {
                var emptyBorder = new Border
                {
                    Background = BrushFromHex("#0D1320"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(16, 14, 16, 14)
                };
                emptyBorder.Child = new TextBlock
                {
                    Text = "No tienes alarmas de precio activas. Selecciona una moneda arriba, define tu precio de entrada o salida y pulsa '➕ Agregar Alarma'.",
                    FontSize = 13,
                    Foreground = BrushFromHex("#64748B"),
                    TextWrapping = TextWrapping.Wrap
                };
                alarmsListStack.Children.Add(emptyBorder);
                return;
            }

            for (int i = 0; i < alarms.Count; i++)
            {
                PriceAlarm alarm = alarms[i];
                if (alarm == null) continue;

                bool isEntry = (alarm.Direction == "Below");
                string badgeText = isEntry ? "🟢 ENTRADA <=" : "🔴 VENTA >=";
                string badgeBg = isEntry ? "#064E3B" : "#7F1D1D";
                string badgeFg = isEntry ? "#6EE7B7" : "#FCA5A5";

                var row = new Border
                {
                    Background = BrushFromHex(alarm.Enabled ? "#131C2E" : "#0D121D"),
                    BorderBrush = BrushFromHex(alarm.Enabled ? (isEntry ? "#059669" : "#DC2626") : "#1E293B"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var dock = new DockPanel { LastChildFill = true };

                // Controles derechos: Estado + Switch Reactivar/Pausar + Botón Eliminar
                var rightControls = new StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                string statusLabel = alarm.Enabled
                    ? "Vigilando..."
                    : (alarm.Triggered ? ("Disparada " + alarm.LastTriggeredAt) : "Pausada");

                rightControls.Children.Add(new TextBlock
                {
                    Text = statusLabel,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex(alarm.Enabled ? "#38BDF8" : "#94A3B8"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 12, 0)
                });

                Border swTrack, swThumb;
                var sw = CreateToggleSwitch(out swTrack, out swThumb);
                SetSwitchVisual(swTrack, swThumb, alarm.Enabled);
                sw.Cursor = System.Windows.Input.Cursors.Hand;
                sw.Margin = new Thickness(0, 0, 10, 0);
                PriceAlarm capturedAlarm = alarm;
                sw.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    capturedAlarm.Enabled = !capturedAlarm.Enabled;
                    if (capturedAlarm.Enabled) capturedAlarm.Triggered = false;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                };
                rightControls.Children.Add(sw);

                var delBtn = CreateActionPill("🗑", "#1E293B", "#F87171", () =>
                {
                    overlay.Config.Alarms.Remove(capturedAlarm);
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                });
                delBtn.Padding = new Thickness(10, 6, 10, 6);
                rightControls.Children.Add(delBtn);

                DockPanel.SetDock(rightControls, Dock.Right);
                dock.Children.Add(rightControls);

                // Info izquierda: Badge + Activo + Precio Objetivo + Precio Actual + Nota
                var leftStack = new StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };

                var badge = new Border
                {
                    Background = BrushFromHex(badgeBg),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 4, 8, 4),
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                badge.Child = new TextBlock
                {
                    Text = badgeText,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(badgeFg)
                };
                leftStack.Children.Add(badge);

                decimal liveP = overlay.GetAssetPrice(overlay.LastMarketData, alarm.AssetKey);
                string targetText = string.IsNullOrEmpty(alarm.DisplayTarget)
                    ? overlay.FormatAssetPrice(alarm.AssetKey, alarm.TargetPrice)
                    : alarm.DisplayTarget;

                var descStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                descStack.Children.Add(new TextBlock
                {
                    Text = alarm.AssetKey + "  →  " + targetText,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White
                });

                string subInfo = "Actual: " + overlay.FormatAssetPrice(alarm.AssetKey, liveP);
                if (!string.IsNullOrEmpty(alarm.Note))
                {
                    subInfo += "  •  Nota: " + alarm.Note;
                }
                descStack.Children.Add(new TextBlock
                {
                    Text = subInfo,
                    FontSize = 12,
                    Foreground = BrushFromHex("#94A3B8"),
                    Margin = new Thickness(0, 2, 0, 0)
                });

                leftStack.Children.Add(descStack);
                dock.Children.Add(leftStack);

                row.Child = dock;
                alarmsListStack.Children.Add(row);
            }
        }

        private void RebuildAlertHistoryUI()
        {
            if (alertHistoryStack == null) return;
            alertHistoryStack.Children.Clear();

            var hist = overlay.AlertHistory;
            if (hist == null || hist.Count == 0)
            {
                alertHistoryStack.Children.Add(new TextBlock
                {
                    Text = "Aún no se han disparado alertas en esta sesión.",
                    FontSize = 12.5,
                    Foreground = BrushFromHex("#64748B"),
                    Margin = new Thickness(2, 2, 0, 4)
                });
                return;
            }

            int maxShow = Math.Min(8, hist.Count);
            for (int i = 0; i < maxShow; i++)
            {
                var item = hist[i];
                var row = new Border
                {
                    Background = BrushFromHex("#0D1320"),
                    BorderBrush = BrushFromHex(item.IsEntrySignal ? "#065F46" : "#7F1D1D"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                row.Child = new TextBlock
                {
                    Text = "[" + item.Time + "]  " + item.TypeLabel + " — " + item.Message,
                    FontSize = 12.5,
                    Foreground = BrushFromHex("#E2E8F0"),
                    TextWrapping = TextWrapping.Wrap
                };
                alertHistoryStack.Children.Add(row);
            }
        }

        private void SyncRadarInspectWindowButtons()
        {
            foreach (var kv in radarInspectWindowButtons)
            {
                HighlightCard(kv.Value, kv.Key == selectedRadarInspectWindow, "#38BDF8");
            }
        }

        private void RebuildLiveTriggersUI()
        {
            if (liveTriggersContainerStack == null) return;
            liveTriggersContainerStack.Children.Clear();

            var monitored = overlay.Config.VolatilityMonitoredAssets;
            if (monitored == null || monitored.Count == 0)
            {
                liveTriggersContainerStack.Children.Add(new TextBlock
                {
                    Text = "No tienes monedas marcadas en el radar. Pulsa '✅ Vigilar Todas' arriba para ver los precios gatillo en vivo.",
                    FontSize = 13,
                    Foreground = BrushFromHex("#64748B"),
                    Margin = new Thickness(4)
                });
                return;
            }

            int winMin = selectedRadarInspectWindow;
            decimal threshold = 5.0m;
            bool isWinActive = true;
            if (winMin == 15) { threshold = overlay.Config.Threshold15mPercent; isWinActive = overlay.Config.Scan15mEnabled; }
            else if (winMin == 60) { threshold = overlay.Config.Threshold1hPercent; isWinActive = overlay.Config.Scan1hEnabled; }
            else if (winMin == 240) { threshold = overlay.Config.Threshold4hPercent; isWinActive = overlay.Config.Scan4hEnabled; }
            else { threshold = overlay.Config.Threshold24hPercent; isWinActive = overlay.Config.Scan24hEnabled; }

            if (threshold <= 0m) threshold = 5.0m;

            string winName = OverlayWindow.FormatWindowLabel(winMin);

            for (int i = 0; i < monitored.Count; i++)
            {
                string key = monitored[i];
                decimal curPrice, maxInWin, minInWin, buyTrigger, sellTrigger, pctToBuy, pctToSell;
                if (!overlay.GetTimeframeRadarMetrics(key, winMin, threshold, out curPrice, out maxInWin, out minInWin, out buyTrigger, out sellTrigger, out pctToBuy, out pctToSell))
                {
                    continue;
                }

                var rowBorder = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(14, 12, 14, 12),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var rowStack = new StackPanel();

                // Fila 1: Moneda + Precio Actual + Rango (Máx / Mín de la ventana)
                var headerGrid = new DockPanel { LastChildFill = false };

                var leftBadge = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                string displaySymbol = (key == "MXN") ? "USD/MXN" : key;
                leftBadge.Children.Add(new TextBlock
                {
                    Text = displaySymbol,
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    Margin = new Thickness(0, 0, 10, 0)
                });
                leftBadge.Children.Add(new TextBlock
                {
                    Text = overlay.FormatAssetPrice(key, curPrice),
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#38BDF8")
                });
                DockPanel.SetDock(leftBadge, Dock.Left);
                headerGrid.Children.Add(leftBadge);

                var rangeStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                rangeStack.Children.Add(new TextBlock
                {
                    Text = "Rango " + winName + ": ",
                    FontSize = 12,
                    Foreground = BrushFromHex("#64748B")
                });
                rangeStack.Children.Add(new TextBlock
                {
                    Text = "Mín " + overlay.FormatAssetPrice(key, minInWin),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#94A3B8")
                });
                rangeStack.Children.Add(new TextBlock
                {
                    Text = "  ←→  ",
                    FontSize = 12,
                    Foreground = BrushFromHex("#475569")
                });
                rangeStack.Children.Add(new TextBlock
                {
                    Text = "Máx " + overlay.FormatAssetPrice(key, maxInWin),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#94A3B8")
                });

                DockPanel.SetDock(rangeStack, Dock.Right);
                headerGrid.Children.Add(rangeStack);
                rowStack.Children.Add(headerGrid);

                // Fila 2: Dos tarjetas compactas (Gatillo Entrada / Compra y Gatillo Venta / Salida)
                var triggersGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 10, 0, 0) };

                // Tarjeta Gatillo Compra
                bool buyInZone = (curPrice <= buyTrigger);
                var buyCard = new Border
                {
                    Background = BrushFromHex(buyInZone ? "#064E3B" : "#0D1926"),
                    BorderBrush = BrushFromHex(buyInZone ? "#10B981" : "#1E3A5F"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 4, 0)
                };
                var bStack = new DockPanel { LastChildFill = false };
                var bLeft = new StackPanel();
                bLeft.Children.Add(new TextBlock
                {
                    Text = "🟢 Alarma Compra (<= -" + threshold.ToString("0") + "% desde máx):",
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#A7F3D0")
                });
                bLeft.Children.Add(new TextBlock
                {
                    Text = overlay.FormatAssetPrice(key, buyTrigger),
                    FontSize = 14.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#34D399"),
                    Margin = new Thickness(0, 2, 0, 0)
                });
                DockPanel.SetDock(bLeft, Dock.Left);
                bStack.Children.Add(bLeft);

                string buyDistStr = buyInZone
                    ? "🚨 ¡EN ZONA!"
                    : string.Format("Falta {0:F1}%", pctToBuy);
                var buyBadge = new Border
                {
                    Background = BrushFromHex(buyInZone ? "#10B981" : "#064E3B"),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 4, 8, 4),
                    VerticalAlignment = VerticalAlignment.Center
                };
                buyBadge.Child = new TextBlock
                {
                    Text = buyDistStr,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(buyInZone ? "#FFFFFF" : "#6EE7B7")
                };
                DockPanel.SetDock(buyBadge, Dock.Right);
                bStack.Children.Add(buyBadge);
                buyCard.Child = bStack;
                triggersGrid.Children.Add(buyCard);

                // Tarjeta Gatillo Venta
                bool sellInZone = (curPrice >= sellTrigger);
                var sellCard = new Border
                {
                    Background = BrushFromHex(sellInZone ? "#7F1D1D" : "#1F1420"),
                    BorderBrush = BrushFromHex(sellInZone ? "#EF4444" : "#4C1D24"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(4, 0, 0, 0)
                };
                var sStack = new DockPanel { LastChildFill = false };
                var sLeft = new StackPanel();
                sLeft.Children.Add(new TextBlock
                {
                    Text = "🔴 Alarma Venta (>= +" + threshold.ToString("0") + "% desde mín):",
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = BrushFromHex("#FECACA")
                });
                sLeft.Children.Add(new TextBlock
                {
                    Text = overlay.FormatAssetPrice(key, sellTrigger),
                    FontSize = 14.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex("#F87171"),
                    Margin = new Thickness(0, 2, 0, 0)
                });
                DockPanel.SetDock(sLeft, Dock.Left);
                sStack.Children.Add(sLeft);

                string sellDistStr = sellInZone
                    ? "🚨 ¡EN ZONA!"
                    : string.Format("Falta +{0:F1}%", pctToSell);
                var sellBadge = new Border
                {
                    Background = BrushFromHex(sellInZone ? "#EF4444" : "#7F1D1D"),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 4, 8, 4),
                    VerticalAlignment = VerticalAlignment.Center
                };
                sellBadge.Child = new TextBlock
                {
                    Text = sellDistStr,
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = BrushFromHex(sellInZone ? "#FFFFFF" : "#FCA5A5")
                };
                DockPanel.SetDock(sellBadge, Dock.Right);
                sStack.Children.Add(sellBadge);
                sellCard.Child = sStack;
                triggersGrid.Children.Add(sellCard);

                rowStack.Children.Add(triggersGrid);

                rowBorder.Child = rowStack;
                liveTriggersContainerStack.Children.Add(rowBorder);
            }
        }

        // =====================================================================
        // TAB 3: APARIENCIA Y DISEÑO (THEME, SLIDERS, DENSITY)
        // =====================================================================
        private UIElement BuildAppearanceTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("🎨 Apariencia y Diseño",
                "Ajusta el tema visual, el tamaño, la opacidad y el nivel de detalle del overlay."));

            // 1. Tema Visual
            var themeCard = CreateSectionCard("🎭 Tema Visual",
                "Cambia el acabado del fondo y los bordes del overlay.");
            var themeGrid = new UniformGrid { Columns = 5, Margin = new Thickness(0, 10, 0, 0) };
            themeGrid.Children.Add(CreateSelectableCard("Obsidian", "🌑 Obsidiana", "Cristal oscuro", themeCardButtons, () => overlay.SetTheme("Obsidian")));
            themeGrid.Children.Add(CreateSelectableCard("OLED", "⬛ OLED Puro", "Negro 100%", themeCardButtons, () => overlay.SetTheme("OLED")));
            themeGrid.Children.Add(CreateSelectableCard("Cyber", "💠 Cyber Cian", "Borde neón azul", themeCardButtons, () => overlay.SetTheme("Cyber")));
            themeGrid.Children.Add(CreateSelectableCard("Emerald", "🌿 Esmeralda", "Terminal verde", themeCardButtons, () => overlay.SetTheme("Emerald")));
            themeGrid.Children.Add(CreateSelectableCard("Ghost", "👻 Fantasma", "Sin marco exterior", themeCardButtons, () => overlay.SetTheme("Ghost")));
            ((StackPanel)themeCard.Child).Children.Add(themeGrid);
            stack.Children.Add(themeCard);

            // 2. Tamaño / Escala & Opacidad Sliders
            var slidersCard = CreateSectionCard("🔍 Escala y Transparencia",
                "Desliza para ajustar el tamaño y la opacidad en tiempo real.");
            var slidersPanel = (StackPanel)slidersCard.Child;

            // Scale Slider Row
            var scaleHeader = new DockPanel { Margin = new Thickness(0, 8, 0, 6) };
            scaleHeader.Children.Add(new TextBlock
            {
                Text = "Tamaño del Overlay (Escala)",
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#E2E8F0")
            });
            scaleValueLabel = new TextBlock
            {
                Text = "100%",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#10B981"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            };
            DockPanel.SetDock(scaleValueLabel, Dock.Right);
            scaleHeader.Children.Add(scaleValueLabel);
            slidersPanel.Children.Add(scaleHeader);

            scaleSlider = new Slider
            {
                Minimum = 60,
                Maximum = 250,
                Value = 100,
                TickFrequency = 5,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 0, 0, 16),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            scaleSlider.ValueChanged += (s, e) =>
            {
                if (isSyncingUI) return;
                double sc = Math.Round(scaleSlider.Value / 100.0, 2);
                scaleValueLabel.Text = (int)scaleSlider.Value + "%";
                overlay.SetScale(sc, true);
            };
            slidersPanel.Children.Add(scaleSlider);

            // Opacity Slider Row
            var opHeader = new DockPanel { Margin = new Thickness(0, 6, 0, 6) };
            opHeader.Children.Add(new TextBlock
            {
                Text = "Opacidad del Fondo y Texto",
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#E2E8F0")
            });
            opacityValueLabel = new TextBlock
            {
                Text = "92%",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            };
            DockPanel.SetDock(opacityValueLabel, Dock.Right);
            opHeader.Children.Add(opacityValueLabel);
            slidersPanel.Children.Add(opHeader);

            opacitySlider = new Slider
            {
                Minimum = 25,
                Maximum = 100,
                Value = 92,
                TickFrequency = 5,
                IsSnapToTickEnabled = true,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            opacitySlider.ValueChanged += (s, e) =>
            {
                if (isSyncingUI) return;
                double op = Math.Round(opacitySlider.Value / 100.0, 2);
                opacityValueLabel.Text = (int)opacitySlider.Value + "%";
                overlay.SetOpacity(op, true);
            };
            slidersPanel.Children.Add(opacitySlider);
            stack.Children.Add(slidersCard);

            // 3. Opciones de Densidad y Detalles Visuales
            var detailsCard = CreateSectionCard("✨ Nivel de Detalle y Efectos",
                "Oculta o muestra elementos individuales para lograr un aspecto minimalista o completo.");
            var detailsStack = (StackPanel)detailsCard.Child;

            detailsStack.Children.Add(CreateSettingToggleRow(
                "✨ Modo Ultra Minimalista (Con % compacto arriba a la derecha)",
                "Mantiene el tamaño súper pequeño mostrando el nombre, el precio y el % de subida/bajada con letra chica en la esquina superior derecha.",
                out swMinimalistTrack, out swMinimalistThumb,
                () => overlay.ToggleMinimalistMode()));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "🟢 Mostrar Iconos de Monedas",
                "Muestra el círculo con el símbolo temático a la izquierda de cada activo (en modo normal).",
                out swIconsTrack, out swIconsThumb,
                () =>
                {
                    overlay.Config.ShowIcons = !overlay.Config.ShowIcons;
                    overlay.RefreshAppearance();
                }));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "📈 Mostrar Variación 24h (%)",
                "Muestra el porcentaje de subida/bajada (como etiqueta completa en modo normal o en la esquina superior derecha en modo minimalista).",
                out swBadgesTrack, out swBadgesThumb,
                () =>
                {
                    overlay.Config.ShowChangeBadges = !overlay.Config.ShowChangeBadges;
                    overlay.RefreshAppearance();
                }));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "🏷️ Mostrar Encabezado 'MONEY OVERLAY'",
                "Muestra la micro-barra superior con el indicador de estado verde.",
                out swHeaderTrack, out swHeaderThumb,
                () =>
                {
                    overlay.Config.ShowHeader = !overlay.Config.ShowHeader;
                    overlay.RefreshAppearance();
                }));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "⚡ Destello de Color al Cambiar Precio",
                "Ilumina brevemente el precio en verde o rojo cuando sube o baja una cotización.",
                out swFlashTrack, out swFlashThumb,
                () =>
                {
                    overlay.Config.FlashOnUpdate = !overlay.Config.FlashOnUpdate;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            stack.Children.Add(detailsCard);

            scroll.Content = stack;
            return scroll;
        }

        // =====================================================================
        // TAB 4: DISPOSICIÓN Y POSICIÓN EN PANTALLA (LAYOUT + 3x3 MONITOR MAP)
        // =====================================================================
        private UIElement BuildPositionTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("📍 Disposición y Posición en Pantalla",
                "Elige primero la orientación del widget (Cuadrícula, Vertical u Horizontal) y justo debajo haz clic en la zona del monitor donde quieres anclarlo."));

            // 1. Disposición del Widget (Movido aquí arriba del mapa interactivo)
            var layoutCard = CreateSectionCard("📐 Disposición del Widget",
                "Elige cómo se organizan las tarjetas de tus activos en la pantalla.");
            var layoutGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 10, 0, 0) };
            layoutGrid.Children.Add(CreateSelectableCard("Grid", "🔲 Cuadrícula 2x2", "Compacto en 2 columnas", layoutCardButtons, () => overlay.SetLayoutMode("Grid")));
            layoutGrid.Children.Add(CreateSelectableCard("Vertical", "📱 Columna Vertical", "Ideal para bordes laterales", layoutCardButtons, () => overlay.SetLayoutMode("Vertical")));
            layoutGrid.Children.Add(CreateSelectableCard("Horizontal", "📏 Barra Horizontal", "En una sola fila continua", layoutCardButtons, () => overlay.SetLayoutMode("Horizontal")));
            ((StackPanel)layoutCard.Child).Children.Add(layoutGrid);
            stack.Children.Add(layoutCard);

            // 2. Mapa Interactivo 3x3 del Monitor
            var monitorCard = CreateSectionCard("🖥️ Mapa Interactivo del Monitor (9 Zonas de Anclaje)",
                "Selecciona la esquina o borde donde prefieres tener el HUD financiero.");

            var monitorOuter = new Border
            {
                Background = BrushFromHex("#090D16"),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18),
                Margin = new Thickness(0, 14, 0, 10),
                Height = 320
            };

            var grid3x3 = new UniformGrid { Rows = 3, Columns = 3 };
            grid3x3.Children.Add(CreateMonitorCell("TopLeft", "↖ Arriba Izquierda"));
            grid3x3.Children.Add(CreateMonitorCell("TopCenter", "⬆ Arriba Centro"));
            grid3x3.Children.Add(CreateMonitorCell("TopRight", "↗ Arriba Derecha"));
            grid3x3.Children.Add(CreateMonitorCell("LeftCenter", "⬅ Centro Izquierda"));
            grid3x3.Children.Add(CreateMonitorCell("CenterCenter", "🎯 Centro Total"));
            grid3x3.Children.Add(CreateMonitorCell("RightCenter", "➡ Centro Derecha"));
            grid3x3.Children.Add(CreateMonitorCell("BottomLeft", "↙ Abajo Izquierda"));
            grid3x3.Children.Add(CreateMonitorCell("BottomCenter", "⬇ Abajo Centro"));
            grid3x3.Children.Add(CreateMonitorCell("BottomRight", "↘ Abajo Derecha"));

            monitorOuter.Child = grid3x3;
            ((StackPanel)monitorCard.Child).Children.Add(monitorOuter);

            currentPosSummaryText = new TextBlock
            {
                Text = "Posición actual: Arriba Derecha",
                FontSize = 14,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(4, 6, 0, 0)
            };
            ((StackPanel)monitorCard.Child).Children.Add(currentPosSummaryText);

            stack.Children.Add(monitorCard);

            // Free drag instructions card
            var dragCard = CreateSectionCard("🖱️ Posición Personalizada con el Ratón",
                "Si prefieres colocar el overlay en una coordenada exacta o en un segundo monitor:");

            var dragBtnRow = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new Thickness(0, 12, 0, 0)
            };

            var unlockMoveBtn = CreateActionPill("🔓 Desbloquear / Fijar con el Ratón (Ctrl+Alt+M)", "#0E7490", "#FFFFFF", () => overlay.ToggleLockMode());
            unlockMoveBtn.Padding = new Thickness(20, 12, 20, 12);
            dragBtnRow.Children.Add(unlockMoveBtn);

            ((StackPanel)dragCard.Child).Children.Add(dragBtnRow);
            stack.Children.Add(dragCard);

            scroll.Content = stack;
            return scroll;
        }

        private UIElement CreateMonitorCell(string presetKey, string label)
        {
            var cell = new Border
            {
                Background = BrushFromHex("#131B2E"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.4),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(6),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            cell.Child = new TextBlock
            {
                Text = label,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };

            posGridCells[presetKey] = cell;

            cell.MouseLeftButtonDown += (s, e) =>
            {
                overlay.SetPositionPreset(presetKey);
            };

            return cell;
        }

        // =====================================================================
        // TAB 5: SISTEMA, MODO ANTI-ESTORBO, INICIO Y ATAJOS
        // =====================================================================
        private UIElement BuildSystemTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("⚙️ Sistema, Modo Anti-Estorbo y Atajos",
                "Configura el modo fantasma para juegos/navegación, elige tu propia tecla para ocultar o mostrar el overlay y administra el inicio con Windows."));

            // 1. Modo Anti-Estorbo para Navegar y Jugar (Opciones 3 y 4)
            var antiClutterCard = CreateSectionCard("👻 Modo Anti-Estorbo para Navegación y Videojuegos",
                "Evita que el overlay te tape páginas web o interfaces de juegos sin perder tus alarmas en segundo plano.");
            var acStack = (StackPanel)antiClutterCard.Child;

            // Opción 3: Modo Fantasma al Acercar el Ratón
            acStack.Children.Add(CreateSettingToggleRow(
                "👻 Modo Fantasma al Acercar el Ratón (Auto-Transparencia)",
                "Cuando el overlay está bloqueado (Click-Through) y pasas el cursor por encima, se vuelve casi invisible automáticamente para que veas y hagas clic en lo que hay detrás. Al quitar el ratón, recupera su opacidad normal.",
                out swAutoFadeHoverTrack, out swAutoFadeHoverThumb,
                () =>
                {
                    overlay.Config.AutoFadeOnMouseHover = !overlay.Config.AutoFadeOnMouseHover;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            // Selector de nivel de transparencia al pasar el ratón
            var fadeLevelRow = new DockPanel { Margin = new Thickness(6, 10, 0, 8) };
            fadeLevelRow.Children.Add(new TextBlock
            {
                Text = "Nivel de visibilidad cuando el ratón está encima:",
                FontSize = 13.5,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            });

            var fadeBtnsWrap = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            double[] fadeLevels = new double[] { 0.03, 0.08, 0.15, 0.25 };
            string[] fadeLabels = new string[] { "3% (Casi Invisible)", "8% (Recomendado)", "15% (Sutil)", "25% ( Suave)" };
            for (int i = 0; i < fadeLevels.Length; i++)
            {
                double lvl = fadeLevels[i];
                string lbl = fadeLabels[i];
                var fBtn = new Border
                {
                    Background = BrushFromHex("#0F1523"),
                    BorderBrush = BrushFromHex("#1E293B"),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 7, 12, 7),
                    Margin = new Thickness(0, 0, 8, 0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                fBtn.Child = new TextBlock
                {
                    Text = lbl,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = System.Windows.Media.Brushes.White
                };
                hoverFadeOpacityButtons[lvl] = fBtn;
                fBtn.MouseLeftButtonDown += (s, e) =>
                {
                    overlay.Config.HoverFadeOpacity = lvl;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                };
                fadeBtnsWrap.Children.Add(fBtn);
            }
            fadeLevelRow.Children.Add(fadeBtnsWrap);
            acStack.Children.Add(fadeLevelRow);

            // Separador visual
            acStack.Children.Add(new Border
            {
                Height = 1,
                Background = BrushFromHex("#1E293B"),
                Margin = new Thickness(0, 10, 0, 10)
            });

            // Opción 4A: Configurar Tecla Personalizada para Ocultar / Mostrar
            var customKeyContainer = new Border
            {
                Background = BrushFromHex("#0D1320"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 4, 0, 0)
            };
            var ckDock = new DockPanel { LastChildFill = false };

            var ckLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 470 };
            ckLeft.Children.Add(new TextBlock
            {
                Text = "⌨️ Tecla para Desaparecer y Aparecer el Overlay",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.White
            });
            ckLeft.Children.Add(new TextBlock
            {
                Text = "Elige cualquier tecla individual (ej. F8, F9, Insert, º) o combinación con Ctrl/Alt/Shift para ocultar y mostrar el HUD al instante mientras juegas o navegas.",
                FontSize = 12.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });
            DockPanel.SetDock(ckLeft, Dock.Left);
            ckDock.Children.Add(ckLeft);

            var ckRight = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var currentKeyBadge = new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#38BDF8"),
                BorderThickness = new Thickness(1.4),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 8, 14, 8),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            currentHideKeyBadgeText = new TextBlock
            {
                Text = overlay.Config.HideHotkeyDisplay ?? "Ctrl + Alt + H",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8")
            };
            currentKeyBadge.Child = currentHideKeyBadgeText;
            ckRight.Children.Add(currentKeyBadge);

            recordHideKeyBtn = new Border
            {
                Background = BrushFromHex("#0E7490"),
                BorderBrush = BrushFromHex("#38BDF8"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 9, 14, 9),
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            recordHideKeyBtnText = new TextBlock
            {
                Text = "🎙️ Cambiar Tecla...",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White
            };
            recordHideKeyBtn.Child = recordHideKeyBtnText;
            recordHideKeyBtn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                isRecordingHideKey = !isRecordingHideKey;
                SyncUIFromConfig();
            };
            ckRight.Children.Add(recordHideKeyBtn);

            DockPanel.SetDock(ckRight, Dock.Right);
            ckDock.Children.Add(ckRight);
            customKeyContainer.Child = ckDock;
            acStack.Children.Add(customKeyContainer);

            // Opción 4B: Modo Borde Retráctil (Peek cuando está oculto)
            acStack.Children.Add(CreateSettingToggleRow(
                "📌 Modo Borde Retráctil (Asomar al tocar el borde cuando está oculto)",
                "Cuando hayas ocultado el overlay con tu tecla, si acercas el ratón al borde exacto de la pantalla donde estaba anclado, se asomará temporalmente para que veas los precios y volverá a ocultarse al retirar el cursor.",
                out swAutoPeekEdgeTrack, out swAutoPeekEdgeThumb,
                () =>
                {
                    overlay.Config.AutoPeekOnEdgeHover = !overlay.Config.AutoPeekOnEdgeHover;
                    overlay.SaveConfig();
                    SyncUIFromConfig();
                }));

            stack.Children.Add(antiClutterCard);

            // 2. Inicio con Windows
            var startupCard = CreateSectionCard("🚀 Inicio con Windows",
                "Haz que Money Overlay se inicie automáticamente en segundo plano al encender tu PC.");
            ((StackPanel)startupCard.Child).Children.Add(CreateSettingToggleRow(
                "Iniciar automáticamente al arrancar Windows",
                "Registra la aplicación en el Inicio de Windows (HKCU\\...\\Run) sin necesidad de crear accesos directos manuales.",
                out swAutoStartTrack, out swAutoStartThumb,
                () =>
                {
                    bool newState = !overlay.IsStartWithWindowsEnabled();
                    overlay.SetStartWithWindows(newState, true);
                }));
            stack.Children.Add(startupCard);

            // 3. Intervalo de Actualización
            var intervalCard = CreateSectionCard("⏱️ Frecuencia de Sincronización",
                "Cada cuántos segundos se consultan los precios en tiempo real.");
            var intGrid = new UniformGrid { Columns = 6, Margin = new Thickness(0, 10, 0, 0) };
            int[] intervals = new int[] { 3, 5, 10, 15, 30, 60 };
            for (int i = 0; i < intervals.Length; i++)
            {
                int sec = intervals[i];
                intGrid.Children.Add(CreateIntervalOption(sec));
            }
            ((StackPanel)intervalCard.Child).Children.Add(intGrid);
            stack.Children.Add(intervalCard);

            // 4. Atajos de Teclado Globales
            var hotkeysCard = CreateSectionCard("⌨️ Resumen de Atajos Globales de Teclado",
                "Funcionan en cualquier momento, incluso dentro de juegos o aplicaciones a pantalla completa.");
            var hkStack = (StackPanel)hotkeysCard.Child;
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + S", "🔕 Apagar inmediatamente la alarma sonora de trading"));
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + M", "Desbloquear / Fijar overlay (Modo Mover y Click-Through)"));
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + D", "Activar / Salir del Modo Dormir (Pantalla Gigante de alto contraste)"));

            var hideHkRow = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var hideHkBadge = new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 14, 0),
                Width = 145
            };
            tableHideHotkeyBadgeText = new TextBlock
            {
                Text = overlay.Config.HideHotkeyDisplay ?? "Ctrl + Alt + H",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#10B981"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            hideHkBadge.Child = tableHideHotkeyBadgeText;
            DockPanel.SetDock(hideHkBadge, Dock.Left);
            hideHkRow.Children.Add(hideHkBadge);
            hideHkRow.Children.Add(new TextBlock
            {
                Text = "Mostrar / Ocultar el overlay instantáneamente (Configurable arriba)",
                FontSize = 14,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center
            });
            hkStack.Children.Add(hideHkRow);

            stack.Children.Add(hotkeysCard);

            // 5. Utilidades y Mantenimiento
            var toolsCard = CreateSectionCard("🛠️ Utilidades del Programa",
                "Accede a los archivos de configuración o restaura los ajustes originales.");
            var toolsRow = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new Thickness(0, 12, 0, 0)
            };

            var openFolderBtn = CreateActionPill("📁 Abrir Carpeta del Programa", "#1E293B", "#F8FAFC", () =>
            {
                System.Diagnostics.Process.Start("explorer.exe", AppDomain.CurrentDomain.BaseDirectory);
            });
            openFolderBtn.Padding = new Thickness(18, 10, 18, 10);
            openFolderBtn.Margin = new Thickness(0, 0, 12, 0);
            toolsRow.Children.Add(openFolderBtn);

            var resetBtn = CreateActionPill("🔄 Restaurar Valores por Defecto", "#7F1D1D", "#FECACA", () =>
            {
                var res = System.Windows.Forms.MessageBox.Show(
                    "¿Deseas restaurar todos los ajustes de apariencia, activos y posición a sus valores predeterminados?",
                    "Restaurar Configuración",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (res == System.Windows.Forms.DialogResult.Yes)
                {
                    overlay.ResetToDefaults();
                }
            });
            resetBtn.Padding = new Thickness(18, 10, 18, 10);
            toolsRow.Children.Add(resetBtn);

            ((StackPanel)toolsCard.Child).Children.Add(toolsRow);
            stack.Children.Add(toolsCard);

            scroll.Content = stack;
            return scroll;
        }

        private void OnDashboardPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (!isRecordingHideKey) return;

            e.Handled = true;
            Key key = (e.Key == Key.System) ? e.SystemKey : e.Key;

            if (key == Key.Escape)
            {
                isRecordingHideKey = false;
                SyncUIFromConfig();
                return;
            }

            // Ignorar si solo se está presionando una tecla modificadora sola
            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift ||
                key == Key.LWin || key == Key.RWin)
            {
                return;
            }

            uint mods = 0;
            var parts = new List<string>();
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                mods |= 0x0002; // MOD_CONTROL
                parts.Add("Ctrl");
            }
            if ((Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
            {
                mods |= 0x0001; // MOD_ALT
                parts.Add("Alt");
            }
            if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
            {
                mods |= 0x0004; // MOD_SHIFT
                parts.Add("Shift");
            }

            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk <= 0) return;

            parts.Add(FormatFriendlyKeyName(key));
            string displayStr = string.Join(" + ", parts.ToArray());

            isRecordingHideKey = false;
            bool ok = overlay.UpdateHideHotkey(mods, (uint)vk, displayStr);
            if (!ok)
            {
                System.Windows.Forms.MessageBox.Show(
                    "No se pudo asignar la tecla [" + displayStr + "] porque otro programa o Windows la tiene reservada.\nPrueba con otra tecla (ej. F8, F9, F10, Insert o una combinación con Ctrl/Alt).",
                    "Tecla Ocupada",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            SyncUIFromConfig();
        }

        private string FormatFriendlyKeyName(Key k)
        {
            if (k >= Key.D0 && k <= Key.D9)
            {
                return ((int)(k - Key.D0)).ToString();
            }
            if (k >= Key.NumPad0 && k <= Key.NumPad9)
            {
                return "NumPad " + ((int)(k - Key.NumPad0)).ToString();
            }
            switch (k)
            {
                case Key.OemTilde: return "º / ~";
                case Key.OemMinus: return "-";
                case Key.OemPlus: return "+";
                case Key.OemOpenBrackets: return "[";
                case Key.OemCloseBrackets: return "]";
                case Key.OemSemicolon: return ";";
                case Key.OemQuotes: return "'";
                case Key.OemComma: return ",";
                case Key.OemPeriod: return ".";
                case Key.OemQuestion: return "/";
                case Key.OemBackslash: return "\\";
                case Key.Prior: return "RePág";
                case Key.Next: return "AvPág";
                default: return k.ToString();
            }
        }

        private UIElement CreateIntervalOption(int seconds)
        {
            var btn = new Border
            {
                Background = BrushFromHex("#0F1523"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 14, 12, 14),
                Margin = new Thickness(5),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            btn.Child = new TextBlock
            {
                Text = seconds + " seg",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };

            intervalButtons[seconds] = btn;

            btn.MouseLeftButtonDown += (s, e) =>
            {
                overlay.SetInterval(seconds);
            };

            return btn;
        }

        private UIElement CreateHotkeyRow(string keys, string desc)
        {
            var row = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var badge = new Border
            {
                Background = BrushFromHex("#0F172A"),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 14, 0),
                Width = 145
            };
            badge.Child = new TextBlock
            {
                Text = keys,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#38BDF8"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
            };
            DockPanel.SetDock(badge, Dock.Left);
            row.Children.Add(badge);

            row.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 14,
                Foreground = BrushFromHex("#CBD5E1"),
                VerticalAlignment = VerticalAlignment.Center
            });
            return row;
        }

        // =====================================================================
        // STATE SYNCHRONIZATION & HELPERS
        // =====================================================================
        private void SwitchTab(string tabKey)
        {
            currentTab = tabKey;
            foreach (var kv in navButtons)
            {
                bool active = (kv.Key == tabKey);
                kv.Value.Background = active ? BrushFromHex("#1E293B") : System.Windows.Media.Brushes.Transparent;
                kv.Value.BorderBrush = active ? BrushFromHex("#10B981") : System.Windows.Media.Brushes.Transparent;
            }

            if (tabPages.ContainsKey(tabKey))
            {
                contentHost.Child = tabPages[tabKey];
            }
            if (tabKey == "Alarms")
            {
                SyncRadarInspectWindowButtons();
                RebuildLiveTriggersUI();
            }
        }

        private void SyncUIFromConfig()
        {
            isSyncingUI = true;
            try
            {
                var cfg = overlay.Config;

                // Top Bar Stop Alarm Emergency Button
                if (topBarStopAlarmBtn != null)
                {
                    topBarStopAlarmBtn.Visibility = AlarmAudioEngine.IsRinging
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                }

                // Quick Sidebar Action Buttons
                if (quickLockText != null)
                {
                    quickLockText.Text = overlay.IsLocked ? "🔓 Desbloquear / Mover" : "🔒 Fijar (Click-Through)";
                    quickLockBtn.Background = overlay.IsLocked ? BrushFromHex("#131B2E") : BrushFromHex("#0E7490");
                }
                if (quickSleepText != null)
                {
                    quickSleepText.Text = overlay.IsSleepMode ? "☀️ Salir de Modo Dormir" : "🌙 Modo Dormir";
                    quickSleepBtn.Background = overlay.IsSleepMode ? BrushFromHex("#4F46E5") : BrushFromHex("#131B2E");
                }
                if (quickHideText != null)
                {
                    quickHideText.Text = overlay.IsOverlayHidden ? "👁️ Mostrar Overlay" : "🙈 Ocultar Overlay";
                    quickHideBtn.Background = overlay.IsOverlayHidden ? BrushFromHex("#B45309") : BrushFromHex("#131B2E");
                }

                // Asset switches
                foreach (var kv in assetSwitchTracks)
                {
                    bool on = overlay.IsAssetEnabled(kv.Key);
                    SetSwitchVisual(kv.Value, assetSwitchThumbs[kv.Key], on);
                }

                // Pepe format buttons
                string pf = cfg.PepeFormat ?? "Digits";
                foreach (var kv in pepeFormatButtons)
                {
                    HighlightCard(kv.Value, kv.Key == pf, "#10B981");
                }

                // Alarms & Volatility Scanner Controls (Multi-Moneda y Multi-Tiempo)
                RefreshAlarmBuilderSelection();
                RebuildAlarmsListUI();
                RebuildAlertHistoryUI();
                SyncRadarInspectWindowButtons();
                RebuildLiveTriggersUI();

                SetSwitchVisual(swVolScannerTrack, swVolScannerThumb, cfg.VolatilityScannerEnabled);
                SetSwitchVisual(swDipBuyTrack, swDipBuyThumb, cfg.AlertOnDipBuy);
                SetSwitchVisual(swPumpSellTrack, swPumpSellThumb, cfg.AlertOnPumpSell);

                foreach (var kv in volMonitoredAssetButtons)
                {
                    HighlightCard(kv.Value, overlay.IsAssetMonitoredForVolatility(kv.Key), "#10B981");
                }

                SetSwitchVisual(swScan15mTrack, swScan15mThumb, cfg.Scan15mEnabled);
                SetSwitchVisual(swScan1hTrack, swScan1hThumb, cfg.Scan1hEnabled);
                SetSwitchVisual(swScan4hTrack, swScan4hThumb, cfg.Scan4hEnabled);
                SetSwitchVisual(swScan24hTrack, swScan24hThumb, cfg.Scan24hEnabled);

                foreach (var kv in thresh15mButtons)
                {
                    HighlightCard(kv.Value, cfg.Scan15mEnabled && kv.Key == cfg.Threshold15mPercent, "#10B981");
                }
                foreach (var kv in thresh1hButtons)
                {
                    HighlightCard(kv.Value, cfg.Scan1hEnabled && kv.Key == cfg.Threshold1hPercent, "#10B981");
                }
                foreach (var kv in thresh4hButtons)
                {
                    HighlightCard(kv.Value, cfg.Scan4hEnabled && kv.Key == cfg.Threshold4hPercent, "#10B981");
                }
                foreach (var kv in thresh24hButtons)
                {
                    HighlightCard(kv.Value, cfg.Scan24hEnabled && kv.Key == cfg.Threshold24hPercent, "#10B981");
                }

                string snd = cfg.AlarmSoundStyle ?? "WakeUpSiren";
                foreach (var kv in soundStyleButtons)
                {
                    HighlightCard(kv.Value, kv.Key == snd, "#F59E0B");
                }

                // Layout mode cards
                string lm = cfg.LayoutMode ?? "Grid";
                foreach (var kv in layoutCardButtons)
                {
                    HighlightCard(kv.Value, kv.Key == lm, "#10B981");
                }

                // Theme cards
                string th = cfg.Theme ?? "Obsidian";
                foreach (var kv in themeCardButtons)
                {
                    HighlightCard(kv.Value, kv.Key == th, "#38BDF8");
                }

                // Sliders
                if (scaleSlider != null && !overlay.IsSleepMode)
                {
                    int pct = (int)Math.Round(cfg.Scale * 100);
                    scaleSlider.Value = Math.Max(60, Math.Min(250, pct));
                    scaleValueLabel.Text = pct + "%";
                }
                if (opacitySlider != null)
                {
                    int opPct = (int)Math.Round(cfg.Opacity * 100);
                    opacitySlider.Value = Math.Max(25, Math.Min(100, opPct));
                    opacityValueLabel.Text = opPct + "%";
                }

                // Detail switches
                SetSwitchVisual(swMinimalistTrack, swMinimalistThumb, cfg.MinimalistMode);
                SetSwitchVisual(swIconsTrack, swIconsThumb, !cfg.MinimalistMode && cfg.ShowIcons);
                SetSwitchVisual(swBadgesTrack, swBadgesThumb, cfg.ShowChangeBadges);
                SetSwitchVisual(swHeaderTrack, swHeaderThumb, cfg.ShowHeader);
                SetSwitchVisual(swFlashTrack, swFlashThumb, cfg.FlashOnUpdate);

                // Position cells
                string pos = cfg.PositionPreset ?? "TopRight";
                foreach (var kv in posGridCells)
                {
                    HighlightCard(kv.Value, kv.Key == pos, "#10B981");
                }
                if (currentPosSummaryText != null)
                {
                    currentPosSummaryText.Text = pos == "Custom"
                        ? string.Format("Posición actual: Personalizada (X: {0:0}, Y: {1:0})", cfg.X, cfg.Y)
                        : "Posición actual: Anclaje en " + pos;
                }

                // System, Anti-Clutter & AutoStart
                SetSwitchVisual(swAutoFadeHoverTrack, swAutoFadeHoverThumb, cfg.AutoFadeOnMouseHover);
                foreach (var kv in hoverFadeOpacityButtons)
                {
                    bool sel = cfg.AutoFadeOnMouseHover && Math.Abs(kv.Key - cfg.HoverFadeOpacity) < 0.01;
                    HighlightCard(kv.Value, sel, "#10B981");
                }
                SetSwitchVisual(swAutoPeekEdgeTrack, swAutoPeekEdgeThumb, cfg.AutoPeekOnEdgeHover);

                string hideHk = !string.IsNullOrEmpty(cfg.HideHotkeyDisplay) ? cfg.HideHotkeyDisplay : "Ctrl + Alt + H";
                if (currentHideKeyBadgeText != null)
                {
                    currentHideKeyBadgeText.Text = hideHk;
                }
                if (tableHideHotkeyBadgeText != null)
                {
                    tableHideHotkeyBadgeText.Text = hideHk;
                }
                if (recordHideKeyBtn != null && recordHideKeyBtnText != null)
                {
                    if (isRecordingHideKey)
                    {
                        recordHideKeyBtn.Background = BrushFromHex("#B45309");
                        recordHideKeyBtn.BorderBrush = BrushFromHex("#FBBF24");
                        recordHideKeyBtnText.Text = "⌨️ Presiona cualquier tecla... (Esc cancelar)";
                    }
                    else
                    {
                        recordHideKeyBtn.Background = BrushFromHex("#0E7490");
                        recordHideKeyBtn.BorderBrush = BrushFromHex("#38BDF8");
                        recordHideKeyBtnText.Text = "🎙️ Cambiar Tecla...";
                    }
                }

                SetSwitchVisual(swAutoStartTrack, swAutoStartThumb, overlay.IsStartWithWindowsEnabled());

                foreach (var kv in intervalButtons)
                {
                    HighlightCard(kv.Value, kv.Key == cfg.IntervalSeconds, "#38BDF8");
                }
            }
            finally
            {
                isSyncingUI = false;
            }
        }

        private void UpdateLivePrices(MarketData d)
        {
            if (d == null) return;

            if (d.Success && lastSyncLabel != null)
            {
                lastSyncLabel.Text = "En línea • Última sincronización: " + d.LastUpdate.ToString("HH:mm:ss");
            }

            SetLiveLabel("BTC", d.BtcPrice > 0 ? "$" + d.BtcPrice.ToString("N0", CultureInfo.InvariantCulture) : "");
            SetLiveLabel("PEPE", d.PepePrice > 0 ? overlay.FormatPepePrice(d.PepePrice, d.PepeRawString, overlay.Config.PepeFormat) : "");
            SetLiveLabel("ETH", d.EthPrice > 0 ? "$" + d.EthPrice.ToString("N0", CultureInfo.InvariantCulture) : "");
            SetLiveLabel("SOL", d.SolPrice > 0 ? "$" + d.SolPrice.ToString("N2", CultureInfo.InvariantCulture) : "");
            SetLiveLabel("NDX", d.NdxPrice > 0 ? d.NdxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts" : "");
            SetLiveLabel("NQ", d.NqPrice > 0 ? d.NqPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts" : "");
            SetLiveLabel("SPX", d.SpxPrice > 0 ? d.SpxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts" : "");
            SetLiveLabel("MXN", d.UsdMxnPrice > 0 ? "$" + d.UsdMxnPrice.ToString("N2", CultureInfo.InvariantCulture) : "");
            SetLiveLabel("GOLD", d.GoldPrice > 0 ? "$" + d.GoldPrice.ToString("N0", CultureInfo.InvariantCulture) : "");

            RefreshAlarmBuilderSelection();
            if (currentTab == "Alarms")
            {
                RebuildAlarmsListUI();
                RebuildLiveTriggersUI();
            }
        }

        private void SetLiveLabel(string key, string text)
        {
            if (assetLivePriceLabels.ContainsKey(key))
            {
                assetLivePriceLabels[key].Text = text;
            }
        }

        // =====================================================================
        // UI COMPONENT BUILDERS
        // =====================================================================
        private ScrollViewer CreateScrollViewer()
        {
            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 8, 0)
            };
        }

        private TextBlock CreateSectionHeader(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#64748B"),
                Margin = new Thickness(10, 6, 0, 8),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
        }

        private UIElement CreateNavButton(string key, string icon, string label)
        {
            var btn = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(3.5, 0, 0, 0),
                Padding = new Thickness(15, 13, 15, 13),
                Margin = new Thickness(0, 3, 0, 3),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = System.Windows.Media.Brushes.Transparent
            };

            var stack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            stack.Children.Add(new TextBlock
            {
                Text = icon,
                FontSize = 17,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Segoe UI")
            });
            stack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex("#F1F5F9"),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            btn.Child = stack;
            navButtons[key] = btn;

            btn.MouseLeftButtonDown += (s, e) => SwitchTab(key);
            return btn;
        }

        private Border CreateSidebarActionCard(string icon, string label, string activeHex, out TextBlock labelBlock, Action onClick)
        {
            var card = new Border
            {
                Background = BrushFromHex("#131B2E"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 4, 0, 4),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            labelBlock = new TextBlock
            {
                Text = icon + " " + label,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };

            card.Child = labelBlock;
            card.MouseLeftButtonDown += (s, e) => onClick();
            return card;
        }

        private UIElement CreatePageTitle(string title, string subtitle)
        {
            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 14,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 4, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            return stack;
        }

        private Border CreateSectionCard(string title, string subtitle)
        {
            var card = new Border
            {
                Background = BrushFromHex("#111726"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 18, 22, 18),
                Margin = new Thickness(0, 0, 0, 18)
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            if (!string.IsNullOrEmpty(subtitle))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontSize = 13.5,
                    Foreground = BrushFromHex("#94A3B8"),
                    Margin = new Thickness(0, 3, 0, 8),
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
                });
            }

            card.Child = stack;
            return card;
        }

        private UIElement CreateSelectableCard(string key, string title, string subtitle, Dictionary<string, Border> map, Action onClick)
        {
            var card = new Border
            {
                Background = BrushFromHex("#0F1523"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(5),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12,
                Foreground = BrushFromHex("#94A3B8"),
                Margin = new Thickness(0, 3, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            card.Child = stack;
            map[key] = card;
            card.MouseLeftButtonDown += (s, e) => onClick();
            return card;
        }

        private UIElement CreateSettingToggleRow(string title, string subtitle, out Border track, out Border thumb, Action onToggle)
        {
            var rowBorder = new Border
            {
                Background = BrushFromHex("#0D1320"),
                BorderBrush = BrushFromHex("#1E293B"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 13, 16, 13),
                Margin = new Thickness(0, 8, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var dock = new DockPanel { LastChildFill = true };
            var sw = CreateToggleSwitch(out track, out thumb);
            DockPanel.SetDock(sw, Dock.Right);
            dock.Children.Add(sw);

            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            textStack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });
            textStack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12.5,
                Foreground = BrushFromHex("#94A3B8"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            });

            dock.Children.Add(textStack);
            rowBorder.Child = dock;

            rowBorder.MouseLeftButtonDown += (s, e) => onToggle();
            return rowBorder;
        }

        private Border CreateToggleSwitch(out Border track, out Border thumb)
        {
            track = new Border
            {
                Width = 50,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = BrushFromHex("#334155"),
                Padding = new Thickness(4),
                VerticalAlignment = VerticalAlignment.Center
            };

            thumb = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Background = System.Windows.Media.Brushes.White,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left
            };

            track.Child = thumb;
            return track;
        }

        private void SetSwitchVisual(Border track, Border thumb, bool isOn)
        {
            if (track == null || thumb == null) return;
            track.Background = isOn ? BrushFromHex("#10B981") : BrushFromHex("#334155");
            thumb.HorizontalAlignment = isOn ? System.Windows.HorizontalAlignment.Right : System.Windows.HorizontalAlignment.Left;
        }

        private void HighlightCard(Border card, bool selected, string accentHex)
        {
            if (card == null) return;
            card.BorderBrush = selected ? BrushFromHex(accentHex) : BrushFromHex("#1E293B");
            card.Background = selected ? BrushFromHex("#17253B") : BrushFromHex("#0F1523");
            card.BorderThickness = new Thickness(selected ? 1.8 : 1.2);
        }

        private Border CreateActionPill(string text, string bgHex, string fgHex, Action onClick)
        {
            var btn = new Border
            {
                Background = BrushFromHex(bgHex),
                BorderBrush = BrushFromHex("#334155"),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 9, 16, 9),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Child = new TextBlock
            {
                Text = text,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex(fgHex),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            btn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return btn;
        }

        private Border CreateWindowControlButton(string symbol, string hoverHex, Action onClick)
        {
            var btn = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(10),
                Background = BrushFromHex("#161F30"),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Child = new TextBlock
            {
                Text = symbol,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#CBD5E1"),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            btn.MouseEnter += (s, e) => { btn.Background = BrushFromHex(hoverHex); };
            btn.MouseLeave += (s, e) => { btn.Background = BrushFromHex("#161F30"); };
            btn.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                onClick();
            };
            return btn;
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            return new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));
        }
    }

    public class App : System.Windows.Application
    {
        [STAThread]
        public static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "MoneyOverlay_Global_Mutex_9988", out createdNew))
            {
                var showDashEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "MoneyOverlay_ShowDash_Event_9988");

                if (!createdNew)
                {
                    // Señalar a la instancia activa que abra el Dashboard
                    showDashEvent.Set();
                    return;
                }

                var app = new App();
                var window = new OverlayWindow();

                // Hilo en segundo plano que escucha si el usuario vuelve a ejecutar el .exe para abrir el Dashboard
                ThreadPool.QueueUserWorkItem(state =>
                {
                    while (true)
                    {
                        showDashEvent.WaitOne();
                        window.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            window.OpenDashboard();
                        }));
                    }
                });

                app.Run(window);
            }
        }
    }
}
