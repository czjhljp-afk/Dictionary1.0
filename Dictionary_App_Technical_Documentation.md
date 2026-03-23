# 词典应用程序技术文档

## 1. 项目概述

本项目是一个基于C# WinForms开发的词典应用程序，具有自动取词、在线翻译、音频播放和单词本管理功能。应用程序采用模块化设计，将主要功能分为主窗口（Form1）和单词本管理窗口（ManagaBook）两大部分。

## 2. 系统架构

### 2.1 主要组件

| 组件 | 功能描述 | 文件位置 |
|------|----------|----------|
| 主窗口 | 提供自动取词、翻译和音频播放功能 | Form1.cs |
| 单词本管理 | 管理用户的单词本集合 | ManagaBook.cs |
| 浏览器组件 | 显示在线翻译结果 | Form1.cs (CefSharp) |
| 音频播放 | 播放单词发音 | Form1.cs (NAudio) |
| 全局鼠标钩子 | 实现划动和双击取词 | Form1.cs |
| 剪贴板监听 | 监听剪贴板内容变化 | Form1.cs |

### 2.2 第三方依赖

| 库名 | 用途 |
|------|------|
| CefSharp.WinForms | 嵌入式浏览器组件 |
| NAudio | 音频播放功能 |
| System.Web | URL编码功能 |

## 3. 主要功能模块

### 3.1 自动取词与翻译

**功能描述**：通过全局鼠标钩子实现划动取词和双击取词功能，自动将选中的文本发送到有道词典进行翻译。

**核心实现**：

```csharp
// 全局鼠标钩子回调函数
private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
{
    // 处理鼠标事件
    switch (wParam.ToInt32())
    {
        case WM_LBUTTONDOWN: // 鼠标按下，准备划动取词
        case WM_LBUTTONUP:   // 鼠标释放，结束划动取词
        case WM_LBUTTONDBLCLK: // 鼠标双击
        case WM_MOUSEMOVE:   // 鼠标移动
            // 实现取词逻辑
    }
}
```

**触发流程**：
1. 用户划动或双击选中文本
2. 应用程序自动发送Ctrl+C复制选中内容
3. 监听剪贴板变化，获取复制的文本
4. 构建有道词典查询URL并在浏览器中加载
5. 播放单词的音频发音

### 3.2 音频播放

**功能描述**：使用NAudio库播放有道词典提供的单词发音音频。

**核心实现**：

```csharp
private void PlayNetworkAudio(string url)
{
    Task.Run(() =>
    {
        using (var audioFile = new AudioFileReader(url))
        using (var outputDevice = new WaveOutEvent())
        {
            outputDevice.Init(audioFile);
            outputDevice.Play();
            while (outputDevice.PlaybackState == PlaybackState.Playing)
            {
                Thread.Sleep(100);
            }
        }
    });
}
```

### 3.3 窗口智能定位

**功能描述**：将窗口自动定位到鼠标位置下方，确保翻译结果在用户视野范围内。

**核心实现**：

```csharp
private void MoveWindowToMousePosition()
{
    Point mousePos = Cursor.Position;
    int newX = mousePos.X;
    int newY = mousePos.Y + 20;
    
    // 确保窗口不超出屏幕边界
    Screen currentScreen = Screen.FromPoint(mousePos);
    if (newX + this.Width > currentScreen.WorkingArea.Right)
    {
        newX = currentScreen.WorkingArea.Right - this.Width;
    }
    if (newY + this.Height > currentScreen.WorkingArea.Bottom)
    {
        newY = currentScreen.WorkingArea.Bottom - this.Height;
    }
    
    this.Location = new Point(newX, newY);
}
```

### 3.4 单词本管理

**功能描述**：管理多个单词本，支持添加、删除、保存和加载功能。

#### 3.4.1 添加单词本

**核心实现**：

```csharp
private void button1_Click(object sender, EventArgs e)
{
    // 生成唯一序号
    int newIndex = maxIndex + 1;
    
    // 创建新项并添加到ListView
    ListViewItem newItem = new ListViewItem(newIndex.ToString(), 0);
    listView1.Items.Add(newItem);
    
    // 创建对应的文本文件
    string filePath = Path.Combine(bookDirectory, $"{newIndex}.txt");
    File.WriteAllText(filePath, $"这是单词本{newIndex}");
}
```

