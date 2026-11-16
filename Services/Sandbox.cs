using System.IO;

namespace SocRcManager.Services;

/// <summary>
/// Modo aislado para las pruebas de interfaz (solo en compilaciones Debug): con la variable de
/// entorno <c>SOC_SANDBOX</c> definida, la aplicacion no toca nada de verdad del usuario.
/// </summary>
/// <remarks>
/// <para>Ajustes, conexiones, arbol y registro de errores van a otra carpeta: la ruta que traiga
/// <c>SOC_SANDBOX</c> si es absoluta, o <c>%TEMP%\sOCRCManager-sandbox</c> si trae otra cosa
/// (p. ej. <c>1</c>).</para>
///
/// <para>Y no sale nada del equipo: no se conecta a ningun servidor (constitucion general 8.4: un
/// clic perdido en una prueba abrio una vez una sesion RDP real de trabajo) ni se entra en Google
/// Drive u OneDrive. La ventana no se activa al abrir, para no quitarle el foco a quien este
/// trabajando mientras corren las pruebas.</para>
///
/// <para>En Release no existe: <see cref="IsOn"/> es siempre falso y la variable no hace nada.</para>
/// </remarks>
public static class Sandbox
{
    public const string Variable = "SOC_SANDBOX";

#if DEBUG
    /// <summary>Si esta en modo aislado. Lo decide <see cref="Apply()"/>, lo primero al arrancar.</summary>
    public static bool IsOn { get; internal set; }
#else
    public static bool IsOn => false;
#endif

    /// <summary>Carpeta de datos del modo aislado (null fuera de el).</summary>
    public static string? Folder { get; private set; }

    /// <summary>
    /// Al arrancar, antes de leer nada: redirige los datos a la carpeta aislada y, si esta en modo
    /// aislado, pone la puerta del foco (<see cref="GuardFocus"/>).
    /// </summary>
    public static void Apply()
    {
        Apply(Environment.GetEnvironmentVariable(Variable));
        if (!IsOn)
            return;
        GuardFocus();
        if (Environment.GetEnvironmentVariable(ForegroundVariable) != "1")
            ReturnForeground();
    }

    /// <summary>
    /// Con <c>SOC_SANDBOX_FOREGROUND=1</c> la aplicacion de pruebas se puede quedar el primer plano
    /// (las pruebas que teclean Mayus+F10 la traen al frente a proposito).
    /// </summary>
    public const string ForegroundVariable = "SOC_SANDBOX_FOREGROUND";

    /// <summary>Con el valor de la variable (las pruebas lo pasan directamente). En Release no hace nada.</summary>
    internal static void Apply(string? value)
    {
#if DEBUG
        if (value is not { Length: > 0 })
            return;
        IsOn = true;
        value = value.Trim();
        Folder = Path.IsPathFullyQualified(value) ? value : Path.Combine(Path.GetTempPath(), "sOCRCManager-sandbox");
        Directory.CreateDirectory(Folder);

        Store.Folder = Folder;
        AppSettings.FilePath = Path.Combine(Folder, "settings.json");
        AppLog.Folder = Folder;

        QuietWindows();
#endif
    }

    private static bool _quiet;

