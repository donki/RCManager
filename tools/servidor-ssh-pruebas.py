"""Servidor SSH/SFTP/SCP de pruebas para sOC Remote Connections Manager (solo 127.0.0.1).

Para las pruebas de integracion de RCManager.Tests (SshIntegrationTests, detras de la variable
RCM_TEST_SSH): nunca se prueba contra un servidor de trabajo ni contra las conexiones guardadas.

    python -m pip install asyncssh        (una vez)
    python tools/servidor-ssh-pruebas.py [--port 2222] [--root CARPETA]

Usuario «prueba», contraseña «secreto». Escucha solo en 127.0.0.1. Ctrl+C lo para y
borra su carpeta temporal: la clave del servidor y, si no se dio --root, la raiz de ficheros.

Que hace:
- SFTP con la raiz en una carpeta temporal (chroot) y SCP (scp -t / -f) sobre la misma carpeta.
- Se comporta como un Unix: cada fichero tiene modo rwx, uid y gid. Como corre en Windows, esos
  datos viven en memoria (chmod/chown por SFTP los cambian ahi y el listado los devuelve); el resto
  (contenido, tamaño, fechas) es el sistema de ficheros de verdad.
- Ordenes sueltas por SSH (exec): `chown usuario[:grupo] 'ruta'` (lo que hace la aplicacion para
  cambiar el propietario por nombre), `echo`, `whoami`, `uname`, `id -u`; el resto da 127.
- Un shell interactivo minimo con pty (lo que abre el terminal de la aplicacion): eco de lo
  tecleado, indicador `prueba@pruebas:~$ ` y las mismas ordenes que exec, mas `exit`.

Dependencia: asyncssh (EPL-2.0 o GPL-2.0), solo para desarrollo: no va en la aplicacion.
"""

import argparse
import asyncio
import os
import shlex
import shutil
import stat
import sys
import tempfile

import asyncssh
from asyncssh import SFTPAttrs, SFTPName
from asyncssh.sftp import _to_local_path  # la ruta del chroot en Windows («/C:/...» -> «C:/...»)

USER = "prueba"
PASSWORD = "secreto"
USERS = {"root": 0, "prueba": 1000, "www-data": 33, "nadie": 65534}
GROUPS = {"root": 0, "prueba": 1000, "www-data": 33, "nogroup": 65534, "staff": 50}

# Metadatos «Unix» por ruta local normalizada: (permisos 0o777, uid, gid).
META: dict = {}


def _key(local: str) -> str:
    return os.path.normcase(os.path.abspath(local))


def _meta(local: str, is_dir: bool):
    return META.get(_key(local), (0o755 if is_dir else 0o644, 1000, 1000))


def _unixify(local: str, attrs: SFTPAttrs) -> SFTPAttrs:
    is_dir = attrs.permissions is not None and stat.S_ISDIR(attrs.permissions)
    mode, uid, gid = _meta(local, is_dir)
    kind = stat.S_IFDIR if is_dir else stat.S_IFREG
    attrs.permissions = kind | mode
    attrs.uid, attrs.gid = uid, gid
    attrs.owner, attrs.group = None, None
    return attrs


def _set_meta(local: str, mode=None, uid=None, gid=None):
    is_dir = os.path.isdir(local)
    old = _meta(local, is_dir)
    META[_key(local)] = (
        old[0] if mode is None else mode & 0o7777,
        old[1] if uid is None else uid,
        old[2] if gid is None else gid,
    )


class UnixSFTPServer(asyncssh.SFTPServer):
    """SFTP con chroot en ROOT y modo/uid/gid de Unix en memoria."""

    def __init__(self, chan):
        super().__init__(chan, chroot=ROOT.encode())

    def _local(self, path: bytes) -> str:
        return os.fsdecode(_to_local_path(self.map_path(path)))

    def stat(self, path):
        local = self._local(path)
        return _unixify(local, SFTPAttrs.from_local(os.stat(local)))

    def lstat(self, path):
        local = self._local(path)
        return _unixify(local, SFTPAttrs.from_local(os.lstat(local)))

    def fstat(self, file_obj):
        file_obj.flush()
        return _unixify(file_obj.name, SFTPAttrs.from_local(os.fstat(file_obj.fileno())))

    def _apply(self, local: str, attrs: SFTPAttrs):
        _set_meta(local, attrs.permissions, attrs.uid, attrs.gid)
        if attrs.mtime is not None or attrs.atime is not None:
            st = os.stat(local)
            os.utime(local, (attrs.atime if attrs.atime is not None else st.st_atime,
                             attrs.mtime if attrs.mtime is not None else st.st_mtime))
        if attrs.size is not None and os.path.isfile(local) and os.path.getsize(local) != attrs.size:
            os.truncate(local, attrs.size)

    def setstat(self, path, attrs):
        self._apply(self._local(path), attrs)

    def lsetstat(self, path, attrs):
        self._apply(self._local(path), attrs)

    def fsetstat(self, file_obj, attrs):
        file_obj.flush()
        self._apply(file_obj.name, attrs)

    def mkdir(self, path, attrs):
        local = self._local(path)
        os.mkdir(local)
        _set_meta(local, 0o755 if attrs.permissions is None else attrs.permissions)

    def remove(self, path):
        local = self._local(path)
        os.remove(local)
        META.pop(_key(local), None)

    async def scandir(self, path):
        local_dir = self._local(path)
        for name in (b".", b".."):
            yield SFTPName(name, attrs=self.lstat(path + b"/" + name if path else name))
        with os.scandir(local_dir) as entries:
            for entry in entries:
                attrs = _unixify(entry.path, SFTPAttrs.from_local(entry.stat(follow_symlinks=False)))
                yield SFTPName(os.fsencode(entry.name), attrs=attrs)


