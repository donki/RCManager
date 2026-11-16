using System.Windows.Input;
using SocRcManager.Files;
using SocRcManager.Models;
using SocRcManager.Sessions;

namespace SocRcManager.Tests;

/// <summary>
/// Una prueba contra un servidor SSH de pruebas de verdad (SSH.NET entero: protocolo, SFTP, SCP,
/// shell). Solo corre si <c>RCM_TEST_SSH</c> dice donde esta (<c>127.0.0.1:2222</c>); si no, se
/// salta sola (constitucion general 8.6: las de integracion, detras de una variable de entorno).
/// </summary>
/// <remarks>
/// El servidor es <c>tools/servidor-ssh-pruebas.py</c> (asyncssh, solo 127.0.0.1, prueba/secreto);
/// <c>RCM_TEST_SSH_USER</c> y <c>RCM_TEST_SSH_PASSWORD</c> cambian el usuario y la contraseña. Nunca
/// se apunta a un servidor de trabajo ni a una conexion guardada: el que hay que arrancar es ese.
/// </remarks>
public sealed class SshServerFactAttribute : FactAttribute
{
    public const string Variable = "RCM_TEST_SSH";

    public SshServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable(Variable) is not { Length: > 0 })
            Skip = $"Sin servidor SSH de pruebas ({Variable}=127.0.0.1:2222 con tools/servidor-ssh-pruebas.py)";
    }
}

public sealed class SshIntegrationTests : UiTest
{
    private static Connection Server(ConnectionKind kind, bool scp = false)
    {
        var spec = Environment.GetEnvironmentVariable(SshServerFactAttribute.Variable)!;
        var colon = spec.LastIndexOf(':');
        return new Connection
        {
            Name = "Servidor de pruebas",
            Kind = kind,
            Host = colon > 0 ? spec[..colon] : spec,
            Port = colon > 0 ? int.Parse(spec[(colon + 1)..]) : 22,
            UserName = Environment.GetEnvironmentVariable("RCM_TEST_SSH_USER") ?? "prueba",
            UseScp = scp,
            FilesTimeoutSeconds = 10,
        };
    }

    private static string Password => Environment.GetEnvironmentVariable("RCM_TEST_SSH_PASSWORD") ?? "secreto";

    private sealed class Bytes : IProgress<long>
    {
        public long Total;
        public void Report(long value) => Interlocked.Add(ref Total, value);
    }

    private static async Task Transfers(bool scp)
    {
        var ct = CancellationToken.None;
        using var fs = await SftpFileSystem.ConnectAsync(Server(ConnectionKind.Sftp, scp), Password, ct);
        Assert.True(fs.SupportsPermissions);
        Assert.Equal("/", fs.InitialDirectory);

        var dir = "/rcm-" + (scp ? "scp" : "sftp") + "-" + Guid.NewGuid().ToString("N")[..8];
        await fs.CreateDirectoryAsync(dir, ct);
        try
        {
            // Subir 300 KB (varios bloques) y ver el progreso y el tamaño en el listado.
            using var tmp = new TempDir();
            var content = new byte[300 * 1024];
            new Random(7).NextBytes(content);
            var local = Path.Combine(tmp.Path, "origen.bin");
            File.WriteAllBytes(local, content);
            var up = new Bytes();
            await fs.UploadAsync(local, dir + "/datos.bin", up, ct);
            Assert.Equal(content.Length, up.Total);

            var list = await fs.ListAsync(dir, ct);
            var entry = Assert.Single(list);
            Assert.Equal("datos.bin", entry.Name);
            Assert.Equal(dir + "/datos.bin", entry.FullPath);
            Assert.False(entry.IsDirectory);
            Assert.Equal(content.Length, entry.Size);

            // Bajarlo y que sea igual byte a byte.
            var back = Path.Combine(tmp.Path, "vuelta.bin");
            var down = new Bytes();
            await fs.DownloadAsync(dir + "/datos.bin", back, down, ct);
            Assert.Equal(content, File.ReadAllBytes(back));
            Assert.Equal(content.Length, down.Total);

            // chmod y chown (por numero, por SFTP; por nombre, con chown por SSH).
            await fs.ChangeModeAsync(dir + "/datos.bin", Convert.ToInt32("750", 8), ct);
            await fs.ChangeOwnerAsync(dir + "/datos.bin", "33", "33", ct);
            entry = Assert.Single(await fs.ListAsync(dir, ct));
            Assert.Equal("rwxr-x---", entry.ModeText);
            Assert.Equal(("33", "33"), (entry.Owner, entry.Group));

            await fs.ChangeOwnerAsync(dir + "/datos.bin", "root", "staff", ct);
            entry = Assert.Single(await fs.ListAsync(dir, ct));
            Assert.Equal(("0", "50"), (entry.Owner, entry.Group));
            var bad = await Assert.ThrowsAsync<IOException>(() => fs.ChangeOwnerAsync(dir + "/datos.bin", "nadie-asi", "", ct));
            Assert.Contains("invalid user", bad.Message);

            // Fecha, renombrar, stat y borrar.
            var when = new DateTime(2024, 5, 6, 7, 8, 9, DateTimeKind.Local);
            await fs.SetModifiedAsync(dir + "/datos.bin", when, ct);
            await fs.RenameAsync(dir + "/datos.bin", dir + "/otro nombre.bin", ct);
            var st = await fs.StatAsync(dir + "/otro nombre.bin", ct);
            Assert.NotNull(st);
            Assert.Equal(when, st!.Modified);
            Assert.Null(await fs.StatAsync(dir + "/datos.bin", ct));
            await fs.DeleteFileAsync(dir + "/otro nombre.bin", ct);
            Assert.Empty(await fs.ListAsync(dir, ct));

            // Un nombre con espacios, comillas, ; y $(…): llega tal cual (por SCP va en la orden del shell).
            const string odd = "raro $(echo x) `y` 'z' ;w.txt";   // sin «"»: el servidor de pruebas guarda en NTFS
            File.WriteAllText(local, "contenido raro");
            await fs.UploadAsync(local, dir + "/" + odd, new Bytes(), ct);
            Assert.Equal(odd, Assert.Single(await fs.ListAsync(dir, ct)).Name);
            await fs.DownloadAsync(dir + "/" + odd, back, new Bytes(), ct);
            Assert.Equal("contenido raro", File.ReadAllText(back));
            await fs.DeleteFileAsync(dir + "/" + odd, ct);
        }
        catch (Exception)
        {
            // Que no quede basura en el servidor, sin tapar el fallo de verdad.
            foreach (var e in await fs.ListAsync(dir, ct))
                await fs.DeleteFileAsync(e.FullPath, ct);
            await fs.DeleteDirectoryAsync(dir, ct);
            throw;
        }
        await fs.DeleteDirectoryAsync(dir, ct);
        Assert.DoesNotContain(await fs.ListAsync("/", ct), e => e.Name == dir.TrimStart('/'));
    }