    /// <summary>
    /// Ninguna ventana propia se activa al abrirse (tampoco los dialogos modales), para no quitarle el
    /// primer plano a quien este trabajando mientras corren las pruebas. Una vez por proceso.
    /// </summary>
    internal static void QuietWindows()
    {
        if (_quiet)
            return;
        _quiet = true;
        foreach (var type in typeof(Sandbox).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(System.Windows.Window)) && !t.IsAbstract))
            System.Windows.Window.ShowActivatedProperty.OverrideMetadata(type, new System.Windows.FrameworkPropertyMetadata(false));
    }

    private static bool _focusGuarded;

    /// <summary>
    /// La puerta del foco del modo aislado: mientras la aplicacion no tenga el primer plano, ningun
    /// control coge el foco del teclado. Una vez por proceso, y solo desde el arranque de verdad
    /// (<see cref="Apply()"/>), no en el banco de pruebas de logica.
    /// </summary>
    /// <remarks>
    /// <para>Por que: al pulsar un boton por UI Automation (Invoke, Select, Close…), Windows le da a la
    /// aplicacion permiso para pasar al frente durante un momento. En WPF dar el foco a un control
    /// (<c>NameBox.Focus()</c> al abrir el editor, la casilla de la frase, la sesion al volver a su
    /// pestaña…) llama a <c>SetFocus</c> de Win32, que activa la ventana, y con ese permiso pasa al
    /// frente. Es una de las vias, no la unica: ver <see cref="ReturnForeground"/>.</para>
    /// <para>Cancelar <c>PreviewGotKeyboardFocus</c> corta antes de que WPF pida el foco a Win32; el
    /// foco logico (FocusManager) se queda, asi que al activar la ventana a mano el foco vuelve a su
    /// sitio. Si la aplicacion ya tiene el primer plano (la prueba de Mayus+F10 la trae a proposito),
    /// el foco funciona como siempre.</para>
    /// </remarks>
    internal static void GuardFocus()
    {
        if (_focusGuarded)
            return;
        _focusGuarded = true;
        System.Windows.EventManager.RegisterClassHandler(typeof(System.Windows.UIElement), System.Windows.Input.Keyboard.PreviewGotKeyboardFocusEvent,
            new System.Windows.Input.KeyboardFocusChangedEventHandler((_, e) =>
            {
                if (BlocksFocus(IsOn, OwnsForeground()))
                    e.Handled = true;
            }));
    }

    /// <summary>Si la puerta del foco corta este cambio de foco: en modo aislado y sin el primer plano.</summary>
    internal static bool BlocksFocus(bool sandbox, bool ownsForeground) => sandbox && !ownsForeground;

    /// <summary>Si la ventana en primer plano es de este proceso.</summary>
    internal static bool OwnsForeground()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return false;
        GetWindowThreadProcessId(hwnd, out var pid);
        return pid == Environment.ProcessId;
    }

    // ------------------------------------------------------------------ Devolver el primer plano

    private static WinEventProc? _onForeground;
    private static IntPtr _lastForeign;

    /// <summary>
    /// En modo aislado, si una ventana de la aplicacion pasa al primer plano, se le devuelve al
    /// instante a la ventana de otro programa que lo tenia (siendo la del primer plano, Windows deja).
    /// </summary>
    /// <remarks>
    /// <para>La puerta del foco (<see cref="GuardFocus"/>) no basta: la tanda del 2026-11-16 con ella
    /// puesta siguio pasando al frente en los dialogos (Ajustes, Acerca de, el editor) y al sacar una
    /// pestaña, de 0,3 a 16 s por prueba. Al pulsar por UI Automation, Windows le da permiso a la
    /// aplicacion para pasar al frente, y lo aprovecha cualquier activacion de WPF (abrir y cerrar
    /// dialogos modales, volver a la ventana dueña…), no solo dar el foco: no hay un sitio unico que
    /// cortar. Lo seguro es mirar el resultado (EVENT_SYSTEM_FOREGROUND) y deshacerlo.</para>
    /// <para>Solo con <see cref="Apply()"/> en el arranque de verdad, una vez por proceso; nunca en
    /// el banco de pruebas de logica ni en Release.</para>
    /// </remarks>
    internal static void ReturnForeground()
    {
        if (_onForeground is not null)
            return;
        _lastForeign = GetForegroundWindow();
        _onForeground = (_, _, hwnd, _, _, _, _) =>
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            var target = ForegroundChanged(hwnd, pid, Environment.ProcessId, ref _lastForeign, IsWindow);
            if (target != IntPtr.Zero)
                SetForegroundWindow(target);
        };
        // Fuera de proceso: llega por la cola de mensajes del hilo de interfaz (este). Vive lo que
        // el proceso (el delegado se guarda en un campo estatico para que no lo recoja el GC).
        SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero, _onForeground, 0, 0, WinEventOutOfContext);
    }

    /// <summary>
    /// Una ventana ha pasado al primer plano: si es de otro programa se apunta; si es de este y hay
    /// a quien devolverselo, devuelve esa ventana (si no, cero).
    /// </summary>
    internal static IntPtr ForegroundChanged(IntPtr hwnd, int pid, int ownPid, ref IntPtr lastForeign, Func<IntPtr, bool> isWindow)
    {
        if (hwnd == IntPtr.Zero)
            return IntPtr.Zero;
        if (pid != ownPid)
        {
            lastForeign = hwnd;
            return IntPtr.Zero;
        }
        return lastForeign != IntPtr.Zero && isWindow(lastForeign) ? lastForeign : IntPtr.Zero;
    }

    private const uint EventSystemForeground = 0x0003;
    private const uint WinEventOutOfContext = 0x0000;

    private delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc callback, uint processId, uint threadId, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
}
