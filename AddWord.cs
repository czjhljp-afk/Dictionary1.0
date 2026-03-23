namespace Dictionary
{
    public partial class AddWord : Form
    {
        public AddWord()
        {
            InitializeComponent();
            // 绑定按钮点击事件
            this.button1.Click += new EventHandler(button1_Click);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // 确保book目录存在
                string bookDir = Path.Combine(Application.StartupPath, "book");
                if (!Directory.Exists(bookDir))
                {
                    Directory.CreateDirectory(bookDir);
                }

                // 读取book_list.txt文件的第一行
                string bookListPath = Path.Combine(bookDir, "book_list.txt");
                if (!File.Exists(bookListPath))
                {
                    MessageBox.Show("book_list.txt文件不存在");
                    return;
                }

                string firstLine = File.ReadAllLines(bookListPath)[0].Trim();
                if (!firstLine.StartsWith("SELECTED:"))
                {
                    MessageBox.Show("book_list.txt文件格式不正确");
                    return;
                }

                // 解析数字
                string numberStr = firstLine.Substring("SELECTED:".Length).Trim();
                if (!int.TryParse(numberStr, out int number))
                {
                    MessageBox.Show("book_list.txt文件中的数字格式不正确");
                    return;
                }

                // 确定文件路径
                string bookFilePath = Path.Combine(bookDir, $"{number + 1}.txt");

                // 准备要写入的数据
                string word = textBox1.Text.Trim();
                string phonetic = (label1.Text ?? string.Empty).Trim();
                phonetic = phonetic.Replace('／', '/').Trim('/').Replace("/", "").Trim();
                string meaning = textBox2.Text.Trim();
                string dataLine = $"{word}/ {phonetic}/ {meaning}";

                // 检查单词本中是否已存在该单词
                bool wordExists = false;
                if (File.Exists(bookFilePath))
                {
                    string[] lines = File.ReadAllLines(bookFilePath);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        string[] parts = line.Split('/');
                        if (parts.Length >= 1 && parts[0].Trim().Equals(word, StringComparison.OrdinalIgnoreCase))
                        {
                            wordExists = true;
                            break;
                        }
                    }
                }

                if (wordExists)
                {
                    MessageBox.Show("该单词已存在于单词本中");
                }
                else
                {
                    // 追加写入数据，确保换行插入
                    using (StreamWriter writer = new StreamWriter(bookFilePath, true))
                    {
                        writer.WriteLine(dataLine);
                    }

                    // 提示用户操作成功                  
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加单词失败: {ex.Message}");
            }
        }
    }
}
