using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SocRcManager.Localization;
using SocRcManager.Services;

namespace SocRcManager.Files;

/// <summary>Una fila del panel.</summary>
public sealed class FileRow(FileEntry entry)
{
    public FileEntry Entry { get; } = entry;
    public string Name => Entry.Name;
    public string Glyph => Entry.IsDirectory ? "" : "";
    public string SizeText => Entry.IsDirectory ? string.Empty : FileRules.SizeText(Entry.Size);
    public string DateText => Entry.Modified?.ToString("g", CultureInfo.CurrentCulture) ?? string.Empty;
    public string ModeText => Entry.ModeText;
    public string OwnerText => Entry.Owner is null ? string.Empty : Entry.Group is null ? Entry.Owner : $"{Entry.Owner}:{Entry.Group}";
}

/// <summary>
/// Un lado del explorador: la ruta, la lista y los botones. Navegar (doble clic, Intro, ↑,
/// Retroceso), crear carpeta (F7), renombrar (F2), borrar (Supr) y pedir la transferencia al otro
/// lado (F5, el boton o arrastrar; al remoto tambien desde el Explorador de Windows). Quien
/// transfiere es <see cref="FileBrowserControl"/>.
/// </summary>
public partial class FilePane : UserControl
{
    private IFileSide? _side;
    private CancellationTokenSource? _listing;

    public FilePane()
    {
        InitializeComponent();
        UpButton.ToolTip = Loc.Get("FilesUp");
        RefreshButton.ToolTip = Loc.Get("FilesRefresh");
        NewFolderButton.ToolTip = Loc.Get("FilesNewFolder");
        RenameButton.ToolTip = Loc.Get("FilesRename");
        DeleteButton.ToolTip = Loc.Get("FilesDelete");
        NameColumn.Header = Loc.Get("FilesName");
        SizeColumn.Header = Loc.Get("FilesSize");
        DateColumn.Header = Loc.Get("FilesModified");
        ModeColumn.Header = Loc.Get("PermsPermissions");
        OwnerColumn.Header = Loc.Get("PermsOwner");
        PermissionsButton.ToolTip = Loc.Get("PermsTooltip");
        OpenButton.ToolTip = Loc.Get("FilesOpen");
        EditButton.ToolTip = Loc.Get("FilesEdit");
        CopyPathButton.ToolTip = Loc.Get("FilesCopyPath");
        HiddenButton.ToolTip = Loc.Get("FilesHidden");
        SizeChanged += (_, _) => FitNameColumn();
    }

    public IFileSide? Side => _side;

    public string CurrentPath { get; private set; } = string.Empty;

    /// <summary>Lo seleccionado, o nada.</summary>
    public IReadOnlyList<FileEntry> SelectedEntries => List.SelectedItems.OfType<FileRow>().Select(r => r.Entry).ToList();

    /// <summary>El usuario quiere llevar estos elementos al otro lado.</summary>
    public event Action<IReadOnlyList<FileEntry>>? TransferRequested;

    /// <summary>Remoto: abrir este fichero de texto en el editor integrado.</summary>
    public event Action<FileEntry>? EditRequested;

    /// <summary>Remoto: bajar una copia y abrirla con el programa por defecto de Windows.</summary>
    public event Action<FileEntry>? OpenExternalRequested;

    /// <summary>Enseñar los ficheros ocultos (punto delante; en local, atributo oculto).</summary>
    public bool ShowHidden
    {
        get => HiddenButton.IsChecked == true;
        set => HiddenButton.IsChecked = value;
    }

    /// <summary>Han soltado aqui elementos del otro panel: bajarlos o subirlos a esa carpeta (la que se ve o la de debajo).</summary>
    public event Action<FilePane, IReadOnlyList<FileEntry>, string>? DroppedFrom;

    /// <summary>Remoto: han soltado ficheros o carpetas del Explorador de Windows; subirlos a esa carpeta.</summary>
    public event Action<IReadOnlyList<FileEntry>, string>? FilesDropped;

    public event Action<string>? Failed;

    public void Attach(IFileSide side, string title, string transferTooltip)
    {
        _side = side;
        SideTitle.Text = title;
        TransferButton.ToolTip = transferTooltip;
        TransferButton.Content = side.IsLocal ? "" : "";
        EditButton.Visibility = side.IsLocal ? Visibility.Collapsed : Visibility.Visible;
        _ = NavigateAsync(side.InitialDirectory);
    }

