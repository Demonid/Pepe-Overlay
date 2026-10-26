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

namespace MoneyOverlay
{
    public class OverlayConfig
    {
        public double X { get; set; }
        public double Y { get; set; }
        public int IntervalSeconds { get; set; }
        public double Opacity { get; set; }
        public string PepeFormat { get; set; }

        public OverlayConfig()
        {
            X = -1;
            Y = -1;
            IntervalSeconds = 10;
            Opacity = 0.95;
            PepeFormat = "Sig4"; // "Sig4", "Compact", "Dec4", "Micro"
        }
    }

    public class MarketData
    {
        public decimal BtcPrice;
        public decimal BtcChange;
        public decimal PepePrice;
        public decimal PepeChange;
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
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint VK_M = 0x4D;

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
        private IntPtr hwnd;
        private OverlayConfig config;
        private string configPath;

        // UI Elements
        private Border outerBorder;
        private Border moveHeader;
        private System.Windows.Shapes.Ellipse statusDot;
        private TextBlock timeText;

        // Asset Cards
        private TextBlock btcPriceText, btcChangeText;
        private Border btcChangeBadge;

        private TextBlock pepePriceText, pepeChangeText;
        private Border pepeChangeBadge;

        private TextBlock ndxPriceText, ndxChangeText;
        private Border ndxChangeBadge;

        private TextBlock mxnPriceText, mxnChangeText;
        private Border mxnChangeBadge;

        // Tray Icon
        private NotifyIcon trayIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private ToolStripMenuItem lockMenuItem;

        // Timers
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

            // Position
            if (config.X >= 0 && config.Y >= 0)
            {
                this.Left = config.X;
                this.Top = config.Y;
            }
            else
            {
                // Default: Top-Right
                this.Left = SystemParameters.PrimaryScreenWidth - 750;
                this.Top = 25;
            }

            // Enable mouse drag when unlocked
            this.MouseDown += (s, e) =>
            {
                if (!isLocked && e.LeftButton == MouseButtonState.Pressed)
                {
                    this.DragMove();
                    SaveConfig();
                }
            };
        }

