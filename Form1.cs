using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web;

namespace Dictionary
{
    public partial class Form1 : Form
    {
        private AddWord addWordWindow;
        // 定义剪贴板更新消息常量
        private const int WM_CLIPBOARDUPDATE = 0x031D;

        // 添加剪贴板格式监听器API
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        // 移除剪贴板格式监听器API
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        // 全局鼠标钩子相关常量
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_MOUSEMOVE = 0x0200;

        // 鼠标钩子相关API声明
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        // 发送按键API
        [DllImport("user32.dll", SetLastError = true)]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        // 窗口相关API
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr WindowFromPoint(Point lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        // 鼠标钩子回调函数委托
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        // 定义鼠标输入结构
        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public Point pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        // 键盘按键常量
        private const byte VK_CONTROL = 0x11;
        private const byte VK_C = 0x43;
        private const uint KEYEVENTF_KEYDOWN = 0x0;
        private const uint KEYEVENTF_KEYUP = 0x2;

        // 钩子相关变量
        private IntPtr mouseHookId = IntPtr.Zero;
        private bool isDragging = false;
        private Point dragStartPos = Point.Empty;
        private LowLevelMouseProc mouseProc;

        // 剪贴板监听控制标志
        private bool isClipboardListeningEnabled = true;
        private bool isFollowMouseEnabled = true;
        private ToolStripMenuItem 暂停取词ToolStripMenuItem;
        private NotifyIcon notifyIcon1;
        private ContextMenuStrip contextMenuStrip1;

        // 双击检测相关变量
        private int clickCount = 0;
        private System.Windows.Forms.Timer doubleClickTimer = new System.Windows.Forms.Timer();
        private Point lastClickPos = Point.Empty;
        private const int DOUBLE_CLICK_TIME = 500; // 双击时间阈值（毫秒）
        private const int DOUBLE_CLICK_DISTANCE = 10; // 双击位置距离阈值（像素）

        // 鼠标跟踪相关变量（已移除鼠标移动最小化功能）

        public Form1()
        {
            InitializeComponent();
            // 初始化托盘图标
            InitializeNotifyIcon();
            // 设置浏览器为手机浏览模式
            SetupMobileBrowser();

            // 注册剪贴板格式监听器
            this.Load += (sender, e) => AddClipboardFormatListener(this.Handle);
            // 在窗口关闭时移除监听器
            this.FormClosed += (sender, e) => RemoveClipboardFormatListener(this.Handle);

            // 安装全局鼠标钩子
            this.Load += (sender, e) => InstallMouseHook();
            // 在窗口关闭时移除钩子
            this.FormClosed += (sender, e) => UninstallMouseHook();

            // 初始化双击检测计时器
            doubleClickTimer.Interval = DOUBLE_CLICK_TIME;
            doubleClickTimer.Tick += DoubleClickTimer_Tick;

            // 绑定背单词按钮点击事件
            this.button3.Click += new EventHandler(button3_Click);
            this.button4.Click += new EventHandler(button4_Click);

            // 在窗口关闭时检查是否还有其他窗口打开
            this.FormClosed += new FormClosedEventHandler(CheckForOpenWindows);
        }

        // 双击计时器事件处理
        private void DoubleClickTimer_Tick(object sender, EventArgs e)
        {
            // 计时器触发，表示没有检测到双击
            clickCount = 0;
            doubleClickTimer.Stop();
        }

        // 安装全局鼠标钩子
        private void InstallMouseHook()
        {
            try
            {
                mouseProc = MouseHookCallback;
                using (Process curProcess = Process.GetCurrentProcess())
                {
                    using (ProcessModule curModule = curProcess.MainModule!)
                    {
                        mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, GetModuleHandle(curModule.ModuleName!), 0);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"安装鼠标钩子失败: {ex.Message}");
            }
        }

        // 移除全局鼠标钩子
        private void UninstallMouseHook()
        {
            try
            {
                if (mouseHookId != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(mouseHookId);
                    mouseHookId = IntPtr.Zero;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"移除鼠标钩子失败: {ex.Message}");
            }
        }

        private void SetupMobileBrowser()
        {
            // 配置浏览器
            chromiumWebBrowser1.ActivateBrowserOnCreation = true;
            // 加载一个示例网站进行测试
            chromiumWebBrowser1.Load("https://www.youdao.com/m/");
        }

        // 初始化托盘图标和菜单
        private void InitializeNotifyIcon()
        {
            // 创建托盘图标
            notifyIcon1 = new NotifyIcon();
            notifyIcon1.Icon = System.Drawing.SystemIcons.Application;
            notifyIcon1.Text = "单词通";
            notifyIcon1.Visible = true;
            notifyIcon1.DoubleClick += NotifyIcon1_DoubleClick;
            notifyIcon1.BalloonTipClicked += NotifyIcon1_BalloonTipClicked;

            // 创建右键菜单
            contextMenuStrip1 = new ContextMenuStrip();
            
            // 显示窗口菜单项
            ToolStripMenuItem showWindowItem = new ToolStripMenuItem("显示窗口");
            showWindowItem.Click += ShowWindow_Click;
            contextMenuStrip1.Items.Add(showWindowItem);

            // 暂停取词菜单项
            暂停取词ToolStripMenuItem = new ToolStripMenuItem("暂停取词");
            暂停取词ToolStripMenuItem.Click += ToggleClipboardListening_Click;
            contextMenuStrip1.Items.Add(暂停取词ToolStripMenuItem);

            // 退出菜单项
            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += Exit_Click;
            contextMenuStrip1.Items.Add(exitItem);

            // 绑定菜单到托盘图标
            notifyIcon1.ContextMenuStrip = contextMenuStrip1;
        }

        // 重写WndProc方法处理剪贴板更新消息
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_CLIPBOARDUPDATE:
                    HandleClipboardUpdate();
                    break;
            }
            base.WndProc(ref m);
        }

