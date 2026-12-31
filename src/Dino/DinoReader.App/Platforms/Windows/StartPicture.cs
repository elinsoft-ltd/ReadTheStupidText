using System.Diagnostics;
using System.Runtime.InteropServices;
using DinoReader.Core;

namespace DinoReader;

/// <summary>
/// Slice 764 item 6 (Windows only): Dino's splash picture with three moving dots, on screen while the app loads. The first start after a PC boots takes many seconds before WinUI has a window, and nothing showed.
/// It is a plain Win32 window on its own thread, made before any Windows App SDK type is touched, so it lives while the main thread loads. It is not the app's window: a borderless popup owned by a hidden window
/// (no taskbar button, <c>Process.MainWindowHandle</c> skips it), never activated, with its own class name. The decisions are pure (<see cref="StartPicturePlan"/>, <see cref="StartPictureLife"/>).
/// Every failure only means no picture: the start itself goes on.
/// </summary>
internal static class StartPicture
{
	private const string OwnerClass = "STATIC"; // a class Windows always has; the hidden owner draws nothing
	private const string AssetsFolder = "Assets";
	private const uint BackgroundArgb = 0xFFFFD9BF; // the package's splash background (Package.appxmanifest)
	private const uint DotArgb = 0xFFD9D2C4; // App.xaml DotIdle
	private const uint ActiveDotArgb = 0xFF5B57E8; // App.xaml Brand

	private static readonly StartPictureLife Life = new();
	private static readonly WindowProc Proc = OnMessage; // held in a field: Windows keeps only the pointer
	private static readonly Stopwatch Shown = new();
	private static Mutex? _firstStart; // held for the process's life
	private static Canvas? _canvas;
	private static int _turns;

	private delegate nint WindowProc(nint window, uint message, nint wParam, nint lParam);

	/// <summary>Shows the picture, unless Dino already runs in this session (the open window comes to the front instead). Returns at once.</summary>
	internal static void Show()
	{
		try
		{
			_firstStart = new Mutex(initiallyOwned: false, StartPicturePlan.MutexName, out bool first);
			if (!first)
			{
				return;
			}

			var thread = new Thread(Run) { IsBackground = true, Name = nameof(StartPicture) };
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
		}
		catch (Exception)
		{
			// no-fallback: no counter exists yet, and a start without the picture is what every start was before
		}
	}

	/// <summary>What the picture did in this start, a <see cref="StartPictureDetail"/> value; <c>start_time</c> carries it. Any thread.</summary>
	internal static string Detail => Life.Detail;

	/// <summary>Takes the picture away, also when it is not up yet. Any thread, any number of times.</summary>
	internal static void Close()
	{
		nint window = Life.AskClose();
		if (window != 0)
		{
			PostMessageW(window, WmClose, 0, 0);
		}
	}

	/// <summary>The app's window takes over: the picture goes when the first page has its first layout, or when the window closes before that.</summary>
	internal static void Follow(Microsoft.Maui.Controls.Window window, Page page)
	{
		window.Created += (_, _) =>
		{
			StartMarks.Mark("window-created");
			StartMarks.Flush();
		};
		window.Destroying += (_, _) => Close();
		page.SizeChanged += OnFirstLayout;

		void OnFirstLayout(object? sender, EventArgs e)
		{
			if (StartPicturePlan.IsLaidOut(page.Width, page.Height))
			{
				page.SizeChanged -= OnFirstLayout;
				StartMarks.Mark("first-layout");
				Close();
			}
		}
	}

	private static void Run()
	{
		nint owner = 0;
		try
		{
			owner = CreateWindowExW(ExToolWindow, OwnerClass, null, StylePopup, 0, 0, 0, 0, 0, 0, 0, 0);
			nint window = owner == 0 ? 0 : Open(owner);
			if (window != 0)
			{
				Pump();
			}
		}
		catch (Exception)
		{
			// no-fallback: no counter exists yet, and a start without the picture is what every start was before
		}
		finally
		{
			Life.AskClose(); // the window is gone: a later Close must not post to a handle Windows may give to another window
			DestroyWindow(owner); // takes an owned window that is still there with it
			_canvas?.Dispose();
			_canvas = null;
		}
	}