        private void BuildUI()
        {
            outerBorder = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 13, 17, 23)), // Obsidian Glass
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 48, 54, 69)),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(12, 8, 14, 8),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 22,
                    ShadowDepth = 4,
                    Opacity = 0.65
                }
            };

            var mainStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Vertical
            };

            // 1. Move Header (Shown only when unlocked)
            moveHeader = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 14, 116, 144)), // Cyan gradient
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed,
                Cursor = System.Windows.Input.Cursors.SizeAll
            };

            var moveHeaderText = new TextBlock
            {
                Text = "🔓 MODO MOVER ACTIVO: Arrastra el overlay para moverlo | Presiona Ctrl+Alt+M para bloquear",
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                TextAlignment = TextAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            moveHeader.Child = moveHeaderText;
            mainStack.Children.Add(moveHeader);

            // 2. Horizontal Data Bar
            var tickerBar = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Status Indicator & Pulse Dot
            var statusPanel = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 10, 0),
                ToolTip = "Punto verde: Conectado y sincronizado. Presiona Ctrl+Alt+M para mover."
            };

            statusDot = new System.Windows.Shapes.Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129)), // Emerald
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(16, 185, 129),
                    BlurRadius = 8,
                    ShadowDepth = 0,
                    Opacity = 0.85
                }
            };
            statusPanel.Children.Add(statusDot);

            timeText = new TextBlock
            {
                Text = "--:--",
                FontSize = 10,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Consolas, Segoe UI")
            };
            statusPanel.Children.Add(timeText);
            tickerBar.Children.Add(statusPanel);

            tickerBar.Children.Add(CreateDivider());

            // 1. Bitcoin Card
            tickerBar.Children.Add(CreateAssetCard("₿", System.Windows.Media.Color.FromRgb(247, 147, 26), "BTC / USD",
                out btcPriceText, out btcChangeText, out btcChangeBadge));

            tickerBar.Children.Add(CreateDivider());

            // 2. Pepe Card (Limitado a 4 digitos)
            tickerBar.Children.Add(CreateAssetCard("🐸", System.Windows.Media.Color.FromRgb(0, 230, 118), "PEPE (4D)",
                out pepePriceText, out pepeChangeText, out pepeChangeBadge));

            tickerBar.Children.Add(CreateDivider());

            // 3. Nasdaq 100 Card
            tickerBar.Children.Add(CreateAssetCard("📈", System.Windows.Media.Color.FromRgb(0, 210, 255), "NASDAQ 100",
                out ndxPriceText, out ndxChangeText, out ndxChangeBadge));

            tickerBar.Children.Add(CreateDivider());

            // 4. USD to MXN Card
            tickerBar.Children.Add(CreateAssetCard("💵", System.Windows.Media.Color.FromRgb(34, 197, 94), "USD / MXN",
                out mxnPriceText, out mxnChangeText, out mxnChangeBadge));

            mainStack.Children.Add(tickerBar);
            outerBorder.Child = mainStack;
            this.Content = outerBorder;
        }

        private UIElement CreateAssetCard(string icon, System.Windows.Media.Color brandColor, string title,
            out TextBlock priceText, out TextBlock changeText, out Border changeBadge)
        {
            var card = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };

            // Brand Icon Circle
            var iconBorder = new Border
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
            card.Children.Add(iconBorder);

            // Info Column: Title + Price
            var textStack = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)), // Slate 400
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            textStack.Children.Add(titleBlock);

            priceText = new TextBlock
            {
                Text = "Cargando...",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 250, 252)), // Slate 50
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            textStack.Children.Add(priceText);
            card.Children.Add(textStack);

            // 24h Change Badge
            changeBadge = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 2, 5, 2),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, 148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center
            };
            changeText = new TextBlock
            {
                Text = "--%",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(148, 163, 184)),
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI")
            };
            changeBadge.Child = changeText;
            card.Children.Add(changeBadge);

            return card;
        }

        private UIElement CreateDivider()
        {
            return new System.Windows.Shapes.Rectangle
            {
                Width = 1,
                Height = 22,
                Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(80, 51, 65, 85)),
                Margin = new Thickness(4, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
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

            // Register Global Hotkey: Ctrl + Alt + M
            bool hotkeyRegistered = RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_M);
            if (!hotkeyRegistered)
            {
                // Fallback: Try Ctrl + Shift + O
                RegisterHotKey(hwnd, HOTKEY_ID, MOD_CONTROL | 0x0004, 0x4F);
            }

            // Apply default Click-Through mode
            ApplyClickThrough(true);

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
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                ToggleLockMode();
                handled = true;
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
            // Set status dot to amber (updating)
            statusDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11)); // Amber
            statusDot.Effect = new DropShadowEffect
            {
                Color = System.Windows.Media.Color.FromRgb(245, 158, 11),
                BlurRadius = 8,
                ShadowDepth = 0,
                Opacity = 0.8
            };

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

            // 1. BTC from Binance (Fallback: CoinGecko)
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

            // 2. PEPE from Binance (Fallback: CoinGecko)
            try
            {
                string pepeJson = HttpGet("https://api.binance.com/api/v3/ticker/24hr?symbol=PEPEUSDT", 4000);
                var pepeObj = jsonSerializer.Deserialize<Dictionary<string, object>>(pepeJson);
                data.PepePrice = decimal.Parse((string)pepeObj["lastPrice"], CultureInfo.InvariantCulture);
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
                    if (pepe.ContainsKey("usd_24h_change"))
                        data.PepeChange = Convert.ToDecimal(pepe["usd_24h_change"], CultureInfo.InvariantCulture);
                }
                catch { }
            }

            // 3. NASDAQ 100 from Yahoo Finance (^NDX, fallback QQQ)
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
                    // Fallback to QQQ ETF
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

            // 4. USD / MXN from Yahoo Finance (Fallback: open.er-api.com)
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

            data.LastUpdate = DateTime.Now;
            data.Success = (data.BtcPrice > 0 || data.NdxPrice > 0 || data.UsdMxnPrice > 0);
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
            if (data.Success)
            {
                // Green pulsing dot
                statusDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(16, 185, 129));
                statusDot.Effect = new DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(16, 185, 129),
                    BlurRadius = 8,
                    ShadowDepth = 0,
                    Opacity = 0.85
                };
                timeText.Text = data.LastUpdate.ToString("HH:mm:ss");

                // 1. BTC
                if (data.BtcPrice > 0)
                {
                    btcPriceText.Text = "$" + data.BtcPrice.ToString("N2", CultureInfo.InvariantCulture);
                    ApplyBadgeChange(btcChangeText, btcChangeBadge, data.BtcChange);
                }

                // 2. PEPE (Limitado a 4 digitos)
                if (data.PepePrice > 0)
                {
                    pepePriceText.Text = FormatPepePrice(data.PepePrice, config.PepeFormat);
                    ApplyBadgeChange(pepeChangeText, pepeChangeBadge, data.PepeChange);
                }

                // 3. NASDAQ 100
                if (data.NdxPrice > 0)
                {
                    ndxPriceText.Text = data.NdxPrice.ToString("N2", CultureInfo.InvariantCulture) + " pts";
                    ApplyBadgeChange(ndxChangeText, ndxChangeBadge, data.NdxChange);
                }

                // 4. USD / MXN
                if (data.UsdMxnPrice > 0)
                {
                    mxnPriceText.Text = "$" + data.UsdMxnPrice.ToString("N2", CultureInfo.InvariantCulture) + " MXN";
                    ApplyBadgeChange(mxnChangeText, mxnChangeBadge, data.UsdMxnChange);
                }
            }
            else
            {
                // Red dot on error
                statusDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
                statusDot.Effect = new DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(239, 68, 68),
                    BlurRadius = 8,
                    ShadowDepth = 0,
                    Opacity = 0.85
                };
            }
        }

        private string FormatPepePrice(decimal price, string mode)
        {
            if (price <= 0) return "$0.0000";
            if (price >= 1) return "$" + price.ToString("N4", CultureInfo.InvariantCulture);

            string s = price.ToString("0.0000000000", CultureInfo.InvariantCulture);
            int dot = s.IndexOf('.');
            if (dot == -1) return "$" + price.ToString(CultureInfo.InvariantCulture);

            string frac = s.Substring(dot + 1);
            int zeros = 0;
            while (zeros < frac.Length && frac[zeros] == '0') zeros++;

            if (mode == "Dec4")
            {
                // Strict 4 decimal places
                return "$" + price.ToString("F4", CultureInfo.InvariantCulture);
            }

            if (mode == "Compact")
            {
                // Subscript zeros + 4 digits: e.g. $0.0₅4261
                string[] subDigits = { "₀", "₁", "₂", "₃", "₄", "₅", "₆", "₇", "₈", "₉" };
                string zeroSub = zeros < 10 ? subDigits[zeros] : zeros.ToString();
                int roundDecimals = zeros + 4;
                decimal rounded = Math.Round(price, roundDecimals);
                string rStr = rounded.ToString("0.0000000000", CultureInfo.InvariantCulture);
                string activeDigits = rStr.Substring(dot + 1 + zeros);
                if (activeDigits.Length > 4) activeDigits = activeDigits.Substring(0, 4);
                return "$0.0" + zeroSub + activeDigits;
            }

            if (mode == "Micro")
            {
                decimal micro = price * 1000000m;
                return micro.ToString("F4", CultureInfo.InvariantCulture) + " µ$";
            }

            // Default: Sig4 (4 significant digits, e.g. $0.000004261)
            int sigDecimals = zeros + 4;
            decimal sigRounded = Math.Round(price, Math.Min(sigDecimals, 12));
            return "$" + sigRounded.ToString("0." + new string('0', sigDecimals), CultureInfo.InvariantCulture);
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

            // Lock / Unlock toggle
            lockMenuItem = new ToolStripMenuItem("🔓 Desbloquear (Mover con el ratón) [Ctrl+Alt+M]", null, (s, e) => ToggleLockMode());
            trayMenu.Items.Add(lockMenuItem);

            trayMenu.Items.Add(new ToolStripSeparator());

            // Presets de Posición
            var posMenu = new ToolStripMenuItem("📍 Posiciones Rápidas");
            posMenu.DropDownItems.Add("Arriba a la Derecha", null, (s, e) => SetPositionPreset("TopRight"));
            posMenu.DropDownItems.Add("Arriba a la Izquierda", null, (s, e) => SetPositionPreset("TopLeft"));
            posMenu.DropDownItems.Add("Arriba al Centro", null, (s, e) => SetPositionPreset("TopCenter"));
            posMenu.DropDownItems.Add("Abajo a la Derecha", null, (s, e) => SetPositionPreset("BottomRight"));
            posMenu.DropDownItems.Add("Abajo a la Izquierda", null, (s, e) => SetPositionPreset("BottomLeft"));
            trayMenu.Items.Add(posMenu);

            // Intervalo de Actualización
            var intervalMenu = new ToolStripMenuItem("⏱️ Intervalo de Actualización");
            intervalMenu.DropDownItems.Add("3 Segundos", null, (s, e) => SetInterval(3));
            intervalMenu.DropDownItems.Add("5 Segundos", null, (s, e) => SetInterval(5));
            intervalMenu.DropDownItems.Add("10 Segundos (Recomendado)", null, (s, e) => SetInterval(10));
            intervalMenu.DropDownItems.Add("30 Segundos", null, (s, e) => SetInterval(30));
            intervalMenu.DropDownItems.Add("60 Segundos", null, (s, e) => SetInterval(60));
            trayMenu.Items.Add(intervalMenu);

            // Formato de Pepe
            var pepeMenu = new ToolStripMenuItem("🐸 Formato Pepe (4 dígitos)");
            pepeMenu.DropDownItems.Add("4 Dígitos Significativos ($0.000004261) [Default]", null, (s, e) => SetPepeFormat("Sig4"));
            pepeMenu.DropDownItems.Add("Notación Compacta Subíndice ($0.0₅4261)", null, (s, e) => SetPepeFormat("Compact"));
            pepeMenu.DropDownItems.Add("4 Decimales Estrictos ($0.0000)", null, (s, e) => SetPepeFormat("Dec4"));
            pepeMenu.DropDownItems.Add("Micro-Dólares (4.2614 µ$)", null, (s, e) => SetPepeFormat("Micro"));
            trayMenu.Items.Add(pepeMenu);

            // Opacidad
            var opacityMenu = new ToolStripMenuItem("🎨 Opacidad");
            opacityMenu.DropDownItems.Add("100% (Sólido)", null, (s, e) => SetOpacity(1.0));
            opacityMenu.DropDownItems.Add("95% (Predeterminado)", null, (s, e) => SetOpacity(0.95));
            opacityMenu.DropDownItems.Add("85% (Translúcido)", null, (s, e) => SetOpacity(0.85));
            opacityMenu.DropDownItems.Add("70% (Discreto)", null, (s, e) => SetOpacity(0.70));
            trayMenu.Items.Add(opacityMenu);

            trayMenu.Items.Add(new ToolStripSeparator());

            // Actualizar Ahora
            trayMenu.Items.Add(new ToolStripMenuItem("🔄 Actualizar Ahora", null, (s, e) => TriggerDataFetch()));

            // Carpeta del Programa
            trayMenu.Items.Add(new ToolStripMenuItem("📁 Abrir Carpeta del Programa", null, (s, e) =>
            {
                System.Diagnostics.Process.Start("explorer.exe", AppDomain.CurrentDomain.BaseDirectory);
            }));

            trayMenu.Items.Add(new ToolStripSeparator());

            // Salir
            trayMenu.Items.Add(new ToolStripMenuItem("❌ Salir", null, (s, e) =>
            {
                SaveConfig();
                System.Windows.Application.Current.Shutdown();
            }));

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
            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;
            double winW = this.ActualWidth > 0 ? this.ActualWidth : 750;
            double winH = this.ActualHeight > 0 ? this.ActualHeight : 45;

            switch (preset)
            {
                case "TopRight":
                    this.Left = screenW - winW - 20;
                    this.Top = 20;
                    break;
                case "TopLeft":
                    this.Left = 20;
                    this.Top = 20;
                    break;
                case "TopCenter":
                    this.Left = (screenW - winW) / 2;
                    this.Top = 20;
                    break;
                case "BottomRight":
                    this.Left = screenW - winW - 20;
                    this.Top = screenH - winH - 60;
                    break;
                case "BottomLeft":
                    this.Left = 20;
                    this.Top = screenH - winH - 60;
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
                    return;
                }
            }
            catch { }
            config = new OverlayConfig();
        }

        private void SaveConfig()
        {
            try
            {
                config.X = this.Left;
                config.Y = this.Top;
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