        // 处理剪贴板内容变化
        private void HandleClipboardUpdate()
        {
            // 检查是否启用剪贴板监听
            if (!isClipboardListeningEnabled)
            {
                return;
            }

            try
            {
                if (Clipboard.ContainsText())
                {
                    string clipboardText = Clipboard.GetText().Trim();
                    if (!string.IsNullOrEmpty(clipboardText))
                    {
                        // 检查窗口是否最小化或隐藏
                        bool isMinimized = this.WindowState == FormWindowState.Minimized || !this.Visible;

                        if (isMinimized)
                        {
                            // 窗口最小化时，显示气泡提示
                            ShowBalloonTipForWord(clipboardText);
                        }
                        else
                        {
                            // 窗口正常显示时，恢复窗口并查询
                            // 如果窗口处于最小化状态，恢复为正常状态
                            if (this.WindowState == FormWindowState.Minimized)
                            {
                                this.WindowState = FormWindowState.Normal;
                            }

                            if (isFollowMouseEnabled)
                            {
                                MoveWindowToMousePosition();
                            }

                            // 将焦点设置到主窗口
                            this.Activate();

                            // 对剪贴板内容进行URL编码
                            string encodedText = HttpUtility.UrlEncode(clipboardText);
                            // 构建有道词典查询URL
                            string url = $"https://www.youdao.com/m/result?word={encodedText}&lang=en";
                            // 在浏览器中打开查询页面
                            chromiumWebBrowser1.Load(url);
                            // 播放查询结果中的音频
                            PlayNetworkAudio($"http://dict.youdao.com/dictvoice?audio={encodedText}&type=2");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 处理可能的异常，例如剪贴板被占用
                Console.WriteLine($"处理剪贴板内容时出错: {ex.Message}");
            }
        }

        // 显示气泡提示（窗口最小化时使用）
        private void ShowBalloonTipForWord(string clipboardText)
        {
            try
            {
                // 对剪贴板内容进行URL编码
                string encodedText = HttpUtility.UrlEncode(clipboardText);
                // 构建有道词典查询URL
                string url = $"https://www.youdao.com/m/result?word={encodedText}&lang=en";

                // 使用HttpClient获取网页内容（同步）
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    string html = httpClient.GetStringAsync(url).GetAwaiter().GetResult();
                    
                    // 解析HTML提取单词信息
                    var wordInfo = GetWordFormHtml(html);

                    // 构建气泡提示内容
                    string title = string.IsNullOrEmpty(wordInfo.Word) ? clipboardText : wordInfo.Word;
                    string content = string.IsNullOrEmpty(wordInfo.PhoneticSymbol) ? "" : $"{wordInfo.PhoneticSymbol}\n";
                    content += string.IsNullOrEmpty(wordInfo.ChineseMeaning) ? "未找到释义" : wordInfo.ChineseMeaning;

                    // 先播放发音
                    PlayNetworkAudio($"http://dict.youdao.com/dictvoice?audio={encodedText}&type=2");

                    // 再显示释义气泡提示
                    notifyIcon1.ShowBalloonTip(1000, title, content, ToolTipIcon.Info);
                }
            }
            catch (Exception ex)
            {
                notifyIcon1.ShowBalloonTip(500, "单词通", $"查询失败: {ex.Message}", ToolTipIcon.Warning);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            isFollowMouseEnabled = !isFollowMouseEnabled;
            button4.Text = isFollowMouseEnabled ? "静止" : "随动";
        }

        //调用Util类中的方法播放网络音频
        private void PlayNetworkAudio(string url)
        {
            Util.PlayNetworkAudio(url);
        }

        // 将窗口移动到鼠标位置下方
        private void MoveWindowToMousePosition()
        {
            // 获取当前鼠标位置（屏幕坐标）
            Point mousePos = Cursor.Position;

            // 计算窗口新位置：窗口左上角位于鼠标位置的下方（x相同，y+20）
            int newX = mousePos.X;
            int newY = mousePos.Y + 20;

            // 确保窗口不会超出屏幕边界
            Screen currentScreen = Screen.FromPoint(mousePos);
            if (newX + this.Width > currentScreen.WorkingArea.Right)
            {
                newX = currentScreen.WorkingArea.Right - this.Width;
            }
            if (newY + this.Height > currentScreen.WorkingArea.Bottom)
            {
                newY = currentScreen.WorkingArea.Bottom - this.Height;
            }

            // 设置窗口新位置
            this.Location = new Point(newX, newY);
        }

        // 鼠标钩子回调函数
        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                // 只处理鼠标按下和释放事件，忽略鼠标移动事件以提高性能
                int message = wParam.ToInt32();
                if (message == WM_LBUTTONDOWN || message == WM_LBUTTONUP)
                {
                    MSLLHOOKSTRUCT hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));

                    switch (message)
                    {
                        case WM_LBUTTONDOWN:
                            // 记录鼠标按下的位置，准备划动取词
                            isDragging = true;
                            dragStartPos = hookStruct.pt;
                            break;

                        case WM_LBUTTONUP:
                            // 鼠标释放，结束划动取词
                            if (isDragging)
                            {
                                isDragging = false;

                                // 检查是否有足够的移动距离来认为是划动取词
                                int dragDistance = (int)Math.Sqrt(
                                    Math.Pow(hookStruct.pt.X - dragStartPos.X, 2) +
                                    Math.Pow(hookStruct.pt.Y - dragStartPos.Y, 2));

                                // 如果移动距离超过15像素，则认为是划动取词
                                if (dragDistance > 15)
                                {
                                    // 执行复制操作
                                    PerformCopyOperation();
                                    // 重置点击计数，因为这是划动操作而不是点击
                                    clickCount = 0;
                                    doubleClickTimer.Stop();
                                }
                                else
                                {
                                    // 没有足够的移动距离，检查是否是双击
                                    ProcessClick(hookStruct.pt);
                                }
                            }
                            else
                            {
                                // 不是划动取词，检查是否是双击
                                ProcessClick(hookStruct.pt);
                            }
                            break;
                    }
                }
            }