	// Makes the window, draws the whole picture into memory and only then shows it, so it never flashes empty. 0 when there is nothing to show.
	private static nint Open(nint owner)
	{
		(PixelRect place, int dpi) = FindPlace();
		nint module = GetModuleHandleW(null);
		var windowClass = new WindowClassEx { Size = Marshal.SizeOf<WindowClassEx>(), Proc = Marshal.GetFunctionPointerForDelegate(Proc), Instance = module, Cursor = LoadCursorW(0, IdcArrow), ClassName = StartPicturePlan.WindowClass };
		if (RegisterClassExW(ref windowClass) == 0)
		{
			return 0;
		}

		nint window = CreateWindowExW(ExNoActivate | ExToolWindow, StartPicturePlan.WindowClass, null, StylePopup, place.X, place.Y, place.Width, place.Height, owner, 0, module, 0);
		if (window == 0)
		{
			return 0;
		}

		_canvas = new Canvas(place.Width, place.Height, dpi);
		_canvas.DrawDots(StartPicturePlan.ActiveDot(_turns));
		if (!Life.TryOpen(window))
		{
			return 0; // the start already ended
		}

		Shown.Start();
		SetTimer(window, TimerId, StartPicturePlan.DotMilliseconds, 0);
		SetWindowPos(window, 0, 0, 0, 0, 0, PosNoSize | PosNoMove | PosNoActivate | PosShowWindow); // not ShowWindow: the process's first ShowWindow takes the shortcut's own "minimised" or "maximised", which belongs to the app's window
		UpdateWindow(window);
		StartMarks.Mark("picture-shown");
		return window;
	}

	// The display the mouse is on: that is where the person just clicked Dino.
	private static (PixelRect Place, int Dpi) FindPlace()
	{
		GetCursorPos(out Point cursor);
		nint monitor = MonitorFromPoint(cursor, MonitorNearest);
		var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
		if (!GetMonitorInfoW(monitor, ref info))
		{
			throw new InvalidOperationException("No display");
		}

		int dpi = GetDpiForMonitor(monitor, EffectiveDpi, out uint dpiX, out _) == 0 ? (int)dpiX : 0;
		NativeRect work = info.Work;
		return (StartPicturePlan.Place(new PixelRect(work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top), dpi), dpi);
	}

	private static void Pump()
	{
		while (GetMessageW(out Message message, 0, 0, 0) > 0)
		{
			DispatchMessageW(ref message);
		}
	}

	private static nint OnMessage(nint window, uint message, nint wParam, nint lParam)
	{
		try
		{
			switch (message)
			{
				case WmPaint:
					Paint(window);
					return 0;
				case WmEraseBackground:
					return 1; // Paint covers every pixel
				case WmMouseActivate:
					return MouseNoActivate;
				case WmTimer:
					OnTurn(window);
					return 0;
				case WmDestroy:
					KillTimer(window, TimerId);
					PostQuitMessage(0);
					return 0;
			}
		}
		catch (Exception)
		{
			// no-fallback: an exception must not reach Windows from a window procedure (it would end the app); the default handling follows
		}

		return DefWindowProcW(window, message, wParam, lParam); // WM_CLOSE destroys the window here
	}

	private static void OnTurn(nint window)
	{
		if (StartPicturePlan.HasExpired(Shown.Elapsed))
		{
			Life.Expire();
			DestroyWindow(window);
			return;
		}

		_canvas?.DrawDots(StartPicturePlan.ActiveDot(++_turns));
		InvalidateRect(window, 0, false);
	}

	private static void Paint(nint window)
	{
		nint screen = BeginPaint(window, out PaintStruct paint);
		try
		{
			_canvas?.CopyTo(screen);
		}
		finally
		{
			EndPaint(window, ref paint);
		}
	}

	/// <summary>The picture in memory: the background and Dino drawn once, the dots drawn again at each turn. Used on the picture's own thread only.</summary>
	private sealed class Canvas : IDisposable
	{
		private readonly int _width;
		private readonly int _height;
		private readonly IReadOnlyList<PixelRect> _dots;
		private readonly nint _token;
		private readonly nint _memory;
		private readonly nint _bitmap;
		private readonly nint _previous;
		private readonly nint _graphics;

		internal Canvas(int width, int height, int dpi)
		{
			(_width, _height) = (width, height);
			_dots = StartPicturePlan.Dots(width, height);
			var input = new GdiplusStartupInput { Version = 1 };
			Check(GdiplusStartup(out _token, ref input, 0));
			nint screen = GetDC(0);
			_memory = CreateCompatibleDC(screen);
			_bitmap = CreateCompatibleBitmap(screen, width, height);
			ReleaseDC(0, screen);
			_previous = SelectObject(_memory, _bitmap);
			Check(GdipCreateFromHDC(_memory, out _graphics));
			Check(GdipGraphicsClear(_graphics, BackgroundArgb));
			DrawDino(dpi);
			GdipSetSmoothingMode(_graphics, SmoothingAntiAlias);
		}

