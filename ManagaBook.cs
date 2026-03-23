using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Dictionary
{
    public partial class ManagaBook : Form
    {
        public ManagaBook()
        {
            InitializeComponent();
            CreateBookIcon();
            LoadListViewData();
        }

        private void CreateBookIcon()
        {
            // 创建一个64x64的书本图标
            Bitmap bookIcon = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(bookIcon))
            {
                // 设置高质量绘制
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

                // 背景为白色
                g.Clear(Color.White);

                // 绘制书本封面（使用绿色渐变）
                LinearGradientBrush coverBrush = new LinearGradientBrush(
                    new Rectangle(4, 4, 44, 56),
                    Color.ForestGreen,
                    Color.DarkGreen,
                    LinearGradientMode.Vertical);
                g.FillRectangle(coverBrush, 4, 4, 44, 56);

                // 绘制书本脊背
                g.FillRectangle(Brushes.DarkOliveGreen, 48, 4, 12, 56);

                // 绘制书页
                g.FillRectangle(Brushes.LightGreen, 4, 4, 44, 8);
                g.FillRectangle(Brushes.LightGreen, 4, 14, 44, 8);
                g.FillRectangle(Brushes.LightGreen, 4, 24, 44, 8);
                g.FillRectangle(Brushes.LightGreen, 4, 34, 44, 8);
                g.FillRectangle(Brushes.LightGreen, 4, 44, 44, 8);
                g.FillRectangle(Brushes.LightGreen, 4, 54, 44, 6);

                // 绘制书本标题
                using (Font titleFont = new Font("Arial", 8, FontStyle.Bold))
                {
                    g.DrawString("单词本", titleFont, Brushes.White, 6, 20);
                }
            }

            // 将图标添加到图像列表
            imageList1.Images.Add(bookIcon);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 查找最大的序号，确保新序号唯一
            int maxIndex = 0;
            foreach (ListViewItem item in listView1.Items)
            {
                if (int.TryParse(item.Text, out int currentIndex) && currentIndex > maxIndex)
                {
                    maxIndex = currentIndex;
                }
            }

            // 新序号为最大序号加1
            int newIndex = maxIndex + 1;

            // 创建新项，使用图像列表中的第0个图标
            ListViewItem newItem = new ListViewItem(newIndex.ToString(), 0);

            // 将新项添加到listView1
            listView1.Items.Add(newItem);

            // 按名称（序号）排序
            listView1.Sort();

            // 创建以序号为文件名的文本文件
            try
            {
                // 获取运行目录
                string runDirectory = AppDomain.CurrentDomain.BaseDirectory;

                // 创建book文件夹路径
                string bookDirectory = Path.Combine(runDirectory, "book");

                // 如果文件夹不存在则创建
                if (!Directory.Exists(bookDirectory))
                {
                    Directory.CreateDirectory(bookDirectory);
                }

                // 创建文件路径
                string filePath = Path.Combine(bookDirectory, $"{newIndex}.txt");

                // 创建文本文件
                File.WriteAllText(filePath, $"这是单词本{newIndex}");

                // 调试信息
                Console.WriteLine($"已创建文件: {filePath}");
                Console.WriteLine($"文件内容: {File.ReadAllText(filePath)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"创建文件时出错: {ex.Message}");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // 删除所有选中的项
            if (listView1.SelectedItems.Count > 0)
            {
                // 创建一个副本，避免在遍历过程中修改集合
                ListViewItem[] selectedItems = new ListViewItem[listView1.SelectedItems.Count];
                listView1.SelectedItems.CopyTo(selectedItems, 0);

                // 删除选中的项
                foreach (ListViewItem item in selectedItems)
                {
                    listView1.Items.Remove(item);
                    // 删除对应的文本文件
                    try
                    {
                        // 获取运行目录
                        string runDirectory = AppDomain.CurrentDomain.BaseDirectory;

                        // 创建book文件夹路径
                        string bookDirectory = Path.Combine(runDirectory, "book");

                        // 创建文件路径
                        string filePath = Path.Combine(bookDirectory, $"{item.Text}.txt");

                        // 如果文件存在则删除
                        if (File.Exists(filePath))
                        {
                            File.Delete(filePath);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"删除文件时出错: {ex.Message}");
                    }
                }
            }
        }

        // 保存listView1数据到文件
        private void SaveListViewData()
        {
            try
            {
                // 获取运行目录
                string runDirectory = AppDomain.CurrentDomain.BaseDirectory;

                // 创建book文件夹路径
                string bookDirectory = Path.Combine(runDirectory, "book");

                // 如果文件夹不存在则创建
                if (!Directory.Exists(bookDirectory))
                {
                    Directory.CreateDirectory(bookDirectory);
                }

                // 创建数据文件路径
                string dataFilePath = Path.Combine(bookDirectory, "book_list.txt");

                // 收集所有项的序号
                List<string> itemIndices = new List<string>();

                // 保存选中项的索引（如果有选中项）
                if (listView1.SelectedItems.Count > 0)
                {
                    itemIndices.Add($"SELECTED:{listView1.SelectedIndices[0]}");
                }
                else
                {
                    itemIndices.Add("SELECTED:-1"); // 没有选中项
                }

                // 保存所有项的序号
                foreach (ListViewItem item in listView1.Items)
                {
                    itemIndices.Add(item.Text);
                }

                // 保存到文件
                File.WriteAllLines(dataFilePath, itemIndices);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存数据时出错: {ex.Message}");
            }
        }

        // 从文件加载listView1数据
        private void LoadListViewData()
        {
            try
            {
                // 获取运行目录
                string runDirectory = AppDomain.CurrentDomain.BaseDirectory;

                // 创建数据文件路径
                string dataFilePath = Path.Combine(runDirectory, "book", "book_list.txt");

                // 如果文件不存在则返回
                if (!File.Exists(dataFilePath))
                {
                    return;
                }

                // 清空当前的项
                listView1.Items.Clear();

                // 读取保存的所有数据
                string[] savedData = File.ReadAllLines(dataFilePath);

                // 读取选中项索引
                int selectedIndex = -1;
                if (savedData.Length > 0 && savedData[0].StartsWith("SELECTED:"))
                {
                    string selectedIndexStr = savedData[0].Substring("SELECTED:".Length);
                    int.TryParse(selectedIndexStr, out selectedIndex);
                }

                // 为每个序号创建ListViewItem（从第二行开始）
                for (int i = 1; i < savedData.Length; i++)
                {
                    string index = savedData[i];
                    ListViewItem newItem = new ListViewItem(index, 0);
                    listView1.Items.Add(newItem);
                }

                // 按名称（序号）排序
                listView1.Sort();

                // 恢复选中项
                if (selectedIndex >= 0 && selectedIndex < listView1.Items.Count)
                {
                    listView1.Items[selectedIndex].Selected = true;
                    // 确保选中项可见
                    listView1.Items[selectedIndex].EnsureVisible();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载数据时出错: {ex.Message}");
            }
        }

        // 窗口关闭时保存数据并验证是否选择了单词本
        private void ManagaBook_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 检查是否满足条件：listView1不为空且没有选中项
            if (listView1.Items.Count > 0 && listView1.SelectedItems.Count == 0)
            {
                // 阻止窗口关闭
                e.Cancel = true;
                // 显示提示消息
                MessageBox.Show("请选择一个单词本后再退出！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 保存数据
            SaveListViewData();
        }
    }
}