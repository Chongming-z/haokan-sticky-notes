using System.Windows;
using Forms = System.Windows.Forms;

namespace HaokanStickyNotes;

public partial class App : System.Windows.Application
{
    private readonly StickyNoteStore store = new();
    private readonly List<MainWindow> windows = [];
    private Mutex? singleInstanceMutex;
    private Forms.NotifyIcon? trayIcon;
    private bool storeLoaded;
    private bool ownsSingleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        singleInstanceMutex = new Mutex(initiallyOwned: true, "Local\\HaokanStickyNotes.Native.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            StartupLog.Write("Another instance is already running. Exiting duplicate startup.");
            Shutdown(0);
            return;
        }
        ownsSingleInstanceMutex = true;

        base.OnStartup(e);
        StartupLog.Write("App startup.");
        DispatcherUnhandledException += (_, args) =>
        {
            StartupLog.Write("Dispatcher unhandled exception.", args.Exception);
            args.Handled = true;
            System.Windows.MessageBox.Show(args.Exception.Message, "好看便签启动失败");
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                StartupLog.Write("AppDomain unhandled exception.", exception);
            }
        };

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        store.Load();
        storeLoaded = true;
        StartupLog.Write($"Store loaded. Notes={store.Notes.Count}, Categories={store.Categories.Count}.");

        Dispatcher.BeginInvoke(new Action(ShowInitialNotes));
        Dispatcher.BeginInvoke(new Action(EnsureTray));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        StartupLog.Write($"App exiting. Code={e.ApplicationExitCode}.");
        trayIcon?.Dispose();
        if (storeLoaded)
        {
            store.Save();
        }

        if (ownsSingleInstanceMutex)
        {
            singleInstanceMutex?.ReleaseMutex();
        }
        singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    public void OpenNote(StickyNote note)
    {
        try
        {
            StartupLog.Write($"Open note requested. Note={note.Id}, Hidden={note.IsHidden}.");
            var existing = windows.FirstOrDefault(window => window.Note.Id == note.Id);
            if (existing is not null)
            {
                existing.Show();
                existing.Activate();
                StartupLog.Write($"Existing note activated. Note={note.Id}.");
                return;
            }

            StartupLog.Write($"Creating MainWindow. Note={note.Id}.");
            var window = new MainWindow(store, note);
            StartupLog.Write($"MainWindow created. Note={note.Id}.");
            window.Loaded += (_, _) => StartupLog.Write($"Window loaded. Note={note.Id}.");
            window.ContentRendered += (_, _) =>
            {
                StartupLog.Write($"Window content rendered. Note={note.Id}.");
            };
            window.Closed += (_, _) =>
            {
                StartupLog.Write($"Window closed. Note={note.Id}.");
                windows.Remove(window);
                if (windows.Count == 0 && trayIcon is null)
                {
                    Shutdown();
                }
            };
            windows.Add(window);
            StartupLog.Write($"Showing window. Note={note.Id}.");
            window.Show();
            StartupLog.Write($"Note window shown. Note={note.Id}, Left={window.Left}, Top={window.Top}, Width={window.Width}, Height={window.Height}.");
        }
        catch (Exception error)
        {
            StartupLog.Write($"Open note failed. Note={note.Id}.", error);
            System.Windows.MessageBox.Show(error.ToString(), "HaokanStickyNotes window failed");
        }
    }

    private void ShowInitialNotes()
    {
        StartupLog.Write("ShowInitialNotes requested.");
        OpenPrimaryNote();
    }

    public void OpenNewNote()
    {
        OpenPrimaryNote();
    }

    public void ShowAllNotes()
    {
        OpenPrimaryNote();
    }

    private void OpenPrimaryNote()
    {
        var primaryNote = store.GetPrimaryNote();
        foreach (var window in windows.ToList())
        {
            if (window.Note.Id == primaryNote.Id)
            {
                continue;
            }

            window.Close();
        }

        OpenNote(primaryNote);
    }

    public void EnsureTray()
    {
        if (trayIcon is not null)
        {
            return;
        }

        try
        {
            StartupLog.Write("Creating tray.");
            CreateTray();
            StartupLog.Write("Tray created.");
        }
        catch (Exception error)
        {
            StartupLog.Write("Tray creation failed.", error);
        }
    }

    private void CreateTray()
    {
        trayIcon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "好看便签",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip()
        };

        trayIcon.ContextMenuStrip.Items.Add("新建便签", null, (_, _) => Dispatcher.Invoke(OpenNewNote));
        trayIcon.ContextMenuStrip.Items.Add("显示全部", null, (_, _) => Dispatcher.Invoke(ShowAllNotes));
        trayIcon.ContextMenuStrip.Items.Add("退出", null, (_, _) => Dispatcher.Invoke(Shutdown));
        trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowAllNotes);
    }
}