		internal void DrawDots(int active)
		{
			for (int i = 0; i < _dots.Count; i++)
			{
				Fill(_dots[i], BackgroundArgb, square: true); // first the bare background, so the soft edges do not build up turn after turn
				Fill(_dots[i], i == active ? ActiveDotArgb : DotArgb, square: false);
			}

			GdipFlush(_graphics, FlushSync); // CopyTo reads the memory with GDI, outside GDI+
		}

		internal void CopyTo(nint screen) => BitBlt(screen, 0, 0, _width, _height, _memory, 0, 0, CopySource);

		public void Dispose()
		{
			GdipDeleteGraphics(_graphics);
			SelectObject(_memory, _previous);
			DeleteObject(_bitmap);
			DeleteDC(_memory);
			GdiplusShutdown(_token);
		}

		// A missing or unreadable file leaves the background and the dots: still something that moves.
		private void DrawDino(int dpi)
		{
			string folder = Path.Combine(AppContext.BaseDirectory, AssetsFolder);
			string? file = StartPicturePlan.PictureFiles(dpi).Select(name => Path.Combine(folder, name)).FirstOrDefault(File.Exists);
			if (file is null || GdipCreateBitmapFromFile(file, out nint image) != 0)
			{
				return;
			}

			GdipSetInterpolationMode(_graphics, InterpolationHighQualityBicubic);
			GdipDrawImageRectI(_graphics, image, 0, 0, _width, _height);
			GdipDisposeImage(image);
		}

		private void Fill(PixelRect area, uint argb, bool square)
		{
			if (GdipCreateSolidFill(argb, out nint brush) != 0)
			{
				return;
			}

			if (square)
			{
				GdipFillRectangleI(_graphics, brush, area.X - 1, area.Y - 1, area.Width + 2, area.Height + 2);
			}
			else
			{
				GdipFillEllipseI(_graphics, brush, area.X, area.Y, area.Width, area.Height);
			}

			GdipDeleteBrush(brush);
		}

		private static void Check(int status)
		{
			if (status != 0)
			{
				throw new InvalidOperationException($"GDI+ status {status}");
			}
		}
	}

	private const uint ExToolWindow = 0x00000080; // WS_EX_TOOLWINDOW
	private const uint ExNoActivate = 0x08000000; // WS_EX_NOACTIVATE
	private const uint StylePopup = 0x80000000; // WS_POPUP
	private static readonly nint IdcArrow = 32512; // IDC_ARROW
	private const uint WmDestroy = 0x0002;
	private const uint WmPaint = 0x000F;
	private const uint WmClose = 0x0010;
	private const uint WmEraseBackground = 0x0014;
	private const uint WmMouseActivate = 0x0021;
	private const uint WmTimer = 0x0113;
	private const nint MouseNoActivate = 3; // MA_NOACTIVATE
	private const nint TimerId = 1;
	private const uint PosNoSize = 0x0001; // SWP_NOSIZE
	private const uint PosNoMove = 0x0002; // SWP_NOMOVE
	private const uint PosNoActivate = 0x0010; // SWP_NOACTIVATE
	private const uint PosShowWindow = 0x0040; // SWP_SHOWWINDOW
	private const uint MonitorNearest = 2; // MONITOR_DEFAULTTONEAREST
	private const int EffectiveDpi = 0; // MDT_EFFECTIVE_DPI
	private const uint CopySource = 0x00CC0020; // SRCCOPY
	private const int SmoothingAntiAlias = 4; // SmoothingModeAntiAlias
	private const int InterpolationHighQualityBicubic = 7; // InterpolationModeHighQualityBicubic
	private const int FlushSync = 1; // FlushIntentionSync

