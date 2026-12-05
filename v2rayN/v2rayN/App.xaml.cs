using v2rayN.Manager;
using v2rayN.Views;

namespace v2rayN;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App
{
    public static EventWaitHandle ProgramStarted;

    private readonly SubscriptionImportQueue _pendingSubscriptionImports = new();
    private readonly CancellationTokenSource _protocolStartupCancellation = new();
    private WindowsSubscriptionProtocol? _subscriptionProtocol;
    private bool _mainWindowReady;
    private bool _importingSubscription;

    public App()
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    /// <summary>
    /// Open only one process
    /// </summary>
    /// <param name="e"></param>
    protected override void OnStartup(StartupEventArgs e)
    {
        var exePathKey = Utils.GetMd5(Utils.GetExePath());

        var protocolActivation = e.Args.Any(value => value.StartsWith(Global.InnerUriProtocol, StringComparison.OrdinalIgnoreCase));
        var rebootas = !protocolActivation && e.Args.Any(t => t == Global.RebootAs);
        ProgramStarted = new EventWaitHandle(false, EventResetMode.AutoReset, exePathKey, out var bCreatedNew);
        if (!rebootas && !bCreatedNew)
        {
            ProgramStarted.Set();
            var forwarded = true;
            foreach (var argument in e.Args.Where(value => SubscriptionImportUri.TryParse(value, out _)))
            {
                forwarded &= WindowsSubscriptionProtocol.ForwardAsync(exePathKey, argument).GetAwaiter().GetResult();
            }
            if (!forwarded)
            {
                MessageBox.Show("无法将订阅链接发送给正在运行的 v2rayN。请关闭旧客户端后重试，或使用复制订阅链接导入。",
                    "v2rayN", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            Environment.Exit(0);
            return;
        }

        _ = StartSubscriptionProtocolAsync(exePathKey, _protocolStartupCancellation.Token);

        if (!AppManager.Instance.InitApp())
        {
            UI.Show($"Loading GUI configuration file is abnormal,please restart the application{Environment.NewLine}加载GUI配置文件异常,请重启应用");
            Environment.Exit(0);
            return;
        }

        AppManager.Instance.WindowDialog = new WindowDialog();

        AppManager.Instance.InitComponents();

        WindowsSubscriptionProtocol.RegisterCurrentUser();

        RxAppBuilder.CreateReactiveUIBuilder()
            .WithWpf()
            .BuildApp();

        base.OnStartup(e);

        var mainWindowViewModel = new MainWindowViewModel();
        var viewFor = SimpleViewLocator.Instance.ResolveView(mainWindowViewModel);
        viewFor!.ViewModel = mainWindowViewModel;

        var mainWindow = (MainWindow)viewFor;
        MainWindow = mainWindow;
        mainWindow.Loaded += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
        {
            _mainWindowReady = true;
            _ = ProcessSubscriptionImportsAsync();
        }), DispatcherPriority.Background);
        foreach (var argument in e.Args)
        {
            QueueSubscriptionImport(argument);
        }
        mainWindow.Show();
    }

    private async Task StartSubscriptionProtocolAsync(string executableKey, CancellationToken stop)
    {
        for (var attempt = 0; attempt < 50 && !stop.IsCancellationRequested; attempt++)
        {
            try
            {
                _subscriptionProtocol = new WindowsSubscriptionProtocol(executableKey);
                _subscriptionProtocol.Start(QueueSubscriptionImport);
                return;
            }
            catch (IOException) when (attempt < 49)
            {
                // An administrator restart starts the replacement before the old
                // process has finished closing its listener.
                try
                {
                    await Task.Delay(100, stop);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
            catch
            {
                Logging.SaveLog("Unable to start the Windows subscription protocol listener.");
                return;
            }
        }
    }

    private bool QueueSubscriptionImport(string value)
    {
        if (!SubscriptionImportUri.TryParse(value, out var request)
            || !_pendingSubscriptionImports.TryEnqueue(request!))
        {
            return false;
        }
        Dispatcher.BeginInvoke(new Action(() => _ = ProcessSubscriptionImportsAsync()));
        return true;
    }

    private async Task ProcessSubscriptionImportsAsync()
    {
        if (_importingSubscription || !_mainWindowReady
            || MainWindow is not MainWindow mainWindow || mainWindow.ViewModel is not { } viewModel)
        {
            return;
        }
        _importingSubscription = true;
        try
        {
            while (_pendingSubscriptionImports.TryDequeue(out var request))
            {
                try
                {
                    mainWindow.ShowHideWindow(true);
                    await viewModel.ImportSubscriptionAsync(request!);
                }
                catch
                {
                    NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
                }
                finally
                {
                    _pendingSubscriptionImports.Complete(request!);
                }
            }
        }
        finally
        {
            _importingSubscription = false;
        }
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logging.SaveLog("App_DispatcherUnhandledException", e.Exception);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject != null)
        {
            Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _protocolStartupCancellation.Cancel();
        _subscriptionProtocol?.Dispose();
        _protocolStartupCancellation.Dispose();
        Logging.SaveLog("OnExit");
        base.OnExit(e);
        Process.GetCurrentProcess().Kill();
    }
}