    /// <summary>Doble clic o Intro: carpeta → entrar; fichero local → programa por defecto; fichero remoto → editor si es texto, si no el programa por defecto con una copia.</summary>
    private void OpenEntry(FileEntry entry)
    {
        if (_side is null)
            return;
        if (_side.IsLocal)
        {
            try { Dialogs.Start(new System.Diagnostics.ProcessStartInfo(entry.FullPath) { UseShellExecute = true }); }
            catch (Exception ex) { PaneStatus.Text = ex.Message.ReplaceLineEndings(" "); }
        }
        else if (FileRules.LooksLikeText(entry))
            EditRequested?.Invoke(entry);
        else
            OpenExternalRequested?.Invoke(entry);
    }

    private void OnOpenClick(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is FileRow { Entry: { IsDirectory: false } entry })
        {
            if (_side?.IsLocal == false) OpenExternalRequested?.Invoke(entry);
            else OpenEntry(entry);
        }
        else if (List.SelectedItem is FileRow { Entry.IsDirectory: true } dir)
            _ = NavigateAsync(dir.Entry.FullPath);
    }

    private void OnEditClick(object sender, RoutedEventArgs e)
    {
        if (List.SelectedItem is FileRow { Entry: { IsDirectory: false } entry })
            EditRequested?.Invoke(entry);
    }

    private void OnCopyPathClick(object sender, RoutedEventArgs e)
    {
        var paths = SelectedEntries.Select(x => x.FullPath).ToList();
        if (paths.Count == 0 && CurrentPath.Length > 0)
            paths.Add(CurrentPath);
        if (paths.Count > 0)
        {
            SetClipboard(string.Join(Environment.NewLine, paths));
            PaneStatus.Text = Loc.Format("FilesPathCopied", paths.Count);
        }
    }

    /// <summary>Copiar al portapapeles de Windows (las pruebas no tocan el de verdad).</summary>
    internal static Action<string> SetClipboard { get; set; } = Clipboard.SetText;

    private void OnHiddenClick(object sender, RoutedEventArgs e) => _ = RefreshAsync();

    private void FitNameColumn() =>
        NameColumn.Width = Math.Max(120, ActualWidth - SizeColumn.Width - DateColumn.Width - ModeColumn.Width - OwnerColumn.Width - 40);

    /// <summary>En un servidor Unix se enseñan permisos y propietario, y el boton para cambiarlos.</summary>
    private void ShowUnixColumns(bool unix)
    {
        var show = unix && ModeColumn.Width == 0;
        var hide = !unix && ModeColumn.Width > 0;
        if (show) { ModeColumn.Width = 90; OwnerColumn.Width = 110; }
        if (hide) { ModeColumn.Width = 0; OwnerColumn.Width = 0; }
        PermissionsButton.Visibility = unix ? Visibility.Visible : Visibility.Collapsed;
        if (show || hide)
            FitNameColumn();
    }

    private async void OnPermissionsClick(object sender, RoutedEventArgs e)
    {
        if (_side is not RemoteSide remote || SelectedEntries.Count == 0)
            return;
        var entries = SelectedEntries;
        var dialog = new PermissionsWindow(Window.GetWindow(this)!, entries);
        if (Dialogs.ShowModal(dialog) != true || dialog.Change is not { } change || (!change.ChangeMode && !change.ChangeOwner))
            return;
        string result;
        try
        {
            foreach (var entry in entries)
                await FileRules.ApplyPermissionsAsync(remote, entry, change, CancellationToken.None);
            result = Loc.Get("PermsApplied");
        }
        catch (Exception ex)
        {
            result = ex.Message.ReplaceLineEndings(" ");
        }
        // Al volver a listar, la barra enseña la cuenta: el resultado va despues para que se vea.
        await RefreshAsync();
        PaneStatus.Text = result;
    }

    public async Task NavigateAsync(string path)
    {
        if (_side is null)
            return;
        _listing?.Cancel();
        var cts = _listing = new CancellationTokenSource();
        try
        {
            var listed = await _side.ListAsync(path, cts.Token);
            if (cts.IsCancellationRequested)
                return;
            var showHidden = ShowHidden || path.Length == 0;
            var entries = showHidden ? listed : listed.Where(e => !FileRules.IsHidden(e, _side.IsLocal)).ToList();
            CurrentPath = path;
            PathBox.Text = path.Length == 0 ? Loc.Get("FilesThisPc") : path;
            List.ItemsSource = entries
                .OrderByDescending(e => e.IsDirectory)
                .ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(e => new FileRow(e))
                .ToList();
            PaneStatus.Text = Loc.Format("FilesCount", entries.Count(e => e.IsDirectory), entries.Count(e => !e.IsDirectory));
            ShowUnixColumns(_side is RemoteSide { Fs.SupportsPermissions: true } && entries.Any(e => e.Mode is not null));
            if (List.Items.Count > 0)
                List.ScrollIntoView(List.Items[0]);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            PaneStatus.Text = ex.Message.ReplaceLineEndings(" ");
            Failed?.Invoke(ex.Message);
        }
    }

    public Task RefreshAsync() => NavigateAsync(CurrentPath);

    private async Task GoUpAsync()
    {
        if (_side is null)
            return;
        var parent = _side.Parent(CurrentPath);
        if (parent != CurrentPath)
            await NavigateAsync(parent);
    }

    private async Task OpenSelectedAsync()
    {
        if (List.SelectedItem is FileRow { Entry.IsDirectory: true } row)
            await NavigateAsync(row.Entry.FullPath);
        else if (List.SelectedItem is FileRow file)
            OpenEntry(file.Entry);
    }

    private void OnUpClick(object sender, RoutedEventArgs e) => _ = GoUpAsync();

    private void OnRefreshClick(object sender, RoutedEventArgs e) => _ = RefreshAsync();

    private void OnTransferClick(object sender, RoutedEventArgs e)
    {
        if (SelectedEntries.Count > 0)
            TransferRequested?.Invoke(SelectedEntries);
    }

    private async void OnNewFolderClick(object sender, RoutedEventArgs e)
    {
        if (_side is null || CurrentPath.Length == 0)
            return;
        var name = PromptWindow.Ask(Window.GetWindow(this)!, Loc.Get("FilesNewFolder"), Loc.Get("FolderName"), string.Empty);
        if (string.IsNullOrWhiteSpace(name))
            return;
        try
        {
            await _side.CreateDirectoryAsync(_side.Combine(CurrentPath, name.Trim()), CancellationToken.None);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            PaneStatus.Text = ex.Message.ReplaceLineEndings(" ");
        }
    }

    private async void OnRenameClick(object sender, RoutedEventArgs e)
    {
        if (_side is null || List.SelectedItem is not FileRow row || CurrentPath.Length == 0)
            return;
        var name = PromptWindow.Ask(Window.GetWindow(this)!, Loc.Get("FilesRename"), Loc.Get("FilesName"), row.Entry.Name);
        if (string.IsNullOrWhiteSpace(name) || name.Trim() == row.Entry.Name)
            return;
        try
        {
            await _side.RenameAsync(row.Entry.FullPath, _side.Combine(CurrentPath, name.Trim()), CancellationToken.None);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            PaneStatus.Text = ex.Message.ReplaceLineEndings(" ");
        }
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_side is null || SelectedEntries.Count == 0 || CurrentPath.Length == 0)
            return;
        var entries = SelectedEntries;
        var what = entries.Count == 1 ? entries[0].Name : Loc.Format("FilesItems", entries.Count);
        if (!PromptWindow.Confirm(Window.GetWindow(this)!, Loc.Get("Delete"), Loc.Format("FilesDeleteConfirm", what)))
            return;
        string? error = null;
        try
        {
            foreach (var entry in entries)
                await FileRules.DeleteRecursiveAsync(_side, entry, CancellationToken.None);
        }
        catch (Exception ex)
        {
            error = ex.Message.ReplaceLineEndings(" ");
        }
        // Al volver a listar, la barra enseña la cuenta: el error va despues para que se vea.
        await RefreshAsync();
        if (error is not null)
            PaneStatus.Text = error;
    }

    private void OnPathKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            _ = NavigateAsync(PathBox.Text.Trim());
        }
    }

    private void OnListDoubleClick(object sender, MouseButtonEventArgs e) => _ = OpenSelectedAsync();

    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter: e.Handled = true; _ = OpenSelectedAsync(); break;
            case Key.Back: e.Handled = true; _ = GoUpAsync(); break;
            case Key.F5: e.Handled = true; OnTransferClick(sender, e); break;
            case Key.F7: e.Handled = true; OnNewFolderClick(sender, e); break;
            case Key.F2: e.Handled = true; OnRenameClick(sender, e); break;
            case Key.Delete: e.Handled = true; OnDeleteClick(sender, e); break;
        }
    }

    // ------------------------------------------------------------------ arrastrar entre paneles

    private Point _dragStart;
    private bool _dragArmed;

    private void OnListMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(List);
        _dragArmed = ItemUnder(e.OriginalSource as DependencyObject) is not null;
    }

    private void OnListMouseMove(object sender, MouseEventArgs e) => TryStartDrag(e.LeftButton == MouseButtonState.Pressed, e.GetPosition(List));

    /// <summary>Con el boton pulsado sobre un elemento y el raton movido lo bastante, empieza a arrastrar lo seleccionado.</summary>
    internal void TryStartDrag(bool leftPressed, Point position)
    {
        if (!_dragArmed || !leftPressed || SelectedEntries.Count == 0)
            return;
        var delta = position - _dragStart;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;
        _dragArmed = false;
        StartDrag(List, new DataObject(typeof(FileDrag), new FileDrag(this, SelectedEntries)));
    }

    /// <summary>El arrastrar de Windows (bucle propio hasta soltar).</summary>
    internal static Action<DependencyObject, DataObject> StartDrag { get; set; } = (source, data) => DragDrop.DoDragDrop(source, data, DragDropEffects.Copy);

    // ------------------------------------------------------------------ soltar (del otro panel o del Explorador)

    /// <summary>
    /// La fila de la carpeta sobre la que se va a soltar lo lleva a true (la plantilla la resalta);
    /// se apaga al salir, al soltar o al pasar a otra fila.
    /// </summary>
    public static readonly DependencyProperty IsDropTargetProperty =
        DependencyProperty.RegisterAttached("IsDropTarget", typeof(bool), typeof(FilePane), new PropertyMetadata(false));

    public static bool GetIsDropTarget(DependencyObject element) => (bool)element.GetValue(IsDropTargetProperty);

    public static void SetIsDropTarget(DependencyObject element, bool value) => element.SetValue(IsDropTargetProperty, value);

    private ListViewItem? _dropItem;

    /// <summary>Que se suelta y a donde: elementos del otro panel, rutas del Explorador (solo en el remoto), o nada.</summary>
    private (FileDrag? Drag, IReadOnlyList<string>? Paths, string? Target, ListViewItem? Item) WhatDrops(DragEventArgs e)
    {
        var item = ItemUnder(e.OriginalSource as DependencyObject);
        var target = DropRules.TargetDirectory((item?.Content as FileRow)?.Entry, CurrentPath);
        if (target is null || _side is null)
            return default;
        if (e.Data.GetData(typeof(FileDrag)) is FileDrag drag)
            return ReferenceEquals(drag.Source, this) ? default : (drag, null, target, item);
        if (!_side.IsLocal && (e.AllowedEffects & DragDropEffects.Copy) != 0 && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
            return (null, paths, target, item);
        return default;
    }

    private void OnListDragOver(object sender, DragEventArgs e)
    {
        var (drag, paths, target, item) = WhatDrops(e);
        var accepts = drag is not null || paths is not null;
        e.Effects = accepts ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
        // Sobre una carpeta se resalta esa fila; si va a la carpeta que se ve, el marco del panel.
        var intoItem = accepts && item is not null && target != CurrentPath;
        ShowDropTarget(intoItem ? item : null, accepts && !intoItem);
    }

    private void OnListDragLeave(object sender, DragEventArgs e) => ShowDropTarget(null, false);

    private void OnListDrop(object sender, DragEventArgs e)
    {
        ShowDropTarget(null, false);
        var (drag, paths, target, _) = WhatDrops(e);
        if (drag is not null)
        {
            e.Handled = true;
            DroppedFrom?.Invoke(drag.Source, drag.Entries, target!);
        }
        else if (paths is not null)
        {
            e.Handled = true;
            var entries = DropRules.FromWindowsPaths(paths);
            if (entries.Count > 0)
                FilesDropped?.Invoke(entries, target!);
        }
    }

    private void ShowDropTarget(ListViewItem? item, bool frame)
    {
        if (_dropItem is not null && !ReferenceEquals(_dropItem, item))
            SetIsDropTarget(_dropItem, false);
        _dropItem = item;
        if (item is not null)
            SetIsDropTarget(item, true);
        if (frame)
            DropFrame.SetResourceReference(Border.BorderBrushProperty, "Primary");
        else
            DropFrame.BorderBrush = System.Windows.Media.Brushes.Transparent;
    }

    private static ListViewItem? ItemUnder(DependencyObject? source)
    {
        while (source is not null && source is not ListViewItem)
            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
        return source as ListViewItem;
    }

    internal sealed record FileDrag(FilePane Source, IReadOnlyList<FileEntry> Entries);
}