	[StructLayout(LayoutKind.Sequential)]
	private struct Point
	{
		public int X;
		public int Y;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct NativeRect
	{
		public int Left;
		public int Top;
		public int Right;
		public int Bottom;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MonitorInfo
	{
		public int Size;
		public NativeRect Monitor;
		public NativeRect Work;
		public uint Flags;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct Message
	{
		public nint Window;
		public uint Id;
		public nint WParam;
		public nint LParam;
		public uint Time;
		public Point Cursor;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct PaintStruct
	{
		public nint Screen;
		public int Erase;
		public NativeRect Area;
		public int Restore;
		public int Update;
		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
		public byte[] Reserved;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WindowClassEx
	{
		public int Size;
		public uint Style;
		public nint Proc;
		public int ClassExtra;
		public int WindowExtra;
		public nint Instance;
		public nint Icon;
		public nint Cursor;
		public nint Background;
		public string? MenuName;
		public string ClassName;
		public nint SmallIcon;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct GdiplusStartupInput
	{
		public uint Version;
		public nint DebugEventCallback;
		public int SuppressBackgroundThread;
		public int SuppressExternalCodecs;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandleW(string? name);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint LoadCursorW(nint instance, nint cursorName); // user32 LoadCursorW: a null instance and a MAKEINTRESOURCE id load a system cursor

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern ushort RegisterClassExW(ref WindowClassEx windowClass);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint CreateWindowExW(uint exStyle, string className, string? title, uint style, int x, int y, int width, int height, nint owner, nint menu, nint instance, nint data);

	[DllImport("user32.dll")]
	private static extern bool DestroyWindow(nint window);

	[DllImport("user32.dll")]
	private static extern nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

	[DllImport("user32.dll")]
	private static extern bool UpdateWindow(nint window);

	[DllImport("user32.dll")]
	private static extern bool InvalidateRect(nint window, nint area, bool erase);

	[DllImport("user32.dll")]
	private static extern nint SetTimer(nint window, nint id, uint milliseconds, nint callback);

	[DllImport("user32.dll")]
	private static extern bool KillTimer(nint window, nint id);

	[DllImport("user32.dll")]
	private static extern int GetMessageW(out Message message, nint window, uint first, uint last);

	[DllImport("user32.dll")]
	private static extern nint DispatchMessageW(ref Message message);

	[DllImport("user32.dll")]
	private static extern bool PostMessageW(nint window, uint message, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	private static extern void PostQuitMessage(int exitCode);

	[DllImport("user32.dll")]
	private static extern nint BeginPaint(nint window, out PaintStruct paint);

	[DllImport("user32.dll")]
	private static extern bool EndPaint(nint window, ref PaintStruct paint);

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out Point point);

	[DllImport("user32.dll")]
	private static extern nint MonitorFromPoint(Point point, uint flags);

	[DllImport("user32.dll")]
	private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);

	[DllImport("shcore.dll")]
	private static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);

	[DllImport("user32.dll")]
	private static extern nint GetDC(nint window);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(nint window, nint screen);

	[DllImport("gdi32.dll")]
	private static extern nint CreateCompatibleDC(nint screen);

	[DllImport("gdi32.dll")]
	private static extern nint CreateCompatibleBitmap(nint screen, int width, int height);

	[DllImport("gdi32.dll")]
	private static extern nint SelectObject(nint memory, nint item);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(nint item);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(nint memory);

	[DllImport("gdi32.dll")]
	private static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, uint operation);

	[DllImport("gdiplus.dll")]
	private static extern int GdiplusStartup(out nint token, ref GdiplusStartupInput input, nint output);

	[DllImport("gdiplus.dll")]
	private static extern void GdiplusShutdown(nint token);

	[DllImport("gdiplus.dll")]
	private static extern int GdipCreateFromHDC(nint memory, out nint graphics);

	[DllImport("gdiplus.dll")]
	private static extern int GdipDeleteGraphics(nint graphics);

	[DllImport("gdiplus.dll")]
	private static extern int GdipFlush(nint graphics, int intention);

	[DllImport("gdiplus.dll")]
	private static extern int GdipGraphicsClear(nint graphics, uint argb);

	[DllImport("gdiplus.dll")]
	private static extern int GdipSetSmoothingMode(nint graphics, int mode);

	[DllImport("gdiplus.dll")]
	private static extern int GdipSetInterpolationMode(nint graphics, int mode);

	[DllImport("gdiplus.dll", CharSet = CharSet.Unicode)]
	private static extern int GdipCreateBitmapFromFile(string file, out nint image);

	[DllImport("gdiplus.dll")]
	private static extern int GdipDrawImageRectI(nint graphics, nint image, int x, int y, int width, int height);

	[DllImport("gdiplus.dll")]
	private static extern int GdipDisposeImage(nint image);

	[DllImport("gdiplus.dll")]
	private static extern int GdipCreateSolidFill(uint argb, out nint brush);

	[DllImport("gdiplus.dll")]
	private static extern int GdipDeleteBrush(nint brush);

	[DllImport("gdiplus.dll")]
	private static extern int GdipFillRectangleI(nint graphics, nint brush, int x, int y, int width, int height);

	[DllImport("gdiplus.dll")]
	private static extern int GdipFillEllipseI(nint graphics, nint brush, int x, int y, int width, int height);
}
