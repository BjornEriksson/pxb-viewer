using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PxbViewer
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            string? initialFile = args.Length > 0 && File.Exists(args[0]) ? args[0] : null;
            Application.Run(new ViewerForm(initialFile));
        }
    }

    public class ViewerForm : Form
    {
        private PxbAsset? _asset;
        private int _frameIndex;
        private readonly System.Windows.Forms.Timer _animTimer = new();
        private readonly Label _infoLabel = new();
        private readonly DoubleBufferedPanel _canvasPanel = new();

        [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public ViewerForm(string? filePath)
        {
            Text = "pxbHub Viewer (.pxi / .pxb)";
            BackColor = Color.FromArgb(24, 20, 34);
            ForeColor = Color.White;
            MinimumSize = new Size(460, 320);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(38, 32, 54),
                Padding = new Padding(6, 4, 6, 4)
            };

            var openBtn = new Button { Text = "Open File...", AutoSize = true, FlatStyle = FlatStyle.Flat };
            openBtn.Click += (_, _) => OpenWithDialog();

            var regBtn = new Button { Text = "Associate .pxi & .pxb Icons", AutoSize = true, FlatStyle = FlatStyle.Flat };
            regBtn.Click += (_, _) => RegisterFileAssociations();

            topBar.Controls.Add(openBtn);
            topBar.Controls.Add(regBtn);

            _infoLabel.Dock = DockStyle.Bottom;
            _infoLabel.Height = 28;
            _infoLabel.TextAlign = ContentAlignment.MiddleCenter;
            _infoLabel.BackColor = Color.FromArgb(38, 32, 54);
            _infoLabel.Text = "Drop a .pxi or .pxb file here, or click Open File...";

            _canvasPanel.Dock = DockStyle.Fill;
            _canvasPanel.Paint += CanvasPanel_Paint;
            _canvasPanel.Resize += (_, _) => _canvasPanel.Invalidate();

            Controls.Add(_canvasPanel);
            Controls.Add(topBar);
            Controls.Add(_infoLabel);

            DragEnter += (_, e) =>
            {
                if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                    e.Effect = DragDropEffects.Copy;
            };
            DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                    LoadPxbFile(files[0]);
            };

            _animTimer.Tick += (_, _) =>
            {
                if (_asset == null || _asset.Frames.Count <= 1) return;
                int next = _frameIndex + 1;
                if (next >= _asset.Frames.Count)
                {
                    if (!_asset.Loop) { _animTimer.Stop(); return; }
                    next = 0;
                }
                _frameIndex = next;
                _animTimer.Interval = _asset.Frames[_frameIndex].DelayMs;
                _canvasPanel.Invalidate();
            };

            if (filePath != null) LoadPxbFile(filePath);
        }

        private void OpenWithDialog()
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "PixelImage / PixelBanner (*.pxi;*.pxb)|*.pxi;*.pxb|All files (*.*)|*.*"
            };
            if (ofd.ShowDialog() == DialogResult.OK)
                LoadPxbFile(ofd.FileName);
        }

        private void LoadPxbFile(string path)
        {
            try
            {
                _animTimer.Stop();

                if (_asset != null)
                {
                    foreach (var frame in _asset.Frames)
                        frame.Image?.Dispose();
                }
				
                _asset = PxbDecoder.LoadFile(path);
                _frameIndex = 0;

                var bmp = _asset.Frames[0].Image;
                ClientSize = new Size(Math.Max(460, bmp.Width + 64), Math.Max(320, bmp.Height + 110));
                Text = $"{Path.GetFileName(path)} — pxbHub Viewer";

                string sigPart = string.IsNullOrEmpty(_asset.Signature) ? "" : $" · by {_asset.Signature}";
                string animPart = _asset.IsAnimation ? $" · {_asset.Frames.Count} frames" : "";
                _infoLabel.Text = $"{(_asset.IsAnimation ? ".pxb" : ".pxi")} · {_asset.GridWidth}×{_asset.GridHeight} ({_asset.PixelScale}×){animPart}{sigPart}";

                if (_asset.Frames.Count > 1)
                {
                    _animTimer.Interval = _asset.Frames[0].DelayMs;
                    _animTimer.Start();
                }
                _canvasPanel.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open file:\n{ex.Message}", "pxbHub Viewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CanvasPanel_Paint(object? sender, PaintEventArgs e)
        {
            if (_asset == null || _asset.Frames.Count == 0) return;
            var bmp = _asset.Frames[_frameIndex].Image;

            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;

            // Keep crisp integer scaling if window is resized larger
            int mult = Math.Max(1, Math.Min((_canvasPanel.Width - 24) / bmp.Width, (_canvasPanel.Height - 24) / bmp.Height));
            int drawW = bmp.Width * mult;
            int drawH = bmp.Height * mult;
            int x = (_canvasPanel.Width - drawW) / 2;
            int y = (_canvasPanel.Height - drawH) / 2;

            e.Graphics.DrawImage(bmp, x, y, drawW, drawH);
        }

        private static void RegisterFileAssociations()
        {
            string exePath = Application.ExecutablePath;
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            string pxiIcon = File.Exists(Path.Combine(dir, "pxi.ico")) ? Path.Combine(dir, "pxi.ico") : $"{exePath},0";
            string pxbIcon = File.Exists(Path.Combine(dir, "pxb.ico")) ? Path.Combine(dir, "pxb.ico") : $"{exePath},0";

            RegisterExt(".pxi", "pxbHub.PixelImage", "PixelImage (.pxi)", pxiIcon, exePath);
            RegisterExt(".pxb", "pxbHub.PixelBanner", "PixelBanner Animation (.pxb)", pxbIcon, exePath);

            // Tell Windows Explorer to refresh file icons immediately
            SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
            MessageBox.Show("Registered .pxi and .pxb file associations and icons in Windows!", "pxbHub Viewer", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void RegisterExt(string ext, string progId, string description, string iconPath, string exePath)
        {
            using var extKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}");
            extKey.SetValue("", progId);

            using var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{progId}");
            progKey.SetValue("", description);

            using var iconKey = progKey.CreateSubKey("DefaultIcon");
            iconKey.SetValue("", iconPath);

            using var cmdKey = progKey.CreateSubKey(@"shell\open\command");
            cmdKey.SetValue("", $"\"{exePath}\" \"%1\"");
        }
    }

	public class DoubleBufferedPanel : Panel
	{
		public DoubleBufferedPanel()
		{
			DoubleBuffered = true;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
			UpdateStyles();
		}
	}
}
