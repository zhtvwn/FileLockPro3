using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

var sizes = new[] { 16, 32, 48, 64, 128, 256 };
var images = new List<byte[]>();

foreach (var size in sizes)
{
    var bmp = new Bitmap(size, size);
    var g = Graphics.FromImage(bmp);
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.ScaleTransform(size / 256f, size / 256f);

    var rect = new Rectangle(8, 8, 240, 240);
    var brush = new LinearGradientBrush(rect, Color.FromArgb(255, 45, 93, 168), Color.FromArgb(255, 26, 61, 122), LinearGradientMode.Vertical);
    g.FillEllipse(brush, rect);

    var lockBrush = new LinearGradientBrush(new Rectangle(64, 96, 128, 88), Color.White, Color.FromArgb(255, 220, 220, 220), LinearGradientMode.Vertical);
    g.FillRectangle(lockBrush, 64, 96, 128, 88);

    var pen = new Pen(Color.White, 16);
    pen.StartCap = LineCap.Round;
    pen.EndCap = LineCap.Round;
    g.DrawArc(pen, 88, 48, 80, 80, 180, 180);

    var kBrush = new SolidBrush(Color.FromArgb(255, 45, 93, 168));
    g.FillEllipse(kBrush, 116, 112, 24, 24);
    g.FillRectangle(kBrush, 124, 124, 8, 28);

    g.Dispose();
    var ms = new MemoryStream();
    bmp.Save(ms, ImageFormat.Png);
    images.Add(ms.ToArray());
    bmp.Dispose();
}

var outPath = @"C:\Users\wnok\WorkBuddy\2026-12-03-17-31-38\FileLockPro3\assets\lock.ico";
using var fs = File.Create(outPath);
using var bw = new BinaryWriter(fs);
bw.Write((ushort)0);                    // reserved
bw.Write((ushort)1);                    // type: icon
bw.Write((ushort)sizes.Length);         // count
int offset = 6 + 16 * sizes.Length;
for (int i = 0; i < sizes.Length; i++)
{
    byte dim = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
    bw.Write(dim); bw.Write(dim);       // width, height
    bw.Write((byte)0);                  // colors
    bw.Write((byte)0);                  // reserved
    bw.Write((ushort)1);                // planes
    bw.Write((ushort)32);               // bit count
    bw.Write((uint)images[i].Length);   // size
    bw.Write((uint)offset);             // offset
    offset += images[i].Length;
}
foreach (var img in images) bw.Write(img);

Console.WriteLine($"Multi-size ICO created: {outPath} ({new FileInfo(outPath).Length} bytes)");
