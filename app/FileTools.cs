using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualBasic.FileIO;

namespace AbadyPro
{
    class BigFile { public string Path, Name, Folder, Ext; public long Size; public DateTime Modified; }

    static class FileTools
    {
        public static List<string> UserFolders()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var list = new List<string>
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Path.Combine(home, "Downloads"),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            };
            return list.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// يبحث عن الملفات الكبيرة في مجلدات المستخدم.
        public static List<BigFile> FindLarge(long minBytes, Func<bool> cancelled, Action<string> progress)
        {
            var result = new List<BigFile>();
            foreach (var root in UserFolders())
            {
                var stack = new Stack<string>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    if (cancelled()) return result;
                    string d = stack.Pop();
                    progress(d);
                    try
                    {
                        foreach (var f in Directory.GetFiles(d))
                        {
                            try
                            {
                                var fi = new FileInfo(f);
                                if (fi.Length >= minBytes)
                                    result.Add(new BigFile { Path = f, Name = fi.Name, Folder = fi.DirectoryName, Ext = fi.Extension.ToLowerInvariant(), Size = fi.Length, Modified = fi.LastWriteTime });
                            }
                            catch { }
                        }
                        foreach (var sd in Directory.GetDirectories(d))
                        {
                            try { if ((File.GetAttributes(sd) & FileAttributes.ReparsePoint) == 0) stack.Push(sd); } catch { }
                        }
                    }
                    catch { }
                }
            }
            return result.OrderByDescending(r => r.Size).Take(300).ToList();
        }

        public static void ToRecycleBin(string path)
        {
            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }

        /// حذف آمن: الكتابة فوق محتوى الملف بأصفار ثم بيانات عشوائية ثم حذفه نهائياً.
        public static void SecureDelete(string path)
        {
            var fi = new FileInfo(path);
            if ((fi.Attributes & FileAttributes.ReadOnly) != 0) fi.Attributes = FileAttributes.Normal;
            long len = fi.Length;
            var rnd = new Random();
            byte[] buf = new byte[1 << 20];
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    fs.Position = 0;
                    if (pass == 0) Array.Clear(buf, 0, buf.Length); else rnd.NextBytes(buf);
                    long left = len;
                    while (left > 0)
                    {
                        int n = (int)Math.Min(buf.Length, left);
                        fs.Write(buf, 0, n);
                        left -= n;
                    }
                    fs.Flush(true);
                }
            }
            string renamed = Path.Combine(fi.DirectoryName, Guid.NewGuid().ToString("N") + ".tmp");
            File.Move(path, renamed);
            File.Delete(renamed);
        }

        public static string Kind(string ext)
        {
            switch (ext)
            {
                case ".mp4": case ".mkv": case ".avi": case ".mov": case ".wmv": return "فيديو";
                case ".iso": case ".img": return "صورة قرص";
                case ".zip": case ".rar": case ".7z": return "ملف مضغوط";
                case ".exe": case ".msi": return "برنامج تثبيت";
                case ".jpg": case ".png": case ".raw": case ".psd": return "صورة";
                case ".mp3": case ".wav": case ".flac": return "صوت";
                case ".pdf": case ".docx": case ".pptx": case ".xlsx": return "مستند";
                default: return ext.TrimStart('.').ToUpperInvariant();
            }
        }
    }
}