#### 3.4.2 保存与加载

**核心实现**：

```csharp
// 保存数据
private void SaveListViewData()
{
    List<string> itemIndices = new List<string>();
    
    // 保存选中项索引
    if (listView1.SelectedItems.Count > 0)
    {
        itemIndices.Add($"SELECTED:{listView1.SelectedIndices[0]}");
    }
    else
    {
        itemIndices.Add("SELECTED:-1");
    }
    
    // 保存所有项的序号
    foreach (ListViewItem item in listView1.Items)
    {
        itemIndices.Add(item.Text);
    }
    
    // 保存到文件
    File.WriteAllLines(dataFilePath, itemIndices);
}

// 加载数据
private void LoadListViewData()
{
    // 从文件读取数据并恢复ListView状态
}
```

#### 3.4.3 退出验证

**核心实现**：

```csharp
private void ManagaBook_FormClosing(object sender, FormClosingEventArgs e)
{
    // 检查是否满足条件：listView1不为空且没有选中项
    if (listView1.Items.Count > 0 && listView1.SelectedItems.Count == 0)
    {
        // 阻止窗口关闭并提示用户
        e.Cancel = true;
        MessageBox.Show("请选择一个单词本后再退出！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return;
    }
    
    // 保存数据
    SaveListViewData();
}
```

## 4. 数据存储

### 4.1 单词本数据

每个单词本对应一个文本文件，存储在应用程序运行目录下的`book`文件夹中，文件名以单词本序号命名（如`1.txt`、`2.txt`等）。

### 4.2 单词本列表

单词本列表和选中状态存储在`book/book_list.txt`文件中，格式如下：
```
SELECTED:2
1
2
3
4
```
其中第一行表示选中的单词本索引，后续行表示所有单词本的序号。

## 5. 核心类与方法

### 5.1 Form1类

| 方法 | 功能描述 |
|------|----------|
| HandleClipboardUpdate | 处理剪贴板内容变化 |
| PlayNetworkAudio | 播放网络音频 |
| MoveWindowToMousePosition | 将窗口移动到鼠标位置 |
| InstallMouseHook | 安装全局鼠标钩子 |
| UninstallMouseHook | 移除全局鼠标钩子 |
| PerformCopyOperation | 执行复制操作（发送Ctrl+C） |

### 5.2 ManagaBook类

| 方法 | 功能描述 |
|------|----------|
| CreateBookIcon | 创建自定义书本图标 |
| SaveListViewData | 保存单词本列表到文件 |
| LoadListViewData | 从文件加载单词本列表 |
| ManagaBook_FormClosing | 窗口关闭时的验证和保存操作 |

## 6. 使用说明

### 6.1 自动取词翻译

1. 运行应用程序
2. 在任意应用程序中划动或双击选中要翻译的文本
3. 应用程序会自动翻译并在窗口中显示结果
4. 同时播放单词的发音

### 6.2 单词本管理

1. 打开单词本管理窗口
2. 点击"添加单词本"按钮创建新的单词本
3. 点击"删除单词本"按钮删除选中的单词本
4. 退出时确保选择了一个单词本

## 7. 编译与运行

### 7.1 编译环境

- .NET 8.0
- Visual Studio 2022或更高版本

### 7.2 依赖安装

使用NuGet安装以下依赖：
- CefSharp.WinForms
- NAudio

### 7.3 运行命令

```bash
dotnet build
dotnet run
```

## 8. 扩展建议

1. **单词本内容管理**：增加对单词本内容的编辑功能
2. **单词收藏**：支持从翻译结果中收藏单词到指定单词本
3. **多词典支持**：增加对其他词典服务的支持
4. **离线功能**：增加离线翻译和音频播放功能
5. **自定义界面**：允许用户自定义窗口样式和大小

## 9. 版本历史

- v1.0：实现基本的自动取词和翻译功能
- v1.1：添加单词本管理功能
- v1.2：增加窗口智能定位和音频播放功能
- v1.3：改进用户交互体验，增加退出验证和固定窗口大小功能

---

**文档编写日期**：2026-01-14
**文档版本**：v1.0