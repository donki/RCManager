using SocRcManager.Files;

namespace SocRcManager.Tests;

/// <summary>Soltar en un panel: rutas del Explorador como entradas, a que carpeta va y como se recorre una carpeta soltada.</summary>
public sealed class DropRulesTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void RutasDelExplorador_FicherosYCarpetas_ConTamanoYFecha()
    {
        var file = Path.GetFullPath(_dir.File("a/informe.txt", "12345"));   // el Explorador da rutas con «\"
        var folder = Path.Combine(_dir.Path, "a");
        var when = new DateTime(2025, 3, 4, 5, 6, 0);
        File.SetLastWriteTime(file, when);

        var entries = DropRules.FromWindowsPaths([file, folder]);

        Assert.Equal(2, entries.Count);
        Assert.Equal(new FileEntry("informe.txt", file, false, 5, when), entries[0]);
        Assert.Equal("a", entries[1].Name);
        Assert.Equal(folder, entries[1].FullPath);
        Assert.True(entries[1].IsDirectory);
        Assert.Equal(0, entries[1].Size);
    }

    [Fact]
    public void RutasDelExplorador_SeSaltanLasQueNoValen()
    {
        var file = _dir.File("b.txt", "b");
        var folder = Path.Combine(_dir.Path, "carpeta");
        Directory.CreateDirectory(folder);

        var entries = DropRules.FromWindowsPaths(
        [
            file,
            file.ToUpperInvariant(),                        // repetida (Windows no distingue mayusculas)
            folder + Path.DirectorySeparatorChar,            // la barra del final no cuenta
            folder,                                          // y entonces es la misma
            Path.Combine(_dir.Path, "no-existe.txt"),
            "",
            "   ",
            "a\0b",                                          // mal formada
            Path.GetPathRoot(_dir.Path)!,                    // una unidad entera, no
        ]);

        Assert.Equal(["b.txt", "carpeta"], entries.Select(e => e.Name));
        Assert.Empty(DropRules.FromWindowsPaths(null));
        Assert.Empty(DropRules.FromWindowsPaths([]));
    }

    [Theory]
    [InlineData(null, false, "/srv", "/srv")]            // hueco: la carpeta que se ve
    [InlineData("/srv/www", true, "/srv", "/srv/www")]   // encima de una carpeta: dentro
    [InlineData("/srv/a.txt", false, "/srv", "/srv")]    // encima de un fichero: la que se ve
    [InlineData(null, false, "", null)]                  // «Este equipo»: no
    [InlineData(@"C:\", true, "", null)]                 // ni encima de una unidad de «Este equipo»
    [InlineData(@"C:\datos\fotos", true, @"C:\datos", @"C:\datos\fotos")]
    public void Destino_CarpetaDeDebajoOLaQueSeVe(string? over, bool isDirectory, string current, string? expected)
    {
        var entry = over is null ? null : new FileEntry("x", over, isDirectory, 0, null);
        Assert.Equal(expected, DropRules.TargetDirectory(entry, current));
    }

    [Fact]
    public async Task CarpetaSoltada_SeRecorreEntera_ConLasRutasDelServidor()
    {
        _dir.File("subir/raiz.txt", "123");
        _dir.File("subir/uno/a.txt", "a");
        _dir.File("subir/uno/dos/b.txt", "bb");
        Directory.CreateDirectory(Path.Combine(_dir.Path, "subir", "vacia"));
        var dropped = DropRules.FromWindowsPaths([Path.Combine(_dir.Path, "subir")]);
        var local = new LocalSide(_dir.Path);
        var remote = new RemoteSide(new MemServer("/srv"));

        var plan = new List<(FileEntry, string)>();
        var total = await FileRules.PlanAsync(local, remote, Assert.Single(dropped), "/srv/www", plan, CancellationToken.None);

        Assert.Equal(6, total);
        var targets = plan.Select(p => (p.Item1.IsDirectory, p.Item2)).OrderBy(p => p.Item2, StringComparer.Ordinal).ToList();
        Assert.Equal(
        [
            (true, "/srv/www/subir"),
            (false, "/srv/www/subir/raiz.txt"),
            (true, "/srv/www/subir/uno"),
            (false, "/srv/www/subir/uno/a.txt"),
            (true, "/srv/www/subir/uno/dos"),
            (false, "/srv/www/subir/uno/dos/b.txt"),
            (true, "/srv/www/subir/vacia"),
        ], targets);
        // Las carpetas van antes que lo que llevan dentro (se crean en ese orden).
        var order = plan.Select(p => p.Item2).ToList();
        Assert.True(order.IndexOf("/srv/www/subir/uno") < order.IndexOf("/srv/www/subir/uno/dos"));
        Assert.True(order.IndexOf("/srv/www/subir/uno/dos") < order.IndexOf("/srv/www/subir/uno/dos/b.txt"));
    }
}
