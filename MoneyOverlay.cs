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
        public bool ShowBtc { get; set; }
        public bool ShowPepe { get; set; }
        public bool ShowNdx { get; set; }
        public bool ShowUsdMxn { get; set; }
        public double Scale { get; set; }
        public bool SleepMode { get; set; }
        public bool MinimalistMode { get; set; }
        public string PositionPreset { get; set; }
        public bool StartWithWindows { get; set; }

        public OverlayConfig()
        {
            X = -1;
            Y = -1;
            IntervalSeconds = 10;
            Opacity = 0.95;
            PepeFormat = "Digits"; // "Digits", "Sig4", "Compact", "Dec4"
            LayoutMode = "Grid";   // "Grid" (2 columnas), "Vertical", "Horizontal"
            ShowBtc = true;
            ShowPepe = true;
            ShowNdx = true;
            ShowUsdMxn = true;
            Scale = 1.0;
            SleepMode = false;
            MinimalistMode = false;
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
        public DateTime LastUpdate;
        public bool Success;
        public string ErrorMessage;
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
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint VK_M = 0x4D; // M: Mover / Lock
        private const uint VK_D = 0x44; // D: Dormir / Sleep mode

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

        private bool isLocked = true;
        private bool isSleepMode = false;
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

        // Asset Tiles & Controls
        private Border cardBtc;
        private Border btcIcon;
        private TextBlock btcPriceText, btcChangeText;
        private Border btcChangeBadge;

        private Border cardPepe;
        private Border pepeIcon;
        private TextBlock pepePriceText, pepeChangeText;
        private Border pepeChangeBadge;

        private Border cardNdx;
        private Border ndxIcon;
        private TextBlock ndxPriceText, ndxChangeText;
        private Border ndxChangeBadge;

        private Border cardMxn;
        private Border mxnIcon;
        private TextBlock mxnPriceText, mxnChangeText;
        private Border mxnChangeBadge;

        // Tray Icon & Menu Items
        private const string RUN_REGISTRY_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string APP_REGISTRY_NAME = "MoneyOverlay";

        private NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private ToolStripMenuItem lockMenuItem;
        private ToolStripMenuItem sleepMenuItem;
        private ToolStripMenuItem minimalistMenuItem;
        private ToolStripMenuItem autoStartMenuItem;
        private ToolStripMenuItem layoutGridItem;
        private ToolStripMenuItem layoutVerticalItem;
        private ToolStripMenuItem layoutHorizontalItem;
        private ToolStripMenuItem assetBtcItem;
        private ToolStripMenuItem assetPepeItem;
        private ToolStripMenuItem assetNdxItem;
        private ToolStripMenuItem assetMxnItem;

        // Position Preset Menu Items
        private ToolStripMenuItem posTopLeftItem;
        private ToolStripMenuItem posTopCenterItem;
        private ToolStripMenuItem posTopRightItem;
        private ToolStripMenuItem posLeftCenterItem;
        private ToolStripMenuItem posCenterCenterItem;
        private ToolStripMenuItem posRightCenterItem;
        private ToolStripMenuItem posBottomLeftItem;
        private ToolStripMenuItem posBottomCenterItem;
        private ToolStripMenuItem posBottomRightItem;

        // Scale Controls in Tray
        private System.Windows.Forms.TrackBar scaleTrackBar;
        private ToolStripMenuItem scaleLabelItem;

        // Cached Data & Timers
        private MarketData lastMarketData;
        private System.Windows.Threading.DispatcherTimer fetchTimer;
        private System.Windows.Threading.DispatcherTimer keepTopTimer;
        private JavaScriptSerializer jsonSerializer = new JavaScriptSerializer();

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

            // Initial Window Position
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
                // Default: Top-Right within WorkArea (avoiding taskbar)
                this.Left = SystemParameters.WorkArea.Left + Math.Max(16, SystemParameters.WorkArea.Width - 360 - 16);
                this.Top = SystemParameters.WorkArea.Top + 16;
            }

            // Enable mouse drag when unlocked
            this.MouseDown += (s, e) =>
            {
                if (!isLocked && !isSleepMode && e.LeftButton == MouseButtonState.Pressed)
                {
                    this.DragMove();
                    config.PositionPreset = "Custom";
                    config.X = this.Left;
                    config.Y = this.Top;
                    UpdateTrayMenuChecks();
                    SaveConfig();
                }
            };

            // Mouse wheel scaling when unlocked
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
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 13, 17, 23)), // Obsidian Glass
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 48, 54, 69)),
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
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 14, 116, 144)), // Cyan gradient
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 0, 4),
                Visibility = Visibility.Collapsed,
                Cursor = System.Windows.Input.Cursors.SizeAll
            };

            var moveHeaderText = new TextBlock
            {
                Text = "🔓 MODO MOVER | Arrastra para mover • Rueda ratón: tamaño • Ctrl+Alt+M: fijar",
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
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, 79, 70, 229)), // Indigo violet
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 0, 4),
                Visibility = Visibility.Collapsed,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            var sleepHeaderText = new TextBlock
            {
                Text = "🌙 MODO DORMIR (Ver de lejos) | Presiona Ctrl+Alt+D o clic aquí para salir",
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

            // 3. Micro Top Header (Used in Grid & Vertical layouts)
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
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 116, 139)), // Slate 500
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            statusStack.Children.Add(titleLabel);
            DockPanel.SetDock(statusStack, Dock.Left);
            headerRow.Children.Add(statusStack);
            mainStack.Children.Add(headerRow);

            // 4. Create Asset Tiles (Colores temáticos de alto contraste y legibilidad)
            cardBtc = CreateAssetTile("₿", System.Windows.Media.Color.FromRgb(255, 159, 10), "BTC / USD",
                out btcIcon, out btcPriceText, out btcChangeText, out btcChangeBadge);

            cardPepe = CreateAssetTile("🐸", System.Windows.Media.Color.FromRgb(0, 230, 118), "PEPE",
                out pepeIcon, out pepePriceText, out pepeChangeText, out pepeChangeBadge);

            cardNdx = CreateAssetTile("📈", System.Windows.Media.Color.FromRgb(56, 189, 248), "NASDAQ 100",
                out ndxIcon, out ndxPriceText, out ndxChangeText, out ndxChangeBadge);

            cardMxn = CreateAssetTile("💵", System.Windows.Media.Color.FromRgb(52, 211, 153), "USD / MXN",
                out mxnIcon, out mxnPriceText, out mxnChangeText, out mxnChangeBadge);

            // 5. Content Container
            contentContainer = new Border();
            mainStack.Children.Add(contentContainer);

            outerBorder.Child = mainStack;
            this.Content = outerBorder;

            // 6. Apply initial state and render layout
            ApplyMinimalistMode();
            RebuildLayout();
        }

        private Border CreateAssetTile(string icon, System.Windows.Media.Color brandColor, string title,
            out Border iconBorder, out TextBlock priceText, out TextBlock changeText, out Border changeBadge)
        {
            var tile = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(28, 255, 255, 255)), // Glassmorphism subtle tile
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, brandColor.R, brandColor.G, brandColor.B)), // Borde temático sutil
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(3),
                VerticalAlignment = VerticalAlignment.Center
            };

            var dock = new DockPanel { LastChildFill = true };

            // Brand Icon Circle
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

            // 24h Change Badge (Docked Right)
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

            // Info Column: Title + Price (Fills center)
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
                Foreground = new SolidColorBrush(brandColor), // Color temático de cada activo para alta visibilidad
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
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 255)), // Blanco puro de alto contraste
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

        private void RebuildLayout()
        {
            // Collect active cards in fixed order: BTC, PEPE, NASDAQ, USD/MXN
            var activeCards = new List<Border>();
            if (config.ShowBtc) activeCards.Add(cardBtc);
            if (config.ShowPepe) activeCards.Add(cardPepe);
            if (config.ShowNdx) activeCards.Add(cardNdx);
            if (config.ShowUsdMxn) activeCards.Add(cardMxn);

            // Safety fallback
            if (activeCards.Count == 0)
            {
                config.ShowBtc = true;
                activeCards.Add(cardBtc);
            }

            // Detach all cards from whatever previous parent they had
            var allCards = new Border[] { cardBtc, cardPepe, cardNdx, cardMxn };
            for (int i = 0; i < allCards.Length; i++)
            {
                var p = allCards[i].Parent as System.Windows.Controls.Panel;
                if (p != null) p.Children.Remove(allCards[i]);
            }

            ApplyMinimalistMode();

            contentContainer.Child = null;
            string mode = config.LayoutMode ?? "Grid";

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
                hPanel.Children.Add(statusDotInline);

                for (int i = 0; i < activeCards.Count; i++)
                {
                    activeCards[i].MinWidth = config.MinimalistMode ? 80 : 140;
                    hPanel.Children.Add(activeCards[i]);
                }

                contentContainer.Child = hPanel;
            }
            else if (mode == "Vertical")
            {
                headerRow.Visibility = Visibility.Visible;

                var vPanel = new StackPanel
                {
                    Orientation = System.Windows.Controls.Orientation.Vertical,
                    VerticalAlignment = VerticalAlignment.Center
                };

                for (int i = 0; i < activeCards.Count; i++)
                {
                    activeCards[i].MinWidth = config.MinimalistMode ? 90 : 160;
                    vPanel.Children.Add(activeCards[i]);
                }

                contentContainer.Child = vPanel;
            }
            else // Default: "Grid" (2 Columnas)
            {
                headerRow.Visibility = Visibility.Visible;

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
                    card.MinWidth = config.MinimalistMode ? 85 : 150;
                    int r = i / 2;
                    int c = i % 2;
                    System.Windows.Controls.Grid.SetRow(card, r);
                    System.Windows.Controls.Grid.SetColumn(card, c);

                    // If 3 items, the 3rd card spans both columns
                    if (n == 3 && i == 2)
                    {
                        System.Windows.Controls.Grid.SetColumnSpan(card, 2);
                    }

                    grid.Children.Add(card);
                }

                contentContainer.Child = grid;
            }

            // Immediately display cached values if available
            if (lastMarketData != null)
            {
                UpdateUI(lastMarketData);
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

            if (scaleTrackBar != null && !isSleepMode)
            {
                int trackVal = (int)(scale * 100);
                if (trackVal >= scaleTrackBar.Minimum && trackVal <= scaleTrackBar.Maximum)
                {
                    scaleTrackBar.Value = trackVal;
                }
            }

            if (scaleLabelItem != null)
            {
                scaleLabelItem.Text = "Escala: " + (int)(scale * 100) + "%";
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
                // 1. Save pre-sleep state
                preSleepX = this.Left;
                preSleepY = this.Top;
                preSleepScale = config.Scale;
                preSleepLayout = config.LayoutMode ?? "Grid";
                preSleepMinimalist = config.MinimalistMode;

                // 2. Clear edge constraints so window has full room to measure and expand
                this.Left = 0;
                this.Top = 0;

                // 3. For sleep mode, switch to Grid layout (2 balanced columns) and full badges
                config.LayoutMode = "Grid";
                config.MinimalistMode = false;
                ApplyMinimalistMode();

                sleepHeader.Visibility = Visibility.Visible;
                outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(248, 8, 10, 15)); // Deep OLED dark
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, 99, 102, 241)); // Soft Indigo glow

                RebuildLayout();

                // 4. Measure base dimensions cleanly at 1.0 scale
                scaleTransform.ScaleX = 1.0;
                scaleTransform.ScaleY = 1.0;
                outerBorder.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

                double baseW = outerBorder.DesiredSize.Width > 0 ? outerBorder.DesiredSize.Width : 350;
                double baseH = outerBorder.DesiredSize.Height > 0 ? outerBorder.DesiredSize.Height : 220;

                double screenW = SystemParameters.PrimaryScreenWidth;
                double screenH = SystemParameters.PrimaryScreenHeight;

                // 5. Calculate giant scale to comfortably fill the screen
                double fitScaleW = (screenW * 0.82) / baseW;
                double fitScaleH = (screenH * 0.78) / baseH;
                double giantScale = Math.Min(fitScaleW, fitScaleH);
                giantScale = Math.Max(1.6, Math.Min(giantScale, 5.0));

                ApplyScale(giantScale);

                // 6. Center window immediately
                outerBorder.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                this.UpdateLayout();

                double scaledW = outerBorder.DesiredSize.Width > 0 ? outerBorder.DesiredSize.Width : this.ActualWidth;
                double scaledH = outerBorder.DesiredSize.Height > 0 ? outerBorder.DesiredSize.Height : this.ActualHeight;

                this.Left = Math.Max(0, (screenW - scaledW) / 2);
                this.Top = Math.Max(0, (screenH - scaledH) / 2);

                // 7. Verify center on dispatcher loaded
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(CenterSleepWindow));
            }
            else
            {
                // Restore pre-sleep UI
                sleepHeader.Visibility = Visibility.Collapsed;
                outerBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 13, 17, 23));
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 48, 54, 69));

                config.LayoutMode = preSleepLayout;
                config.MinimalistMode = preSleepMinimalist;
                ApplyMinimalistMode();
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

            if (sleepMenuItem != null)
            {
                sleepMenuItem.Checked = isSleepMode;
            }
            SaveConfig();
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

        public void ToggleMinimalistMode()
        {
            config.MinimalistMode = !config.MinimalistMode;
            ApplyMinimalistMode();
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
        }

        private void ApplyMinimalistMode()
        {
            var vis = config.MinimalistMode ? Visibility.Collapsed : Visibility.Visible;
            if (btcIcon != null) btcIcon.Visibility = vis;
            if (pepeIcon != null) pepeIcon.Visibility = vis;
            if (ndxIcon != null) ndxIcon.Visibility = vis;
            if (mxnIcon != null) mxnIcon.Visibility = vis;

            if (btcChangeBadge != null) btcChangeBadge.Visibility = vis;
            if (pepeChangeBadge != null) pepeChangeBadge.Visibility = vis;
            if (ndxChangeBadge != null) ndxChangeBadge.Visibility = vis;
            if (mxnChangeBadge != null) mxnChangeBadge.Visibility = vis;

            if (minimalistMenuItem != null)
            {
                minimalistMenuItem.Checked = config.MinimalistMode;
            }
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            hwnd = new WindowInteropHelper(this).Handle;

            // Register Window Message Hook for Hotkeys
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(HwndHook);
            }

            // Register Global Hotkeys:
            // 1. Ctrl + Alt + M (Move / Lock)
            bool mRegistered = RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_M);
            if (!mRegistered)
            {
                RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | 0x0004, 0x4F); // Fallback: Ctrl+Shift+O
            }

            // 2. Ctrl + Alt + D (Sleep Mode)
            RegisterHotKey(hwnd, HOTKEY_SLEEP_ID, MOD_CONTROL | MOD_ALT, VK_D);

            // Apply default Click-Through mode
            ApplyClickThrough(true);

            // Position overlay based on selected preset
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));

            // Keep on top periodic check
            keepTopTimer = new System.Windows.Threading.DispatcherTimer();
            keepTopTimer.Interval = TimeSpan.FromSeconds(3);
            keepTopTimer.Tick += (s, ev) =>
            {
                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            };
            keepTopTimer.Start();

            // Background Data Fetch Timer
            fetchTimer = new System.Windows.Threading.DispatcherTimer();
            fetchTimer.Interval = TimeSpan.FromSeconds(config.IntervalSeconds);
            fetchTimer.Tick += (s, ev) => TriggerDataFetch();
            fetchTimer.Start();

            // Immediate first fetch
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
            }
            return IntPtr.Zero;
        }

        public void ApplyClickThrough(bool locked)
        {
            isLocked = locked;
            int style = GetWindowLong(hwnd, GWL_EXSTYLE);

            if (isLocked)
            {
                // Enable click-through
                SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW);
                moveHeader.Visibility = Visibility.Collapsed;
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 48, 54, 69));
                outerBorder.Cursor = System.Windows.Input.Cursors.Arrow;
                if (lockMenuItem != null)
                {
                    lockMenuItem.Text = "🔓 Desbloquear (Mover con el ratón) [Ctrl+Alt+M]";
                }
                SaveConfig();
            }
            else
            {
                // Disable click-through (Allow moving with mouse)
                SetWindowLong(hwnd, GWL_EXSTYLE, (style & ~WS_EX_TRANSPARENT) | WS_EX_LAYERED | WS_EX_TOOLWINDOW);
                moveHeader.Visibility = Visibility.Visible;
                outerBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 229, 255)); // Bright Cyan Glow
                outerBorder.Cursor = System.Windows.Input.Cursors.SizeAll;
                if (lockMenuItem != null)
                {
                    lockMenuItem.Text = "🔒 Bloquear (Click-through) [Ctrl+Alt+M]";
                }
            }
        }

        public void ToggleLockMode()
        {
            ApplyClickThrough(!isLocked);
        }

        #region Data Fetching
        private void TriggerDataFetch()
        {
            SetStatusColor(System.Windows.Media.Color.FromRgb(245, 158, 11), "Actualizando cotizaciones...");

            ThreadPool.QueueUserWorkItem(state =>
            {
                var data = FetchAllMarketData();
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    UpdateUI(data);
                }));
            });
        }

        private MarketData FetchAllMarketData()
        {
            var data = new MarketData();
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2

            // 1. BTC (only if enabled)
            if (config.ShowBtc)
            {
                try
                {
                    string btcJson = HttpGet("https://api.binance.com/api/v3/ticker/24hr?symbol=BTCUSDT", 4000);
                    var btcObj = jsonSerializer.Deserialize<Dictionary<string, object>>(btcJson);
                    data.BtcPrice = decimal.Parse((string)btcObj["lastPrice"], CultureInfo.InvariantCulture);
                    data.BtcChange = decimal.Parse((string)btcObj["priceChangePercent"], CultureInfo.InvariantCulture);
                }
                catch
                {
                    try
                    {
                        string cgJson = HttpGet("https://api.coingecko.com/api/v3/simple/price?ids=bitcoin&vs_currencies=usd&include_24hr_change=true", 4000);
                        var cgObj = jsonSerializer.Deserialize<Dictionary<string, object>>(cgJson);
                        var btc = (Dictionary<string, object>)cgObj["bitcoin"];
                        data.BtcPrice = Convert.ToDecimal(btc["usd"], CultureInfo.InvariantCulture);
                        if (btc.ContainsKey("usd_24h_change"))
                            data.BtcChange = Convert.ToDecimal(btc["usd_24h_change"], CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
            }

            // 2. PEPE (only if enabled)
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

            // 3. NASDAQ 100 (only if enabled)
            if (config.ShowNdx)
            {
                try
                {
                    string ndxJson = HttpGet("https://query1.finance.yahoo.com/v8/finance/chart/%5ENDX?interval=1d", 4500);
                    var ndxObj = jsonSerializer.Deserialize<Dictionary<string, object>>(ndxJson);
                    var chart = (Dictionary<string, object>)ndxObj["chart"];
                    var results = (ArrayList)chart["result"];
                    var meta = (Dictionary<string, object>)((Dictionary<string, object>)results[0])["meta"];
                    data.NdxPrice = Convert.ToDecimal(meta["regularMarketPrice"], CultureInfo.InvariantCulture);

                    if (meta.ContainsKey("regularMarketChangePercent") && meta["regularMarketChangePercent"] != null)
                    {
                        data.NdxChange = Convert.ToDecimal(meta["regularMarketChangePercent"], CultureInfo.InvariantCulture);
                    }
                    else if (meta.ContainsKey("chartPreviousClose") && meta["chartPreviousClose"] != null)
                    {
                        decimal prev = Convert.ToDecimal(meta["chartPreviousClose"], CultureInfo.InvariantCulture);
                        if (prev > 0)
                            data.NdxChange = ((data.NdxPrice - prev) / prev) * 100m;
                    }
                }
                catch
                {
                    try
                    {
                        string qqqJson = HttpGet("https://query1.finance.yahoo.com/v8/finance/chart/QQQ?interval=1d", 4500);
                        var qqqObj = jsonSerializer.Deserialize<Dictionary<string, object>>(qqqJson);
                        var chart = (Dictionary<string, object>)qqqObj["chart"];
                        var results = (ArrayList)chart["result"];
                        var meta = (Dictionary<string, object>)((Dictionary<string, object>)results[0])["meta"];
                        data.NdxPrice = Convert.ToDecimal(meta["regularMarketPrice"], CultureInfo.InvariantCulture);
                        if (meta.ContainsKey("chartPreviousClose") && meta["chartPreviousClose"] != null)
                        {
                            decimal prev = Convert.ToDecimal(meta["chartPreviousClose"], CultureInfo.InvariantCulture);
                            if (prev > 0)
                                data.NdxChange = ((data.NdxPrice - prev) / prev) * 100m;
                        }
                    }
                    catch { }
                }
            }

            // 4. USD / MXN (only if enabled)
            if (config.ShowUsdMxn)
            {
                try
                {
                    string mxnJson = HttpGet("https://query1.finance.yahoo.com/v8/finance/chart/USDMXN=X?interval=1d", 4500);
                    var mxnObj = jsonSerializer.Deserialize<Dictionary<string, object>>(mxnJson);
                    var chart = (Dictionary<string, object>)mxnObj["chart"];
                    var results = (ArrayList)chart["result"];
                    var meta = (Dictionary<string, object>)((Dictionary<string, object>)results[0])["meta"];
                    data.UsdMxnPrice = Convert.ToDecimal(meta["regularMarketPrice"], CultureInfo.InvariantCulture);

                    if (meta.ContainsKey("regularMarketChangePercent") && meta["regularMarketChangePercent"] != null)
                    {
                        data.UsdMxnChange = Convert.ToDecimal(meta["regularMarketChangePercent"], CultureInfo.InvariantCulture);
                    }
                    else if (meta.ContainsKey("chartPreviousClose") && meta["chartPreviousClose"] != null)
                    {
                        decimal prev = Convert.ToDecimal(meta["chartPreviousClose"], CultureInfo.InvariantCulture);
                        if (prev > 0)
                            data.UsdMxnChange = ((data.UsdMxnPrice - prev) / prev) * 100m;
                    }
                }
                catch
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

            data.LastUpdate = DateTime.Now;
            data.Success = ((config.ShowBtc && data.BtcPrice > 0) ||
                            (config.ShowPepe && data.PepePrice > 0) ||
                            (config.ShowNdx && data.NdxPrice > 0) ||
                            (config.ShowUsdMxn && data.UsdMxnPrice > 0));
            return data;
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

        private void UpdateUI(MarketData data)
        {
            lastMarketData = data;
            if (data == null) return;

            if (data.Success)
            {
                SetStatusColor(System.Windows.Media.Color.FromRgb(16, 185, 129),
                    "Última actualización: " + data.LastUpdate.ToString("HH:mm:ss") + " | Ctrl+Alt+M: mover | Ctrl+Alt+D: dormir");

                // 1. BTC (Sin decimales)
                if (config.ShowBtc && data.BtcPrice > 0)
                {
                    btcPriceText.Text = "$" + data.BtcPrice.ToString("N0", CultureInfo.InvariantCulture);
                    ApplyBadgeChange(btcChangeText, btcChangeBadge, data.BtcChange);
                }

                // 2. PEPE (Últimos dígitos activos)
                if (config.ShowPepe && data.PepePrice > 0)
                {
                    pepePriceText.Text = FormatPepePrice(data.PepePrice, data.PepeRawString, config.PepeFormat);
                    ApplyBadgeChange(pepeChangeText, pepeChangeBadge, data.PepeChange);
                }

                // 3. NASDAQ 100 (Sin decimales)
                if (config.ShowNdx && data.NdxPrice > 0)
                {
                    ndxPriceText.Text = data.NdxPrice.ToString("N0", CultureInfo.InvariantCulture) + " pts";
                    ApplyBadgeChange(ndxChangeText, ndxChangeBadge, data.NdxChange);
                }

                // 4. USD / MXN
                if (config.ShowUsdMxn && data.UsdMxnPrice > 0)
                {
                    mxnPriceText.Text = "$" + data.UsdMxnPrice.ToString("N2", CultureInfo.InvariantCulture) + " MXN";
                    ApplyBadgeChange(mxnChangeText, mxnChangeBadge, data.UsdMxnChange);
                }
            }
            else
            {
                SetStatusColor(System.Windows.Media.Color.FromRgb(239, 68, 68),
                    "Error al sincronizar datos. Reintentando...");
            }
        }

        private string FormatPepePrice(decimal price, string rawString, string mode)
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

            // Default: "Digits" (ej. si precio es 0.0000427 -> 427, si sube a 0.00001427 -> 1427)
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
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(34, 197, 94)); // Emerald Green
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 34, 197, 94));
            }
            else if (change < 0)
            {
                textBlock.Text = "▼ " + change.ToString("F2", CultureInfo.InvariantCulture) + "%";
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68)); // Red
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, 239, 68, 68));
            }
            else
            {
                textBlock.Text = "  0.00%";
                textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)); // Slate
                badgeBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 148, 163, 184));
            }
        }
        #endregion

        #region Tray Icon & Menu
        private void InitializeTray()
        {
            trayMenu = new System.Windows.Forms.ContextMenuStrip();

            // 1. Lock / Unlock toggle
            lockMenuItem = new ToolStripMenuItem("🔓 Desbloquear (Mover con el ratón) [Ctrl+Alt+M]", null, (s, e) => ToggleLockMode());
            trayMenu.Items.Add(lockMenuItem);

            // 2. Sleep Mode Toggle
            sleepMenuItem = new ToolStripMenuItem("🌙 Modo Dormir (Pantalla Gigante) [Ctrl+Alt+D]", null, (s, e) => ToggleSleepMode());
            trayMenu.Items.Add(sleepMenuItem);

            // 3. Minimalist Mode Toggle
            minimalistMenuItem = new ToolStripMenuItem("✨ Modo Minimalista (Solo nombre y precio)", null, (s, e) => ToggleMinimalistMode());
            trayMenu.Items.Add(minimalistMenuItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            // 4. Control de Tamaño y Escala (Slider tipo volumen + Presets)
            var scaleMenu = new ToolStripMenuItem("🔍 Tamaño / Escala");
            scaleLabelItem = new ToolStripMenuItem("Escala: " + (int)(config.Scale * 100) + "%") { Enabled = false };
            scaleMenu.DropDownItems.Add(scaleLabelItem);

            scaleTrackBar = new System.Windows.Forms.TrackBar
            {
                Minimum = 60,
                Maximum = 250,
                TickFrequency = 20,
                TickStyle = System.Windows.Forms.TickStyle.None,
                SmallChange = 5,
                LargeChange = 20,
                Width = 150,
                Height = 24,
                AutoSize = false,
                Value = Math.Max(60, Math.Min(250, (int)(config.Scale * 100)))
            };
            scaleTrackBar.Scroll += (s, e) =>
            {
                SetScale(scaleTrackBar.Value / 100.0, false);
            };
            scaleTrackBar.MouseUp += (s, e) =>
            {
                SaveConfig();
            };

            var trackHost = new ToolStripControlHost(scaleTrackBar);
            scaleMenu.DropDownItems.Add(trackHost);
            scaleMenu.DropDownItems.Add(new ToolStripSeparator());

            scaleMenu.DropDownItems.Add("75% (Mini)", null, (s, e) => SetScale(0.75));
            scaleMenu.DropDownItems.Add("90% (Compacto)", null, (s, e) => SetScale(0.90));
            scaleMenu.DropDownItems.Add("100% (Normal)", null, (s, e) => SetScale(1.00));
            scaleMenu.DropDownItems.Add("125% (Medio)", null, (s, e) => SetScale(1.25));
            scaleMenu.DropDownItems.Add("150% (Grande)", null, (s, e) => SetScale(1.50));
            scaleMenu.DropDownItems.Add("200% (Extra Grande)", null, (s, e) => SetScale(2.00));
            trayMenu.Items.Add(scaleMenu);

            // 5. Disposición del Overlay
            var layoutMenu = new ToolStripMenuItem("📐 Disposición del Overlay");
            layoutGridItem = new ToolStripMenuItem("🔲 Cuadrícula (2 Columnas) [Predeterminado]", null, (s, e) => SetLayoutMode("Grid"));
            layoutVerticalItem = new ToolStripMenuItem("📱 Vertical (Columna)", null, (s, e) => SetLayoutMode("Vertical"));
            layoutHorizontalItem = new ToolStripMenuItem("📏 Horizontal (Barra)", null, (s, e) => SetLayoutMode("Horizontal"));
            layoutMenu.DropDownItems.Add(layoutGridItem);
            layoutMenu.DropDownItems.Add(layoutVerticalItem);
            layoutMenu.DropDownItems.Add(layoutHorizontalItem);
            trayMenu.Items.Add(layoutMenu);

            // 6. Monedas / Activos Visibles
            var assetsMenu = new ToolStripMenuItem("👁️ Monedas / Activos Visibles");
            assetBtcItem = new ToolStripMenuItem("₿ Bitcoin (BTC)", null, (s, e) => ToggleAssetVisibility("BTC"));
            assetPepeItem = new ToolStripMenuItem("🐸 Pepe (PEPE)", null, (s, e) => ToggleAssetVisibility("PEPE"));
            assetNdxItem = new ToolStripMenuItem("📈 Nasdaq 100 (NDX)", null, (s, e) => ToggleAssetVisibility("NDX"));
            assetMxnItem = new ToolStripMenuItem("💵 Dólar a Peso (USD/MXN)", null, (s, e) => ToggleAssetVisibility("MXN"));
            assetsMenu.DropDownItems.Add(assetBtcItem);
            assetsMenu.DropDownItems.Add(assetPepeItem);
            assetsMenu.DropDownItems.Add(assetNdxItem);
            assetsMenu.DropDownItems.Add(assetMxnItem);
            trayMenu.Items.Add(assetsMenu);

            trayMenu.Items.Add(new ToolStripSeparator());

            // 7. Presets de Posición (Cuadrícula completa 3x3)
            var posMenu = new ToolStripMenuItem("📍 Posiciones Rápidas");
            posTopLeftItem = new ToolStripMenuItem("Arriba a la Izquierda", null, (s, e) => SetPositionPreset("TopLeft"));
            posTopCenterItem = new ToolStripMenuItem("Arriba al Centro", null, (s, e) => SetPositionPreset("TopCenter"));
            posTopRightItem = new ToolStripMenuItem("Arriba a la Derecha", null, (s, e) => SetPositionPreset("TopRight"));
            posLeftCenterItem = new ToolStripMenuItem("Centro a la Izquierda", null, (s, e) => SetPositionPreset("LeftCenter"));
            posCenterCenterItem = new ToolStripMenuItem("Centro de Pantalla (Total)", null, (s, e) => SetPositionPreset("CenterCenter"));
            posRightCenterItem = new ToolStripMenuItem("Centro a la Derecha", null, (s, e) => SetPositionPreset("RightCenter"));
            posBottomLeftItem = new ToolStripMenuItem("Abajo a la Izquierda", null, (s, e) => SetPositionPreset("BottomLeft"));
            posBottomCenterItem = new ToolStripMenuItem("Abajo al Centro", null, (s, e) => SetPositionPreset("BottomCenter"));
            posBottomRightItem = new ToolStripMenuItem("Abajo a la Derecha", null, (s, e) => SetPositionPreset("BottomRight"));

            posMenu.DropDownItems.Add(posTopLeftItem);
            posMenu.DropDownItems.Add(posTopCenterItem);
            posMenu.DropDownItems.Add(posTopRightItem);
            posMenu.DropDownItems.Add(new ToolStripSeparator());
            posMenu.DropDownItems.Add(posLeftCenterItem);
            posMenu.DropDownItems.Add(posCenterCenterItem);
            posMenu.DropDownItems.Add(posRightCenterItem);
            posMenu.DropDownItems.Add(new ToolStripSeparator());
            posMenu.DropDownItems.Add(posBottomLeftItem);
            posMenu.DropDownItems.Add(posBottomCenterItem);
            posMenu.DropDownItems.Add(posBottomRightItem);
            trayMenu.Items.Add(posMenu);

            // 8. Intervalo de Actualización
            var intervalMenu = new ToolStripMenuItem("⏱️ Intervalo de Actualización");
            intervalMenu.DropDownItems.Add("3 Segundos", null, (s, e) => SetInterval(3));
            intervalMenu.DropDownItems.Add("5 Segundos", null, (s, e) => SetInterval(5));
            intervalMenu.DropDownItems.Add("10 Segundos (Recomendado)", null, (s, e) => SetInterval(10));
            intervalMenu.DropDownItems.Add("30 Segundos", null, (s, e) => SetInterval(30));
            intervalMenu.DropDownItems.Add("60 Segundos", null, (s, e) => SetInterval(60));
            trayMenu.Items.Add(intervalMenu);

            // 9. Formato de Pepe
            var pepeMenu = new ToolStripMenuItem("🐸 Formato de Pepe");
            pepeMenu.DropDownItems.Add("Solo Dígitos Activos (ej. 427 / 1427) [Predeterminado]", null, (s, e) => SetPepeFormat("Digits"));
            pepeMenu.DropDownItems.Add("4 Dígitos Significativos ($0.00000427)", null, (s, e) => SetPepeFormat("Sig4"));
            pepeMenu.DropDownItems.Add("Notación Compacta Subíndice ($0.0₅427)", null, (s, e) => SetPepeFormat("Compact"));
            pepeMenu.DropDownItems.Add("4 Decimales Estrictos ($0.0000)", null, (s, e) => SetPepeFormat("Dec4"));
            trayMenu.Items.Add(pepeMenu);

            // 10. Opacidad
            var opacityMenu = new ToolStripMenuItem("🎨 Opacidad");
            opacityMenu.DropDownItems.Add("100% (Sólido)", null, (s, e) => SetOpacity(1.0));
            opacityMenu.DropDownItems.Add("95% (Predeterminado)", null, (s, e) => SetOpacity(0.95));
            opacityMenu.DropDownItems.Add("85% (Translúcido)", null, (s, e) => SetOpacity(0.85));
            opacityMenu.DropDownItems.Add("70% (Discreto)", null, (s, e) => SetOpacity(0.70));
            trayMenu.Items.Add(opacityMenu);

            trayMenu.Items.Add(new ToolStripSeparator());

            // 11. Actualizar Ahora
            trayMenu.Items.Add(new ToolStripMenuItem("🔄 Actualizar Ahora", null, (s, e) => TriggerDataFetch()));

            // 12. Iniciar automáticamente con Windows
            autoStartMenuItem = new ToolStripMenuItem("🚀 Iniciar automáticamente con Windows", null, (s, e) => ToggleAutoStart());
            trayMenu.Items.Add(autoStartMenuItem);

            // 13. Carpeta del Programa
            trayMenu.Items.Add(new ToolStripMenuItem("📁 Abrir Carpeta del Programa", null, (s, e) =>
            {
                System.Diagnostics.Process.Start("explorer.exe", AppDomain.CurrentDomain.BaseDirectory);
            }));

            trayMenu.Items.Add(new ToolStripSeparator());

            // 14. Salir
            trayMenu.Items.Add(new ToolStripMenuItem("❌ Salir", null, (s, e) =>
            {
                SaveConfig();
                System.Windows.Application.Current.Shutdown();
            }));

            // Sync menu checkmarks
            UpdateTrayMenuChecks();

            // Generate custom Tray Icon dynamically
            trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(),
                ContextMenuStrip = trayMenu,
                Text = "Money Overlay (BTC, PEPE, NASDAQ, MXN) - Click-Through Activo",
                Visible = true
            };

            trayIcon.DoubleClick += (s, e) => ToggleLockMode();
        }

        private void SetLayoutMode(string mode)
        {
            config.LayoutMode = mode;
            UpdateTrayMenuChecks();
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();
        }

        private void ToggleAssetVisibility(string assetKey)
        {
            int visibleCount = 0;
            if (config.ShowBtc) visibleCount++;
            if (config.ShowPepe) visibleCount++;
            if (config.ShowNdx) visibleCount++;
            if (config.ShowUsdMxn) visibleCount++;

            bool turningOn = false;

            if (assetKey == "BTC")
            {
                if (config.ShowBtc && visibleCount <= 1)
                {
                    System.Windows.Forms.MessageBox.Show(
                        "Debes mantener al menos una moneda visible en el overlay.",
                        "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                config.ShowBtc = !config.ShowBtc;
                turningOn = config.ShowBtc;
            }
            else if (assetKey == "PEPE")
            {
                if (config.ShowPepe && visibleCount <= 1)
                {
                    System.Windows.Forms.MessageBox.Show(
                        "Debes mantener al menos una moneda visible en el overlay.",
                        "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                config.ShowPepe = !config.ShowPepe;
                turningOn = config.ShowPepe;
            }
            else if (assetKey == "NDX")
            {
                if (config.ShowNdx && visibleCount <= 1)
                {
                    System.Windows.Forms.MessageBox.Show(
                        "Debes mantener al menos una moneda visible en el overlay.",
                        "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                config.ShowNdx = !config.ShowNdx;
                turningOn = config.ShowNdx;
            }
            else if (assetKey == "MXN")
            {
                if (config.ShowUsdMxn && visibleCount <= 1)
                {
                    System.Windows.Forms.MessageBox.Show(
                        "Debes mantener al menos una moneda visible en el overlay.",
                        "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                config.ShowUsdMxn = !config.ShowUsdMxn;
                turningOn = config.ShowUsdMxn;
            }

            UpdateTrayMenuChecks();
            RebuildLayout();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
            SaveConfig();

            if (turningOn)
            {
                TriggerDataFetch();
            }
        }

        private void UpdateTrayMenuChecks()
        {
            string mode = config.LayoutMode ?? "Grid";
            if (layoutGridItem != null) layoutGridItem.Checked = (mode == "Grid");
            if (layoutVerticalItem != null) layoutVerticalItem.Checked = (mode == "Vertical");
            if (layoutHorizontalItem != null) layoutHorizontalItem.Checked = (mode == "Horizontal");

            if (assetBtcItem != null) assetBtcItem.Checked = config.ShowBtc;
            if (assetPepeItem != null) assetPepeItem.Checked = config.ShowPepe;
            if (assetNdxItem != null) assetNdxItem.Checked = config.ShowNdx;
            if (assetMxnItem != null) assetMxnItem.Checked = config.ShowUsdMxn;
            if (sleepMenuItem != null) sleepMenuItem.Checked = isSleepMode;
            if (minimalistMenuItem != null) minimalistMenuItem.Checked = config.MinimalistMode;
            if (autoStartMenuItem != null) autoStartMenuItem.Checked = IsStartWithWindowsEnabled();

            string pos = config.PositionPreset ?? "TopRight";
            if (posTopLeftItem != null) posTopLeftItem.Checked = (pos == "TopLeft");
            if (posTopCenterItem != null) posTopCenterItem.Checked = (pos == "TopCenter");
            if (posTopRightItem != null) posTopRightItem.Checked = (pos == "TopRight");
            if (posLeftCenterItem != null) posLeftCenterItem.Checked = (pos == "LeftCenter");
            if (posCenterCenterItem != null) posCenterCenterItem.Checked = (pos == "CenterCenter");
            if (posRightCenterItem != null) posRightCenterItem.Checked = (pos == "RightCenter");
            if (posBottomLeftItem != null) posBottomLeftItem.Checked = (pos == "BottomLeft");
            if (posBottomCenterItem != null) posBottomCenterItem.Checked = (pos == "BottomCenter");
            if (posBottomRightItem != null) posBottomRightItem.Checked = (pos == "BottomRight");
        }

        private System.Drawing.Icon CreateTrayIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    // Green emerald circle
                    g.FillEllipse(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(16, 185, 129)), 2, 2, 28, 28);
                    using (var font = new System.Drawing.Font("Segoe UI", 16, System.Drawing.FontStyle.Bold))
                    {
                        g.DrawString("$", font, System.Drawing.Brushes.White, new PointF(6, 1));
                    }
                }
                return System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void SetPositionPreset(string preset)
        {
            config.PositionPreset = preset;
            UpdateTrayMenuChecks();
            RepositionWindow();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(RepositionWindow));
        }

        private void RepositionWindow()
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

        private void SetInterval(int seconds)
        {
            config.IntervalSeconds = seconds;
            fetchTimer.Interval = TimeSpan.FromSeconds(seconds);
            SaveConfig();
        }

        private void SetPepeFormat(string mode)
        {
            config.PepeFormat = mode;
            TriggerDataFetch();
            SaveConfig();
        }

        private void SetOpacity(double op)
        {
            config.Opacity = op;
            this.Opacity = op;
            SaveConfig();
        }

        private bool IsStartWithWindowsEnabled()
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

        private void SetStartWithWindows(bool enable, bool save = true)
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

                // Si se desactiva, eliminar también cualquier acceso directo previo en la carpeta Inicio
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
                UpdateTrayMenuChecks();
                if (save)
                {
                    SaveConfig();
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(
                    "No se pudo cambiar la configuración de inicio automático:\n" + ex.Message,
                    "Money Overlay", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ToggleAutoStart()
        {
            bool newState = !IsStartWithWindowsEnabled();
            SetStartWithWindows(newState, true);

            if (trayIcon != null)
            {
                trayIcon.ShowBalloonTip(
                    2500,
                    "Money Overlay",
                    newState
                        ? "✅ Se iniciará automáticamente junto con Windows."
                        : "❌ Inicio automático con Windows desactivado.",
                    ToolTipIcon.Info);
            }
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
                    if (config.Scale < 0.4 || config.Scale > 3.0) config.Scale = 1.0;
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
                    if (!config.ShowBtc && !config.ShowPepe && !config.ShowNdx && !config.ShowUsdMxn)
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

        private void SaveConfig()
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
            }
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
        }
        #endregion
    }

    public class App : System.Windows.Application
    {
        [STAThread]
        public static void Main()
        {
            // Single instance check
            bool createdNew;
            using (var mutex = new Mutex(true, "MoneyOverlay_Global_Mutex_9988", out createdNew))
            {
                if (!createdNew)
                {
                    System.Windows.Forms.MessageBox.Show(
                        "Money Overlay ya se encuentra en ejecución.\nBusca el icono verde de '$' en la bandeja del sistema (cerca del reloj).",
                        "Money Overlay",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var app = new App();
                var window = new OverlayWindow();
                app.Run(window);
            }
        }
    }
}
