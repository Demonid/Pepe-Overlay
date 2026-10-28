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

namespace MoneyOverlay
{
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
        public System.Windows.Media.Color BrandColor;
        public decimal LastPrice;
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
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint VK_M = 0x4D; // M: Mover / Lock
        private const uint VK_D = 0x44; // D: Dormir / Sleep mode
        private const uint VK_H = 0x48; // H: Hide / Show overlay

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
        private readonly string[] assetOrder = new string[] { "BTC", "PEPE", "ETH", "SOL", "NDX", "SPX", "MXN", "GOLD" };

        // Minimal Tray Icon & Menu Items
        private NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private ToolStripMenuItem openDashboardMenuItem;
        private ToolStripMenuItem lockMenuItem;
        private ToolStripMenuItem sleepMenuItem;
        private ToolStripMenuItem hideOverlayMenuItem;

        // Dashboard Window Reference
        private DashboardWindow dashboardWindow;

        // Events to notify Dashboard of state changes
        public event Action OverlayStateChanged;
        public event Action<MarketData> MarketDataUpdated;

        // Cached Data & Timers
        private MarketData lastMarketData;
        private System.Windows.Threading.DispatcherTimer fetchTimer;
        private System.Windows.Threading.DispatcherTimer keepTopTimer;
        private JavaScriptSerializer jsonSerializer = new JavaScriptSerializer();

        public OverlayConfig Config { get { return config; } }
        public bool IsLocked { get { return isLocked; } }
        public bool IsSleepMode { get { return isSleepMode; } }
        public bool IsOverlayHidden { get { return isOverlayHidden; } }
        public MarketData LastMarketData { get { return lastMarketData; } }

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

            // 4. Create All Asset Tiles
            RegisterAssetTile("BTC", "₿", System.Windows.Media.Color.FromRgb(255, 159, 10), "BTC / USD");
            RegisterAssetTile("PEPE", "🐸", System.Windows.Media.Color.FromRgb(0, 230, 118), "PEPE");
            RegisterAssetTile("ETH", "Ξ", System.Windows.Media.Color.FromRgb(129, 140, 248), "ETH / USD");
            RegisterAssetTile("SOL", "◎", System.Windows.Media.Color.FromRgb(192, 132, 252), "SOL / USD");
            RegisterAssetTile("NDX", "📈", System.Windows.Media.Color.FromRgb(56, 189, 248), "NASDAQ 100");
            RegisterAssetTile("SPX", "📊", System.Windows.Media.Color.FromRgb(251, 146, 60), "S&P 500");
            RegisterAssetTile("MXN", "💵", System.Windows.Media.Color.FromRgb(52, 211, 153), "USD / MXN");
            RegisterAssetTile("GOLD", "🥇", System.Windows.Media.Color.FromRgb(250, 204, 21), "ORO / USD");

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
            Border card = CreateAssetTile(icon, brandColor, title, out iconBorder, out priceText, out changeText, out changeBadge);