    [SshServerFact]
    public Task Sftp_conecta_lista_sube_baja_y_cambia_permisos_y_propietario() => Transfers(scp: false);

    [SshServerFact]
    public Task Scp_sube_y_baja_y_el_resto_va_por_sftp() => Transfers(scp: true);

    [SshServerFact]
    public async Task Contraseña_equivocada_no_entra()
    {
        await Assert.ThrowsAsync<Renci.SshNet.Common.SshAuthenticationException>(() =>
            SftpFileSystem.ConnectAsync(Server(ConnectionKind.Sftp), "no-es-esta", CancellationToken.None));
    }

    [SshServerFact]
    public void Terminal_abre_el_shell_y_ejecuta_una_orden()
    {
        var c = Server(ConnectionKind.Ssh);
        var s = Ui.Run(() => new SshSession(c));
        var titles = new List<string>();
        s.TitleChanged += titles.Add;
        Ui.RunAsync(() => s.ConnectAsync(Password));
        try
        {
            string Screen() => Ui.Run(() => string.Join("\n", Enumerable.Range(0, s.Terminal.Rows).Select(s.Terminal.RowText)));
            Ui.WaitUntil(() => Screen().Contains("prueba@pruebas:~$"));
            Assert.Contains("prueba@pruebas: ~", titles);

            // Lo que se teclea en el terminal sale por el shell; la respuesta se pinta.
            Type(s, "echo hola desde rcm");
            Ui.Run(() => s.Terminal.HandleKey(Key.Enter, ModifierKeys.None));
            Ui.WaitUntil(() => Screen().Split('\n').Any(l => l == "hola desde rcm"));

            Type(s, "uname");
            Ui.Run(() => s.Terminal.HandleKey(Key.Enter, ModifierKeys.None));
            Ui.WaitUntil(() => Screen().Split('\n').Any(l => l == "Linux"));

            // exit: el servidor cierra el canal y la sesion acaba sin error.
            var ended = new List<string?>();
            s.Ended += ended.Add;
            Type(s, "exit");
            Ui.Run(() => s.Terminal.HandleKey(Key.Enter, ModifierKeys.None));
            Assert.True(s.ReadLoop!.Wait(10000));
            Ui.Flush();
            Assert.Equal([null], ended);
        }
        finally
        {
            s.Disconnect();
        }
    }

    /// <summary>Teclea texto en el terminal como lo haria el teclado (el evento Input del control).</summary>
    private static void Type(SshSession s, string text) => Ui.Run(() =>
    {
        var t = s.Terminal;
        t.RaiseEvent(new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, t, text))
        {
            RoutedEvent = TextCompositionManager.TextInputEvent,
        });
    });
}