            // 将事件传递给下一个钩子
            return CallNextHookEx(mouseHookId, nCode, wParam, lParam);
        }

        // 处理点击事件
        private void ProcessClick(Point clickPos)
        {
            // 如果是第一次点击
            if (clickCount == 0)
            {
                // 记录点击位置
                lastClickPos = clickPos;
                // 增加点击计数
                clickCount = 1;
                // 启动计时器
                doubleClickTimer.Start();
            }
            // 如果是第二次点击
            else if (clickCount == 1)
            {
                // 停止计时器
                doubleClickTimer.Stop();

                // 检查位置距离是否在双击距离阈值内
                int clickDistance = (int)Math.Sqrt(
                    Math.Pow(clickPos.X - lastClickPos.X, 2) +
                    Math.Pow(clickPos.Y - lastClickPos.Y, 2));

                if (clickDistance <= DOUBLE_CLICK_DISTANCE)
                {
                    // 检测到双击事件，执行复制操作
                    PerformCopyOperation();
                }

                // 重置点击计数
                clickCount = 0;
            }
        }

        // 执行复制操作（发送Ctrl+C）
        private void PerformCopyOperation()
        {
            try
            {
                // 获取当前鼠标位置下的窗口句柄
                Point mousePos = Cursor.Position;
                IntPtr hwnd = WindowFromPoint(mousePos);

                // 获取窗口所属的进程ID
                uint processId;
                GetWindowThreadProcessId(hwnd, out processId);

                // 确保不是在自己的窗口内操作，避免重复复制
                if (processId != Process.GetCurrentProcess().Id)
                {
                    // 发送Ctrl+C组合键
                    // 按下Ctrl键
                    keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                    // 按下C键
                    keybd_event(VK_C, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                    // 释放C键
                    keybd_event(VK_C, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    // 释放Ctrl键
                    keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行复制操作时出错: {ex.Message}");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            //打开管理书籍窗口
            ManagaBook managaBook = new();
            // 设置窗口位置为主窗口中间
            managaBook.StartPosition = FormStartPosition.Manual;
            int xPos = this.Location.X + (this.Width - managaBook.Width) / 2;
            int yPos = this.Location.Y + (this.Height - managaBook.Height) / 2;

            // 确保窗口不会超出屏幕边界
            Screen currentScreen = Screen.FromHandle(this.Handle);
            if (xPos + managaBook.Width > currentScreen.WorkingArea.Right)
            {
                xPos = currentScreen.WorkingArea.Right - managaBook.Width;
            }
            if (yPos + managaBook.Height > currentScreen.WorkingArea.Bottom)
            {
                yPos = currentScreen.WorkingArea.Bottom - managaBook.Height;
            }
            if (xPos < currentScreen.WorkingArea.Left)
            {
                xPos = currentScreen.WorkingArea.Left;
            }
            if (yPos < currentScreen.WorkingArea.Top)
            {
                yPos = currentScreen.WorkingArea.Top;
            }

            managaBook.Location = new Point(xPos, yPos);
            managaBook.Show();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            // 切换取词模式状态
            isClipboardListeningEnabled = !isClipboardListeningEnabled;

            // 根据当前状态更新按钮文本
            if (isClipboardListeningEnabled)
            {
                button3.Text = "暂停取词";
            }
            else
            {
                button3.Text = "激活取词";
            }
        }

        // 检查是否还有其他窗口打开
        private void CheckForOpenWindows(object sender, FormClosedEventArgs e)
        {
            // 检查当前应用程序是否还有其他窗口打开
            if (Application.OpenForms.Count == 0)
            {
                // 如果没有其他窗口打开，退出应用程序
                Application.Exit();
            }
        }

        // 托盘图标双击事件 - 显示窗口
        private void NotifyIcon1_DoubleClick(object sender, EventArgs e)
        {
            ShowMainWindow();
        }

        // 气泡提示点击事件
        private void NotifyIcon1_BalloonTipClicked(object sender, EventArgs e)
        {
            ShowMainWindow();
        }

        // 右键菜单"显示窗口"点击事件
        private void ShowWindow_Click(object sender, EventArgs e)
        {
            ShowMainWindow();
        }

        // 右键菜单"退出"点击事件
        private void Exit_Click(object sender, EventArgs e)
        {
            // 退出应用程序
            Application.Exit();
        }

        // 托盘菜单切换取词状态
        private void ToggleClipboardListening_Click(object sender, EventArgs e)
        {
            isClipboardListeningEnabled = !isClipboardListeningEnabled;
            暂停取词ToolStripMenuItem.Text = isClipboardListeningEnabled ? "暂停取词" : "激活取词";
        }

        // 显示主窗口
        private void ShowMainWindow()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }

        // 重写SetVisibleCore方法，实现最小化时隐藏到托盘
        protected override void SetVisibleCore(bool value)
        {
            if (!value)
            {
                // 当窗口需要隐藏时，不显示在任务栏
                base.SetVisibleCore(false);
                return;
            }
            base.SetVisibleCore(value);
        }

        // 重写OnResize事件，处理最小化到托盘
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (this.WindowState == FormWindowState.Minimized)
            {
                // 最小化时隐藏窗口
                this.Hide();
            }
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 获取chromiumWebBrowser1当前页面源代码（异步等待）
                string html = await chromiumWebBrowser1.GetBrowser().MainFrame.GetSourceAsync();
                var wordInfo = GetWordFormHtml(html);
                if (addWordWindow == null || addWordWindow.IsDisposed)
                {
                    addWordWindow = new();
                }
                addWordWindow.textBox1.Text = wordInfo.Word;
                addWordWindow.label1.Text = wordInfo.PhoneticSymbol;
                addWordWindow.textBox2.Text = wordInfo.ChineseMeaning;

                // 设置addWordWindow的位置为当前窗口的右侧，实现磁吸效果
                addWordWindow.StartPosition = FormStartPosition.Manual;

                // 计算窗口位置：主窗口中间
                int xPos = this.Location.X + (this.Width - addWordWindow.Width) / 2;
                int yPos = this.Location.Y + (this.Height - addWordWindow.Height) / 2;

                // 确保窗口不会超出屏幕边界
                Screen currentScreen = Screen.FromHandle(this.Handle);
                if (xPos + addWordWindow.Width > currentScreen.WorkingArea.Right)
                {
                    xPos = currentScreen.WorkingArea.Right - addWordWindow.Width;
                }
                if (yPos < currentScreen.WorkingArea.Top)
                {
                    yPos = currentScreen.WorkingArea.Top;
                }
                if (yPos + addWordWindow.Height > currentScreen.WorkingArea.Bottom)
                {
                    yPos = currentScreen.WorkingArea.Bottom - addWordWindow.Height;
                }

                addWordWindow.Location = new Point(xPos, yPos);

                // 打开addWordWindow前停止剪贴板监听（双重保险）
                isClipboardListeningEnabled = false;
                RemoveClipboardFormatListener(this.Handle);

                // 显示addWordWindow窗口（阻塞等待窗口关闭）
                addWordWindow.ShowDialog();

                // addWordWindow关闭后恢复剪贴板监听
                AddClipboardFormatListener(this.Handle);
                isClipboardListeningEnabled = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取页面源代码时出错: {ex.Message}");
            }
        }
        //
        private WordInfo GetWordFormHtml(string html)
        {
            var wordInfo = new WordInfo
            {
                Word = "", // 后续解析完成后会赋值
                ChineseMeaning = "", // 初始化必填字段
                PhoneticSymbol = "", // 初始化必填字段
                ExampleSentence = "" // 初始化必填字段
            };
            // 解析HTML，提取单词信息
            wordInfo.Word = GetWordForHtml(html);
            wordInfo.PhoneticSymbol = GetPhoneticFromHtml(html);
            wordInfo.ChineseMeaning = GetChineseMeaningFromHtml(html);

            return wordInfo;
        }
        private static string GetWordForHtml(string html)
        {
            string word = "";
            try
            {
                // 使用更通用的正则表达式，匹配id为search_input的input标签，不管id和value属性的顺序
                string pattern = "<input[^>]*?(?:id=[\\\"']search_input[\\\"'][^>]*?value=[\\\"']([^\\\"']*)[\\\"']|value=[\\\"']([^\\\"']*)[\\\"'][^>]*?id=[\\\"']search_input[\\\"'])[^>]*>";
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(html, pattern,
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase |
                    System.Text.RegularExpressions.RegexOptions.Singleline);

                if (match.Success)
                {
                    // 检查哪个捕获组匹配到了内容
                    if (!string.IsNullOrEmpty(match.Groups[1].Value))
                    {
                        word = match.Groups[1].Value;
                        Console.WriteLine("使用id在前模式提取到的单词: " + word);
                    }
                    else if (!string.IsNullOrEmpty(match.Groups[2].Value))
                    {
                        word = match.Groups[2].Value;
                        Console.WriteLine("使用value在前模式提取到的单词: " + word);
                    }
                }
                else
                {
                    Console.WriteLine("未找到匹配的输入框");
                    // 添加调试信息，输出HTML的前1000个字符，帮助分析结构
                    Console.WriteLine("HTML前1000个字符: " + html.Substring(0, Math.Min(1000, html.Length)));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("解析HTML时出错: " + ex.Message);
            }
            return word;
        }

        // 提取单词的音标，获取第二个<span class="phonetic">标签内的内容
        private static string GetPhoneticFromHtml(string html)
        {
            string phonetic = "";
            try
            {
                // 使用正则表达式匹配所有带有class="phonetic"的span标签
                string pattern = "<span[^>]*class=[\\\"']phonetic[\\\"'][^>]*>(.*?)</span>";
                System.Text.RegularExpressions.MatchCollection matches = System.Text.RegularExpressions.Regex.Matches(html, pattern,
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase |
                    System.Text.RegularExpressions.RegexOptions.Singleline);

                // 获取第二个匹配项（索引为1）
                if (matches.Count >= 2)
                {
                    phonetic = matches[1].Groups[1].Value;
                    Console.WriteLine("提取到的音标: " + phonetic);
                }
                else if (matches.Count == 1)
                {
                    Console.WriteLine("只找到一个phonetic标签，未找到第二个");
                }
                else
                {
                    Console.WriteLine("未找到phonetic标签");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("提取音标时出错: " + ex.Message);
            }
            return phonetic;
        }

        // 从html的第一个元素<ul class="basic">中提取单词翻译
        private static string GetChineseMeaningFromHtml(string html)
        {
            string translation = "";
            try
            {
                // 使用正则表达式匹配第一个<ul class="basic">标签及其内容
                string pattern = "<ul[^>]*class=[\\\"']basic[\\\"'][^>]*>([\\s\\S]*?)</ul>";
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(html, pattern,
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                if (match.Success)
                {
                    // 获取<ul class="basic">标签内的所有内容
                    string ulContent = match.Groups[1].Value;

                    // 从ul内容中提取翻译信息
                    // 匹配所有<li>标签内的内容
                    string liPattern = "<li[^>]*>([\\s\\S]*?)</li>";
                    System.Text.RegularExpressions.MatchCollection liMatches = System.Text.RegularExpressions.Regex.Matches(ulContent, liPattern);

                    // 收集所有<li>标签的内容作为翻译
                    List<string> translations = new List<string>();
                    foreach (System.Text.RegularExpressions.Match liMatch in liMatches)
                    {
                        if (liMatch.Success)
                        {
                            // 提取<li>标签内的文本，去除HTML标签
                            string liText = liMatch.Groups[1].Value;
                            string plainText = System.Text.RegularExpressions.Regex.Replace(liText, "<[^>]*>", string.Empty);
                            plainText = plainText.Trim();

                            if (!string.IsNullOrEmpty(plainText))
                            {
                                translations.Add(plainText);
                            }
                        }
                    }

                    // 将所有翻译合并为一个字符串，用换行分隔
                    translation = string.Join(Environment.NewLine, translations);
                    Console.WriteLine("提取到的翻译: " + translation);
                }
                else
                {
                    Console.WriteLine("未找到<ul class=\"basic\">标签");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("提取翻译时出错: " + ex.Message);
            }
            return translation.Replace("&lt", "<").Replace("&gt", ">");
        }

    }
}