            tiles[key] = new AssetTileRefs
            {
                Key = key,
                Card = card,
                IconBorder = iconBorder,
                PriceText = priceText,
                ChangeText = changeText,
                ChangeBadge = changeBadge,
                BrandColor = brandColor,
                LastPrice = 0m
            };
        }

        private Border CreateAssetTile(string icon, System.Windows.Media.Color brandColor, string title,
            out Border iconBorder, out TextBlock priceText, out TextBlock changeText, out Border changeBadge)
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
                Margin = new Thickness(0, 0, 4, 0)
            };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(brandColor),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                Effect = new DropShadowEffect
                {
                    Color = brandColor,
                    BlurRadius = 4,
                    ShadowDepth = 0,
                    Opacity = 0.50
                }
            };
            textStack.Children.Add(titleBlock);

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

            var iconVis = showIcons ? Visibility.Visible : Visibility.Collapsed;
            var badgeVis = showBadges ? Visibility.Visible : Visibility.Collapsed;

            foreach (var kv in tiles)
            {
                if (kv.Value.IconBorder != null) kv.Value.IconBorder.Visibility = iconVis;
                if (kv.Value.ChangeBadge != null) kv.Value.ChangeBadge.Visibility = badgeVis;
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
            this.Visibility = isOverlayHidden ? Visibility.Hidden : Visibility.Visible;
            NotifyStateChanged();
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

            // 3. Ctrl + Alt + H (Hide / Show Overlay)
            RegisterHotKey(hwnd, HOTKEY_HIDE_ID, MOD_CONTROL | MOD_ALT, VK_H);

            ApplyClickThrough(true);

            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));

            keepTopTimer = new System.Windows.Threading.DispatcherTimer();
            keepTopTimer.Interval = TimeSpan.FromSeconds(3);
            keepTopTimer.Tick += (s, ev) =>
            {
                if (hwnd != IntPtr.Zero && !isOverlayHidden)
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
        public void TriggerDataFetch()
        {
            SetStatusColor(System.Windows.Media.Color.FromRgb(245, 158, 11), "Actualizando cotizaciones...");

            ThreadPool.QueueUserWorkItem(state =>
            {
                var data = FetchAllMarketData();
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    UpdateUI(data, true);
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
            if (config.ShowBtc)
            {
                FetchBinancePair("BTCUSDT", "bitcoin", out data.BtcPrice, out data.BtcChange);
            }

            // 2. PEPE
            if (config.ShowPepe)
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
            }

            // 3. ETH
            if (config.ShowEth)
            {
                FetchBinancePair("ETHUSDT", "ethereum", out data.EthPrice, out data.EthChange);
            }

            // 4. SOL
            if (config.ShowSol)
            {
                FetchBinancePair("SOLUSDT", "solana", out data.SolPrice, out data.SolChange);
            }

            // 5. NASDAQ 100
            if (config.ShowNdx)
            {
                FetchYahooSymbol("%5ENDX", "QQQ", out data.NdxPrice, out data.NdxChange);
            }

            // 6. S&P 500
            if (config.ShowSpx)
            {
                FetchYahooSymbol("%5EGSPC", "SPY", out data.SpxPrice, out data.SpxChange);
            }

            // 7. USD / MXN
            if (config.ShowUsdMxn)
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
            if (config.ShowGold)
            {
                FetchYahooSymbol("GC=F", null, out data.GoldPrice, out data.GoldChange);
                if (data.GoldPrice <= 0)
                {
                    FetchBinancePair("PAXGUSDT", "pax-gold", out data.GoldPrice, out data.GoldChange);
                }
            }

            data.LastUpdate = DateTime.Now;
            data.Success = ((config.ShowBtc && data.BtcPrice > 0) ||
                            (config.ShowPepe && data.PepePrice > 0) ||
                            (config.ShowEth && data.EthPrice > 0) ||
                            (config.ShowSol && data.SolPrice > 0) ||
                            (config.ShowNdx && data.NdxPrice > 0) ||
                            (config.ShowSpx && data.SpxPrice > 0) ||
                            (config.ShowUsdMxn && data.UsdMxnPrice > 0) ||
                            (config.ShowGold && data.GoldPrice > 0));
            return data;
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
            ApplyBadgeChange(t.ChangeText, t.ChangeBadge, change);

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

        private void ApplyBadgeChange(TextBlock textBlock, Border badgeBorder, decimal change)
        {
            if (change > 0)
            {
                textBlock.Text = "▲ +" + change.ToString("F2", CultureInfo.InvariantCulture) + "%";
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 197, 94));
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 34, 197, 94));
            }
            else if (change < 0)
            {
                textBlock.Text = "▼ " + change.ToString("F2", CultureInfo.InvariantCulture) + "%";
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 239, 68, 68));
            }
            else
            {
                textBlock.Text = "  0.00%";
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184));
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 148, 163, 184));
            }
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

            // 1. Abrir Dashboard (Destacado en negrita)
            openDashboardMenuItem = new ToolStripMenuItem("⚙️  Abrir Dashboard (Panel de Control)", null, (s, e) => OpenDashboard());
            openDashboardMenuItem.Font = new System.Drawing.Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold);
            trayMenu.Items.Add(openDashboardMenuItem);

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
                SaveConfig();
                if (dashboardWindow != null)
                {
                    dashboardWindow.Close();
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
            if (dashboardWindow == null || !dashboardWindow.IsLoaded)
            {
                dashboardWindow = new DashboardWindow(this);
                dashboardWindow.Closed += (s, e) => { dashboardWindow = null; };
                dashboardWindow.Show();
                dashboardWindow.Activate();
            }
            else
            {
                if (dashboardWindow.WindowState == WindowState.Minimized)
                {
                    dashboardWindow.WindowState = WindowState.Normal;
                }
                dashboardWindow.Show();
                dashboardWindow.Activate();
                dashboardWindow.Focus();
            }
        }

        private void UpdateTrayMenuChecks()
        {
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
                hideOverlayMenuItem.Text = isOverlayHidden
                    ? "👁️  Mostrar Overlay [Ctrl+Alt+H]"
                    : "🙈  Ocultar Overlay [Ctrl+Alt+H]";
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
                    if (string.IsNullOrEmpty(config.LayoutMode)) config.LayoutMode = "Grid";
                    if (string.IsNullOrEmpty(config.Theme)) config.Theme = "Obsidian";
                    if (config.Scale < 0.4 || config.Scale > 3.0) config.Scale = 1.0;
                    if (config.Opacity < 0.2 || config.Opacity > 1.0) config.Opacity = 0.92;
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
            SaveConfig();
            if (hwnd != IntPtr.Zero)
            {
                UnregisterHotKey(hwnd, HOTKEY_ID);
                UnregisterHotKey(hwnd, HOTKEY_SLEEP_ID);
                UnregisterHotKey(hwnd, HOTKEY_HIDE_ID);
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

        // Tab 2: Apariencia & Diseño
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

        // Tab 3: Posición en Pantalla
        private Dictionary<string, Border> posGridCells = new Dictionary<string, Border>();
        private TextBlock currentPosSummaryText;

        // Tab 4: Sistema & Inicio
        private Border swAutoStartTrack, swAutoStartThumb;
        private Dictionary<int, Border> intervalButtons = new Dictionary<int, Border>();

        public DashboardWindow(OverlayWindow overlayWindow)
        {
            this.overlay = overlayWindow;

            this.Title = "Money Overlay — Dashboard";
            this.Width = Math.Min(1160, SystemParameters.WorkArea.Width * 0.90);
            this.Height = Math.Min(820, SystemParameters.WorkArea.Height * 0.90);
            this.MinWidth = 960;
            this.MinHeight = 680;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = System.Windows.Media.Brushes.Transparent;
            this.ResizeMode = ResizeMode.CanResizeWithGrip;

            BuildDashboardUI();

            overlay.OverlayStateChanged += OnOverlayStateChanged;
            overlay.MarketDataUpdated += OnMarketDataUpdated;

            this.Closed += (s, e) =>
            {
                overlay.OverlayStateChanged -= OnOverlayStateChanged;
                overlay.MarketDataUpdated -= OnMarketDataUpdated;
            };

            SyncUIFromConfig();
            UpdateLivePrices(overlay.LastMarketData);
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
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(275) });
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
            navStack.Children.Add(CreateSectionHeader("CONFIGURACIÓN"));
            navStack.Children.Add(CreateNavButton("General", "📊", "Activos y Monedas"));
            navStack.Children.Add(CreateNavButton("Appearance", "🎨", "Apariencia y Diseño"));
            navStack.Children.Add(CreateNavButton("Position", "📍", "Posición en Pantalla"));
            navStack.Children.Add(CreateNavButton("System", "⚙️", "Sistema y Atajos"));

            navStack.Children.Add(new Border { Height = 22 });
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

            // Build all 4 tab pages
            tabPages["General"] = BuildAssetsTab();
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

            assetsGrid.Children.Add(CreateAssetToggleCard("BTC", "₿", "Bitcoin", "BTC / USD • Cripto", "#FF9F0A"));
            assetsGrid.Children.Add(CreateAssetToggleCard("PEPE", "🐸", "Pepe", "PEPE / USD • Meme", "#00E676"));
            assetsGrid.Children.Add(CreateAssetToggleCard("ETH", "Ξ", "Ethereum", "ETH / USD • Cripto", "#818CF8"));
            assetsGrid.Children.Add(CreateAssetToggleCard("SOL", "◎", "Solana", "SOL / USD • Cripto", "#C084FC"));
            assetsGrid.Children.Add(CreateAssetToggleCard("NDX", "📈", "Nasdaq 100", "NDX • Índice Tech EE.UU.", "#38BDF8"));
            assetsGrid.Children.Add(CreateAssetToggleCard("SPX", "📊", "S&P 500", "SPX • Índice Mercado EE.UU.", "#FB923C"));
            assetsGrid.Children.Add(CreateAssetToggleCard("MXN", "💵", "Dólar a Peso", "USD / MXN • Divisa", "#34D399"));
            assetsGrid.Children.Add(CreateAssetToggleCard("GOLD", "🥇", "Oro (Gold)", "XAU / USD • Materia Prima", "#FACC15"));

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
        // TAB 2: APARIENCIA Y DISEÑO (LAYOUT, THEME, SLIDERS, DENSITY)
        // =====================================================================
        private UIElement BuildAppearanceTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("🎨 Apariencia y Diseño",
                "Ajusta la estructura, el tema visual, el tamaño y el nivel de detalle del overlay."));

            // 1. Disposición (Layout)
            var layoutCard = CreateSectionCard("📐 Disposición del Widget",
                "Elige cómo se organizan las tarjetas de tus activos en la pantalla.");
            var layoutGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 10, 0, 0) };
            layoutGrid.Children.Add(CreateSelectableCard("Grid", "🔲 Cuadrícula 2x2", "Compacto en 2 columnas", layoutCardButtons, () => overlay.SetLayoutMode("Grid")));
            layoutGrid.Children.Add(CreateSelectableCard("Vertical", "📱 Columna Vertical", "Ideal para bordes laterales", layoutCardButtons, () => overlay.SetLayoutMode("Vertical")));
            layoutGrid.Children.Add(CreateSelectableCard("Horizontal", "📏 Barra Horizontal", "En una sola fila continua", layoutCardButtons, () => overlay.SetLayoutMode("Horizontal")));
            ((StackPanel)layoutCard.Child).Children.Add(layoutGrid);
            stack.Children.Add(layoutCard);

            // 2. Tema Visual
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

            // 3. Tamaño / Escala & Opacidad Sliders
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

            // 4. Opciones de Densidad y Detalles Visuales
            var detailsCard = CreateSectionCard("✨ Nivel de Detalle y Efectos",
                "Oculta o muestra elementos individuales para lograr un aspecto minimalista o completo.");
            var detailsStack = (StackPanel)detailsCard.Child;

            detailsStack.Children.Add(CreateSettingToggleRow(
                "✨ Modo Ultra Minimalista",
                "Muestra únicamente el nombre del activo y su precio, reduciendo el tamaño del widget al mínimo.",
                out swMinimalistTrack, out swMinimalistThumb,
                () => overlay.ToggleMinimalistMode()));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "🟢 Mostrar Iconos de Monedas",
                "Muestra el círculo con el símbolo temático a la izquierda de cada activo.",
                out swIconsTrack, out swIconsThumb,
                () =>
                {
                    overlay.Config.ShowIcons = !overlay.Config.ShowIcons;
                    overlay.RefreshAppearance();
                }));

            detailsStack.Children.Add(CreateSettingToggleRow(
                "📈 Mostrar Variación 24h (%)",
                "Muestra la etiqueta verde/roja con el porcentaje de cambio diario.",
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
        // TAB 3: POSICIÓN EN PANTALLA (INTERACTIVE 3x3 MONITOR MAP)
        // =====================================================================
        private UIElement BuildPositionTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("📍 Posición en Pantalla",
                "Haz clic en cualquier zona del monitor virtual para anclar el overlay al instante, o desbloquéalo para arrastrarlo libremente."));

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
        // TAB 4: SISTEMA, RENDIMIENTO Y ATAJOS (SYSTEM & STARTUP)
        // =====================================================================
        private UIElement BuildSystemTab()
        {
            var scroll = CreateScrollViewer();
            var stack = new StackPanel();

            stack.Children.Add(CreatePageTitle("⚙️ Sistema, Inicio y Atajos",
                "Configura el arranque automático con Windows, la frecuencia de actualización y consulta los atajos globales."));

            // 1. Inicio con Windows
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

            // 2. Intervalo de Actualización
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

            // 3. Atajos de Teclado Globales
            var hotkeysCard = CreateSectionCard("⌨️ Atajos Globales de Teclado",
                "Funcionan en cualquier momento, incluso dentro de juegos o aplicaciones a pantalla completa.");
            var hkStack = (StackPanel)hotkeysCard.Child;
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + M", "Desbloquear / Fijar overlay (Modo Mover y Click-Through)"));
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + D", "Activar / Salir del Modo Dormir (Pantalla Gigante de alto contraste)"));
            hkStack.Children.Add(CreateHotkeyRow("Ctrl + Alt + H", "Mostrar / Ocultar el overlay instantáneamente"));
            stack.Children.Add(hotkeysCard);

            // 4. Utilidades y Mantenimiento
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
        }

        private void SyncUIFromConfig()
        {
            isSyncingUI = true;
            try
            {
                var cfg = overlay.Config;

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
                SetSwitchVisual(swBadgesTrack, swBadgesThumb, !cfg.MinimalistMode && cfg.ShowChangeBadges);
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

                // System & AutoStart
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
            SetLiveLabel("SPX", d.SpxPrice > 0 ? d.SpxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts" : "");
            SetLiveLabel("MXN", d.UsdMxnPrice > 0 ? "$" + d.UsdMxnPrice.ToString("N2", CultureInfo.InvariantCulture) : "");
            SetLiveLabel("GOLD", d.GoldPrice > 0 ? "$" + d.GoldPrice.ToString("N0", CultureInfo.InvariantCulture) : "");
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
