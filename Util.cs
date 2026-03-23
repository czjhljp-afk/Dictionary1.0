using NAudio.Wave;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Dictionary
{
    /// <summary>
    /// 工具类，提供通用功能
    /// </summary>
    public static class Util
    {
        /// <summary>
        /// 使用NAudio播放网络音频
        /// </summary>
        /// <param name="url">网络音频的URL</param>
        public static void PlayNetworkAudio(string url)
        {
            Task.Run(async () =>
            {
                try
                {
                    using (var audioFile = new AudioFileReader(url))
                    using (var outputDevice = new WaveOutEvent())
                    {
                        if (audioFile != null)
                        {
                            outputDevice.Init(audioFile);
                            outputDevice.Play();
                            // 使用异步等待，避免线程阻塞
                            while (outputDevice.PlaybackState == PlaybackState.Playing)
                            {
                                await Task.Delay(100);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 处理可能的异常
                    Console.WriteLine($"播放网络音频时出错: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// 使用NAudio播放本地MP3文件
        /// </summary>
        /// <param name="filePath">本地MP3文件的路径</param>
        public static void PlayLocalAudio(string filePath)
        {
            Task.Run(async () =>
            {
                try
                {
                    // 检查文件是否存在
                    if (!File.Exists(filePath))
                    {
                        Console.WriteLine($"本地音频文件不存在: {filePath}");
                        return;
                    }

                    using (var audioFile = new AudioFileReader(filePath))
                    using (var outputDevice = new WaveOutEvent())
                    {
                        if (audioFile != null)
                        {
                            outputDevice.Init(audioFile);
                            outputDevice.Play();
                            // 使用异步等待，避免线程阻塞
                            while (outputDevice.PlaybackState == PlaybackState.Playing)
                            {
                                await Task.Delay(100);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 处理可能的异常
                    Console.WriteLine($"播放本地音频时出错: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// 获取当前选中的单词本文件路径
        /// </summary>
        /// <returns>当前选中的单词本文件路径，如果获取失败则返回null</returns>
        public static string GetCurrentWordBookPath()
        {
            try
            {
                // 确保book目录存在
                string bookDir = Path.Combine(Application.StartupPath, "book");
                if (!Directory.Exists(bookDir))
                {
                    Console.WriteLine("book目录不存在");
                    return null;
                }

                // 读取book_list.txt文件的第一行
                string bookListPath = Path.Combine(bookDir, "book_list.txt");
                if (!File.Exists(bookListPath))
                {
                    Console.WriteLine("book_list.txt文件不存在");
                    return null;
                }

                string firstLine = File.ReadAllLines(bookListPath)[0].Trim();
                if (!firstLine.StartsWith("SELECTED:"))
                {
                    Console.WriteLine("book_list.txt文件格式不正确");
                    return null;
                }

                // 解析数字
                string numberStr = firstLine.Substring("SELECTED:".Length).Trim();
                if (!int.TryParse(numberStr, out int number))
                {
                    Console.WriteLine("book_list.txt文件中的数字格式不正确");
                    return null;
                }

                // 确定文件路径
                string bookFilePath = Path.Combine(bookDir, $"{number + 1}.txt");
                return bookFilePath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取当前单词本路径时出错: {ex.Message}");
                return null;
            }
        }
    }
}