def _remote_to_local(remote: str) -> str:
    rel = remote.replace("\\", "/").lstrip("/")
    local = os.path.abspath(os.path.join(ROOT, rel))
    if not _key(local).startswith(_key(ROOT)):
        raise PermissionError(remote)
    return local


def run_command(line: str):
    """Una orden: (codigo de salida, salida, error)."""
    try:
        argv = shlex.split(line)
    except ValueError as ex:
        return 2, "", f"sh: {ex}\n"
    if not argv:
        return 0, "", ""
    cmd, args = argv[0], argv[1:]
    if cmd == "echo":
        return 0, " ".join(args) + "\n", ""
    if cmd == "whoami":
        return 0, USER + "\n", ""
    if cmd == "uname":
        return 0, ("Linux pruebas 6.1.0 x86_64 GNU/Linux" if "-a" in args else "Linux") + "\n", ""
    if cmd == "id" and args == ["-u"]:
        return 0, "1000\n", ""
    if cmd == "pwd":
        return 0, "/home/prueba\n", ""
    if cmd == "chown" and len(args) == 2:
        spec, target = args
        owner, _, group = spec.partition(":")
        if owner not in USERS or (group and group not in GROUPS):
            return 1, "", f"chown: invalid user: '{spec}'\n"
        try:
            local = _remote_to_local(target)
        except PermissionError:
            return 1, "", f"chown: cannot access '{target}': Permission denied\n"
        if not os.path.exists(local):
            return 1, "", f"chown: cannot access '{target}': No such file or directory\n"
        _set_meta(local, uid=USERS[owner], gid=GROUPS[group] if group else None)
        return 0, "", ""
    return 127, "", f"sh: {cmd}: command not found\n"


async def handle_process(process: asyncssh.SSHServerProcess):
    if process.command is not None:
        status, out, err = run_command(process.command)
        process.stdout.write(out)
        process.stderr.write(err)
        process.exit(status)
        return

    # Shell interactivo (con pty: el cliente espera eco y \r\n).
    prompt = "prueba@pruebas:~$ "
    process.stdout.write("\x1b]0;prueba@pruebas: ~\x07Servidor de pruebas de sOC RC Manager\r\n" + prompt)
    line = ""
    try:
        while True:
            data = await process.stdin.read(1024)
            if not data:
                break
            for ch in data:
                if ch in "\r\n":
                    process.stdout.write("\r\n")
                    if line.strip() == "exit":
                        process.exit(0)
                        return
                    _, out, err = run_command(line)
                    process.stdout.write((out + err).replace("\n", "\r\n"))
                    line = ""
                    process.stdout.write(prompt)
                elif ch in "\x7f\b":
                    if line:
                        line = line[:-1]
                        process.stdout.write("\b \b")
                elif ch == "\x03":
                    line = ""
                    process.stdout.write("^C\r\n" + prompt)
                elif ch >= " ":
                    line += ch
                    process.stdout.write(ch)
    except (asyncssh.BreakReceived, asyncssh.TerminalSizeChanged):
        pass
    process.exit(0)


class Server(asyncssh.SSHServer):
    def begin_auth(self, username):
        return True

    def password_auth_supported(self):
        return True

    def validate_password(self, username, password):
        return username == USER and password == PASSWORD


async def main(port: int, keydir: str):
    key_path = os.path.join(keydir, "ssh_host_ed25519_key")
    if not os.path.exists(key_path):
        asyncssh.generate_private_key("ssh-ed25519").write_private_key(key_path)
    server = await asyncssh.create_server(
        Server, "127.0.0.1", port,
        server_host_keys=[key_path],
        sftp_factory=UnixSFTPServer,
        allow_scp=True,
        process_factory=handle_process,
    )
    print(f"LISTO 127.0.0.1:{port} usuario={USER} raiz={ROOT}", flush=True)
    async with server:
        await server.wait_closed()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--port", type=int, default=2222)
    parser.add_argument("--root", help="carpeta raiz de los ficheros (por defecto, una temporal que se borra al salir)")
    a = parser.parse_args()
    # La clave del servidor va siempre a una carpeta temporal (no aparece en el listado).
    temp = tempfile.mkdtemp(prefix="rcm-ssh-pruebas-")
    ROOT = os.path.abspath(a.root) if a.root else os.path.join(temp, "raiz")
    os.makedirs(ROOT, exist_ok=True)
    try:
        asyncio.run(main(a.port, temp))
    except KeyboardInterrupt:
        pass
    finally:
        shutil.rmtree(temp, ignore_errors=True)
        sys.exit(0)
