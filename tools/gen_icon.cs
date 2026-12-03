using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

var size = 256;
var bmp = new Bitmap(size, size);
var g = Graphics.FromImage(bmp);
g.SmoothingMode = SmoothingMode.AntiAlias;

// Blue circle background
var rect = new Rectangle(8, 8, 240, 240);
var brush = new LinearGradientBrush(rect, Color.FromArgb(255, 45, 93, 168), Color.FromArgb(255, 26, 61, 122), LinearGradientMode.Vertical);
g.FillEllipse(brush, rect);

// Lock body (white rounded rect)
var lockBrush = new LinearGradientBrush(new Rectangle(64, 96, 128, 88), Color.White, Color.FromArgb(255, 220, 220, 220), LinearGradientMode.Vertical);
g.FillRectangle(lockBrush, 64, 96, 128, 88);

// Lock shackle
var pen = new Pen(Color.White, 16);
pen.StartCap = LineCap.Round;
pen.EndCap = LineCap.Round;
g.DrawArc(pen, 88, 48, 80, 80, 180, 180);

// Keyhole
var kBrush = new SolidBrush(Color.FromArgb(255, 45, 93, 168));
g.FillEllipse(kBrush, 116, 112, 24, 24);
g.FillRectangle(kBrush, 124, 124, 8, 28);

g.Dispose();

// Save as ICO
var icon = Icon.FromHandle(bmp.GetHicon());
icon.Save(File.Create(@"C:\Users\wnok\WorkBuddy\2026-12-03-17-31-38\FileLockPro3\assets\lock.ico"));
bmp.Dispose();
Console.WriteLine("Icon created!");
