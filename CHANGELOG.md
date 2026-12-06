# Changelog — sOC Remote Connections Manager

## 2026.12.7.0 — Menú de los cuadros de texto

- **Botón derecho en cualquier cuadro de texto** (también en las contraseñas): Cortar, Copiar,
  Pegar y Seleccionar todo, con sus iconos, en el idioma de la aplicación y con el mismo aspecto que
  los demás menús, en claro y en oscuro, en vez del menú gris de Windows. En una contraseña no se
  puede ni cortar ni copiar, y lo que no se puede hacer sale apagado.
- Pruebas: la de una sola instancia que fallaba de vez en cuando ya no falla. Esperaba el cerrojo
  de la instancia anterior un segundo, y con el equipo cargado Windows tarda más en soltarlo: el hilo
  que lo tenía ya ha terminado para .NET, pero el sistema aún no lo ha dado por abandonado. Ahora
  espera hasta diez segundos.

## 2026.12.1.0 — Subir arrastrando desde el Explorador de Windows

- **Arrastrar ficheros y carpetas del Explorador (o del escritorio) al panel del servidor** los
  sube, en SFTP, SCP, FTP y FTPS. Soltados en un hueco van a la carpeta que se ve; soltados encima
  de una carpeta, dentro de ella. Varios a la vez y carpetas enteras, con lo que llevan dentro.
- Igual que las demás subidas: con la barra de progreso y el botón de parar, en cola detrás de lo
  que ya se esté transfiriendo, y preguntando (o no) qué hacer si el fichero ya existe, según la
  opción de la conexión.
- Al arrastrar se ve a dónde irá: el cursor de copiar, la carpeta de debajo resaltada o, si va a la
  carpeta que se ve, un marco alrededor del panel. Lo mismo al arrastrar de un panel a otro, que
  ahora también puede soltar dentro de una carpeta.
- Al revés (del panel del servidor al Explorador) todavía no: se baja con el botón, F5 o
  arrastrando al panel de este PC.

## 2026.11.20.5 — Todas las pantallas remotas en un solo monitor

- **Botón nuevo en la pestaña (RDP, con dos monitores o más)**: pantalla completa con todas las
  pantallas remotas juntas en el monitor donde está la ventana, encogidas para que quepan. La sesión
  tiene tantas pantallas como monitores este PC. Vale solo esa vez: al salir (Ctrl+Esc o la barra de
  conexión) vuelve a la pestaña con una sola pantalla y con el escalado de la conexión.
- Quedan así los dos botones: una pantalla remota en cada monitor (pantalla con otra detrás) y todas
  juntas en uno (cuadrícula).

## 2026.11.20.4 — «Todos los monitores» de verdad: una pantalla remota en cada monitor

- **Arreglado «todos los monitores»** (el botón de la pestaña y la opción de la conexión): las
  pantallas remotas salían todas juntas, encogidas, en un solo monitor. El control de Windows, a
  pantalla completa, solo ocupa un monitor; ahora la pantalla completa la hace RC Manager, como
  mstsc: estira su ventana sin marco sobre todos los monitores y el escritorio remoto mide lo mismo,
  así cada pantalla remota cae en su monitor. Se sale con Ctrl+Esc, F11, la barra de conexión o
  Ctrl+Alt+Pausa, y la ventana vuelve a donde estaba.

## 2026.11.20.3 — Botón de «todos los monitores» en la pestaña

- **Pantalla completa en todos los monitores desde la pestaña** (RDP, con dos monitores o más en
  este PC): un botón nuevo en la cabecera (una pantalla con otra detrás) reconecta la sesión a pantalla completa
  con una pantalla remota en cada monitor local, aunque la conexión no tenga marcado «Usar todos
  los monitores». Vale solo esa vez: con Ctrl+Esc (o saliendo de pantalla completa) vuelve a la
  pestaña con una sola pantalla. Es lo mismo que hace el Escritorio remoto de Windows con
  «use multimon:i:1». (En la 2026.11.20.2, solo en OneDrive, el icono eran dos pantallas y parecían
  dos botones.)

## 2026.11.20.1 — Fuera los botones de pantalla del PC local

- Se quitan los botones por monitor de la cabecera de la pestaña que traía la 2026.11.20.0 (solo
  llegó a OneDrive): elegían la pantalla del PC local, y lo que se quería era elegir la pantalla
  del equipo remoto (ver `docs/ELEGIR-PANTALLA.md`). Por lo demás, igual que la 2026.11.16.0.

## 2026.11.16.0 — SFTP/SCP probados con SSH.NET 2026 contra un servidor de pruebas

- **Permisos por SFTP arreglados**: SSH.NET quiere el modo con las cifras octales escritas en
  decimal (750) y se le pasaban los bits (488): «Permisos» fallaba con 750 y, con modos como 644,
  ponía otros permisos sin avisar (r---w----). Ahora se convierte, como ya se hacía en FTP.
- **El progreso de las transferencias SFTP no se pasa del 100 %**: SSH.NET 2026 avisa desde varios
  hilos y a veces fuera de orden; se contaban bytes de más (372 KB de un fichero de 300 KB).
- **SCP con las rutas entre comillas simples** (`ShellQuote`): con las dobles de antes, un nombre
  con `$(...)` o comillas invertidas se habría interpretado en el shell del servidor. SSH.NET 2026
  marca el constructor antiguo como obsoleto por eso.
- Pruebas de integración contra un servidor SSH de pruebas local (`tools/servidor-ssh-pruebas.py`,
  solo 127.0.0.1): SFTP y SCP (subir, bajar, listar, chmod, chown por número y por nombre, fechas,
  renombrar, nombres raros) y el terminal (abre el shell, ejecuta órdenes, `exit`). Se saltan
  solas sin la variable `RCM_TEST_SSH`.
- Pruebas de interfaz sin robar el foco: en modo aislado (solo Debug) la aplicación devuelve el
  primer plano en cuanto lo coge y no toma el foco del teclado sin él. De 0,3–16 s en primer plano
  por prueba a 0–50 ms en 9 de 13; las que teclean o usan el diálogo de abrir de Windows lo
  mantienen a propósito. `foco.log` mide cuánto lo tuvo cada prueba.
- Pruebas: 993 de lógica (989 en verde y 4 de integración que se saltan sin servidor; con él, las 4
  en verde); cobertura de toda la aplicación, 99,0 %. Interfaz: 13 pruebas (ver
  `RCManager.UITests/README.md`).

**English.** File permissions over SFTP are fixed (the mode was passed to SSH.NET in the wrong
format), SFTP transfer progress no longer goes past 100 %, and SCP paths are now shell-quoted.
SFTP, SCP and the SSH terminal were tested against a local test server.

## 2026.10.16.0 — Menús con el aspecto común de las apps sOC

- Los menús del botón derecho (conexiones, carpetas, sesiones y pestañas) y el del icono junto al
  reloj tienen el mismo aspecto que en el resto de aplicaciones sOC, con iconos, en tema claro y
  oscuro (General 6.14). «Desconectar» sale en rojo.
- Pruebas: 979 de lógica e interfaz, todas en verde; cobertura de toda la aplicación, 99,4 %.

**English.** The right-click menus (connections, folders, sessions and tabs) and the menu of the
icon next to the clock now look the same as in the other sOC apps, with icons, in light and dark
theme.

## 2026.10.7.0 — Menú del botón derecho y exportar conexiones a otro RC Manager

- **Botón derecho sobre una conexión**: **Copiar** (una copia nueva, como Duplicar) y **Editar**.
  Abrir el menú selecciona esa fila.
- **Exportar conexiones** a un fichero `.rcm` para incorporarlas en el RC Manager de otro equipo:
  **todas** (Ajustes › Exportar conexiones) o **una carpeta** con sus subcarpetas (botón derecho
  sobre ella › Exportar esta carpeta; llega con su nombre a la raíz del árbol del otro equipo).
  Con **frase**, el fichero va cifrado (AES-256-GCM, la misma protección que la nube) y lleva las
  contraseñas; **sin frase**, no lleva ninguna contraseña y el resto queda legible.
- **Importar** un `.rcm` desde Ajustes › Importar conexiones (junto a `.rdm` y `.rdp`): pide la
  frase si va cifrado, avisa si no es la buena, vuelve a proteger las contraseñas para tu usuario
  de Windows y no duplica las conexiones que ya estén.
- Pruebas: 979 de lógica e interfaz (13 nuevas: el formato `.rcm`, exportar una carpeta e
  importarla, el menú y Ajustes) y 13 de interfaz con FlaUI (2 nuevas: el menú del botón derecho, y
  exportar una carpeta con frase y volver a importarla con los diálogos de Windows). La del menú
  pulsa Mayús+F10 (WPF no abre el menú contextual por UI Automation), solo si la aplicación tiene el
  primer plano. Cobertura de toda la aplicación, 99,4 %.

**English.** Right-click a connection for Copy and Edit. Export connections to a `.rcm` file to
bring them into RC Manager on another computer: all of them (Settings) or one folder with its
subfolders (right-click it). With a passphrase the file is encrypted and includes the passwords;
without one, it has no passwords. Import `.rcm` files from Settings › Import connections.

## 2026.10.6.0 — Copiar la configuración de otra conexión

- **Editor de conexiones: botón «Copiar la configuración de otra conexión»** (abajo a la izquierda,
  icono de copiar). Abre la lista de las conexiones guardadas, con buscador (nombre, servidor,
  usuario, carpeta o notas; flecha abajo baja a la lista, doble clic o Intro elige) y trae al
  formulario todo lo de la elegida —tipo, puerto, usuario, dominio, contraseña, clave privada y las
  opciones de todas las pestañas (pantalla, recursos locales, experiencia, avanzado, transferencias)—
  menos lo propio de cada conexión: **nombre, carpeta, servidor y notas**. No se guarda nada hasta
  pulsar Guardar; Cancelar la deja como estaba.
- Pruebas: 966 de lógica e interfaz (5 nuevas del editor y la lista) y 11 de interfaz con FlaUI (una
  nueva que copia de otra conexión y guarda); cobertura de toda la aplicación, 99,4 %.

**English.** Connection editor: new "Copy the settings of another connection" button. It lists the
saved connections with a search box and copies everything from the chosen one (type, port, user,
domain, password, private key and every tab's options) except the name, folder, host and notes.
Nothing is saved until you press Save.

## 2026.10.3.0 — Pruebas de toda la aplicación (99 %) y los arreglos que salieron con ellas

- **Cerrar una pestaña FTP podía colgar la aplicación**: la desconexión esperaba a la biblioteca de
  FTP en el hilo de la ventana, que era el mismo que esa biblioteca necesitaba para acabar. Ahora la
  desconexión va fuera de ese hilo.
- **Explorador de ficheros:** «Transferencia terminada» (o el error) ya no lo tapa un aviso de
  progreso que llegaba tarde; tras borrar o cambiar permisos, el resultado ya no lo tapa la cuenta
  de elementos al volver a listar.
- **Editor de texto:** buscar hacia atrás con el cursor justo después de la primera aparición se la
  saltaba y daba la vuelta al final.
- **SFTP:** al cerrar, el cliente se libera aunque la desconexión falle.
- **Terminal:** un trozo seleccionado dentro de un texto del mismo color no se resaltaba.
- **Editor de conexiones:** un tamaño a medida mal escrito ya no deja la conexión a medio guardar, y
  un puerto mal escrito cae al de lo elegido en la ventana (FTPS implícito: 990), no al del tipo que
  tenía antes.
- **Nube y Ajustes:** un fallo inmediato (por ejemplo, sin cuenta) ya no lo tapa «Sincronizando…».
- **Pantalla completa:** al cambiar de sesión con el menú de sesiones, la pestaña que estaba activa
  ya no se queda sin cabecera al salir.
- **Área de notificación:** «Salir» del icono con ventanas sueltas ya no da un error; arrancar con
  `--tray` y a la vez `--open` o `--edit` ya no falla al pedir la contraseña o abrir el editor.
- **SSH.NET 2026.0.0** (antes 2025.0.0, con dos avisos de seguridad de gravedad alta).
- Por dentro: el banco de pruebas referencia la aplicación entera y maneja sus ventanas en un hilo
  propio, fuera de la pantalla y sin activarlas; el control RDP, SSH.NET, SFTP, el icono de la
  bandeja, los monitores y el ratón van detrás de interfaces con un doble en las pruebas (sin
  conectar a nada); las reglas del editor de conexiones, del terminal y de las transferencias, en
  clases propias. 961 pruebas; cobertura de toda la aplicación del 46 % al 99,4 %.

**English.** Whole-app test bench (961 tests, 99.4 % line coverage of the app) and the fixes it
found: closing an FTP tab could freeze the app; the file browser's "transfer finished" or error
message was hidden by late progress updates; searching backwards in the text editor skipped the first
match; the SFTP client is released even if disconnecting fails; selected text of the same colour was
not highlighted in the terminal; a bad custom size or port in the connection editor no longer leaves
the connection half-saved or falls back to the old type's port; an immediate cloud failure is no
longer hidden by "Syncing…"; leaving full screen after switching sessions no longer leaves the
previous tab without a header; "Exit" from the tray icon with detached windows and `--tray` together
with `--open`/`--edit` no longer fail. SSH.NET updated to 2026.0.0 (two high-severity advisories in
2025.0.0).

## 2026.10.1.0 — Pestañas en su propia ventana y una sola instancia

- **Sacar una pestaña a su propia ventana** (para tenerla en otro monitor o al lado de otra):
  arrastrándola fuera de la ventana principal, con el botón nuevo de la pestaña o con el menú del
  botón derecho. **La sesión no se corta ni se reconecta**: el control se mueve tal cual (en RDP, el
  mismo control de Escritorio remoto con la misma ventana nativa; WPF lo aparca y lo vuelve a colgar
  de la ventana nueva, lo mismo que ya pasaba al cambiar de pestaña). La ventana suelta lleva arriba
  la barra de la pestaña (zoom, pantalla completa, volver y desconectar).
- **Volver a la ventana principal**: con su botón, arrastrando la barra de la ventana suelta sobre la
  principal, o cerrándola con la X (que no desconecta). Varias ventanas sueltas a la vez; cada
  conexión recuerda dónde estuvo la suya (y en qué monitor; si ya no está, sale en la principal). El
  botón de sesiones abiertas también las lista. Al cerrar la principal se cierran también, y antes
  pregunta (Ajustes › Ventana › «Preguntar antes de cerrar las ventanas sueltas»).
- **Una sola instancia** (constitución general 8.3): abrir la aplicación otra vez —desde el exe de
  OneDrive, el de la Microsoft Store o un acceso directo— trae al frente la que ya estaba, aunque
  estuviese escondida en el área de notificación, y le pasa lo pedido (`--open "Nombre"` abre esa
  conexión allí). Antes no había ninguna comprobación y se abrían dos. El exe suelto y el del MSIX
  se encuentran entre sí (mismo nombre por usuario y sesión de Windows). Si la abierta no contesta en
  un par de segundos (colgada), la nueva arranca igual. Si la nueva es de una versión posterior, la
  vieja le deja el sitio; si tiene sesiones abiertas, pregunta antes de cortarlas.
- **`--tray`** arranca escondida en el área de notificación (antes se ignoraba).
- La entrega cierra la instancia de OneDrive solo si no tiene sesiones abiertas, la sustituye y la
  vuelve a abrir comprobando la versión (constitución general 8.3).
- Por dentro: fuera el código copiado de otra aplicación para «Arrancar con Windows», que no se usaba
  y habría escrito la entrada de esa otra aplicación. En el modo aislado de pruebas las pestañas se
  abren con el control de la sesión sin conectar (para probar sacarlas y devolverlas) y la bandeja no
  pone icono en el Windows de verdad. Pruebas: 399 de lógica (instancia única con la tubería de
  verdad, argumentos, colocación en varios monitores, decisión del arrastre, modo aislado, tema) y
  10 de interfaz (sacar y devolver una pestaña comprobando que el control RDP es el mismo, varias
  sueltas y cerrar la principal, segunda instancia que trae la primera de la bandeja con `--open`, y
  arrancar con `--tray`).

**English.** Tabs can be moved out to their own window (drag them out, or use the tab's button or
right-click menu) and back (button, drag the window's bar onto the main window, or close it with the
X) without the session dropping or reconnecting; several at once, each remembering where it was and
on which monitor; closing the main window asks first. Single instance: opening the app again (exe,
Microsoft Store or shortcut) brings the running one to the front, even from the notification area,
and passes it `--open`; a hung instance does not block a new one, and a newer version takes over.
`--tray` now starts hidden in the notification area.

## 2026.9.30.0 — Pruebas automáticas y cinco arreglos que salieron con ellas

- **FTP: «Conservar la fecha» no funcionaba al subir.** La fecha se le daba a la biblioteca de FTP
  en UTC cuando esperaba la hora local; lanzaba un error que se callaba y el fichero quedaba con la
  fecha de la subida. Ahora el servidor recibe la fecha del original.
- **Cancelar la entrada con Google o Microsoft** (o que pasen los tres minutos de espera) decía
  «Nube: Cannot access a disposed object…» en vez de «Entrada cancelada».
- **Ficheros de configuración con punto** (`.bashrc`, `.profile`, `.vimrc`…) se abren en el
  editor integrado, como decía la ayuda; antes se abrían fuera con una copia.
- **Importar con IPv6:** una dirección sin corchetes (`fe80::1`) se partía como si el final fuese un
  puerto; y `[fe80::1]:3390` en un `.rdp` no separaba el puerto.
- **Importar .rdm:** un grupo con un espacio al final creaba la carpeta «Clientes/Vacía/» aparte.
- Por dentro: la lógica sin interfaz del explorador de ficheros, los permisos y el intérprete del
  terminal va en clases propias, y hay un proyecto de pruebas (`RCManager.Tests`, 330 pruebas).

## 2026.9.29.0 — Textos sin nombres de productos ajenos

- La ayuda del botón de importar, la explicación de Importar y el filtro del diálogo de abrir
  fichero hablan de **otro gestor de conexiones (ficheros .rdm)** en vez de nombrar un producto
  concreto. El filtro del diálogo, que solo estaba en castellano, sale ahora también en inglés.
- La ayuda de la clave privada dice **«Clave privada SSH o PEM»**, y el botón de permisos del
  explorador, **«en servidores que usan permisos de tipo rwx»**.

## 2026.9.27.0 — Un error inesperado ya no cierra la aplicación

- Si algo falla sin que se esperase, **la aplicación sigue abierta y las sesiones siguen
  conectadas**: sale un aviso en castellano o en inglés y el detalle técnico queda en
  `%LOCALAPPDATA%\sOCRCManager\errors.log` para poder avisar del fallo. Antes, un error así podía
  cerrar la ventana con todas las pestañas.

## 2026.9.23.1 — Arreglo: al abrir una sesión RDP se recupera el zoom que tenía

- **El zoom del escritorio remoto volvía al 100 %.** Se guardaba bien, pero se le pedía al servidor
  **en cuanto conectaba**, antes de que hubiera sesión iniciada: en ese momento el servidor rechaza
  el cambio de escala sin decir nada, así que la sesión se abría al 100 %. Ahora se pide **después
  de entrar** (`OnLoginComplete`, y también al reconectar solo) y, si el servidor aún no lo acepta,
  se reintenta cada segundo hasta nueve veces. Lo mismo al cambiar el zoom a mano.
- Si la pestaña todavía no tiene tamaño, ya no se manda una medida inválida: se espera al
  siguiente intento.

## 2026.9.23.0 — Al minimizar, al área de notificación

- **Minimizar esconde la ventana y deja el icono junto al reloj** (donde están los iconos ocultos de
  Windows 11 si no lo anclas): un clic la trae de vuelta y, con el botón derecho, «Abrir» y «Salir».
  Así las sesiones abiertas siguen vivas sin ocupar la barra de tareas.
- Se puede apagar en **Ajustes › Ventana**: entonces minimiza a la barra de tareas como cualquier
  ventana.

## 2026.9.20.0 — Importar ficheros .rdp y las conexiones de ficheros de RDM

- **Importar .rdp** (Ajustes › Importar conexiones): los ficheros del cliente de Escritorio remoto
  de Windows, varios de golpe; cada uno es una conexión con el nombre del fichero y sus opciones
  de mstsc (pantalla, multimonitor, color, audio, teclado, recursos, rendimiento, certificado,
  sesión de administración y puerta de enlace). La contraseña no (va cifrada para el usuario que
  la guardó): se pide al conectar.
- **Importar de Remote Desktop Manager**: además de RDP y SSH, ahora entran las conexiones de
  ficheros (FTP, FTPS, SFTP y SCP) con su servidor, puerto, usuario, clave privada y carpeta
  remota.

## 2026.9.19.0 — La pestaña de ficheros espera a conectar

- Las conexiones SFTP/SCP y FTP/FTPS ya no abren el explorador vacío antes de conectar: la pestaña
  enseña un indicador («Conectando con servidor…») hasta que la conexión entra, y entonces aparece
  el explorador de dos paneles. Si falla, la pestaña se cierra y sale el aviso con la razón.

## 2026.9.18.0 — Avisos claros cuando no se puede conectar; carpeta raíz por defecto

- Cuando una conexión SSH, SFTP/SCP o FTP/FTPS no entra, sale un **aviso con la razón** en vez de
  una línea en la barra de estado que se pasa por alto: nombre que no resuelve, puerto cerrado,
  sin respuesta a tiempo (apagado o cortafuegos), sin ruta, credenciales rechazadas, TLS que no
  negocia o que el servidor no ofrece, o lo que haya respondido el servidor.
- Las conexiones de ficheros sin carpeta remota configurada empiezan en `/` (la raíz del servidor)
  en vez de en el directorio de inicio del usuario.

## 2026.9.17.6 — Las conexiones ya no se van solas a pantalla completa

- Con «Usar todos los monitores» marcado, la conexión se iba **sola** a pantalla completa nada más
  conectar: es lo que hace el control de mstsc cuando se le pide multimonitor antes de conectar.
  Ahora la conexión inicial entra siempre en la pestaña (un monitor); al pulsar pantalla completa
  se reconecta con todos los monitores, y al volver a la pestaña se reconecta con uno solo.

## 2026.9.17.5 — Todos los monitores de verdad; cerrar y minimizar desde la barra

- **Usar todos los monitores**: el control de mstsc reparte los monitores al conectar, no después;
  por eso una sesión abierta en la pestaña (un monitor) no ganaba el segundo al pasar a pantalla
  completa. Ahora, con esa opción y más de una pantalla local, el botón de pantalla completa
  reconecta la sesión ya a pantalla completa (un par de segundos) y entra con un monitor remoto por
  cada pantalla local. Al volver a la pestaña queda un solo monitor del tamaño de la pestaña.
- En pantalla completa de RDP, los botones de **cerrar** y **minimizar** de la barra de conexión
  de mstsc no hacían nada: el control solo avisa al programa y espera que sea él quien actúe.
  Ahora cerrar desconecta (y cierra la pestaña) y minimizar minimiza la ventana.
- Quitada la opción «Abrir en pantalla completa» de la versión anterior: una conexión nueva se abre
  siempre en la pestaña; a pantalla completa se va con su botón.

## 2026.9.17.4 — Todos los monitores como mstsc y abrir en pantalla completa

- **Usar todos los monitores** vuelve a funcionar como en mstsc: en pantalla completa el escritorio
  remoto tiene un monitor por cada pantalla local. Al entrar en pantalla completa se le pedía al
  servidor el tamaño de una sola pantalla (para la resolución dinámica) y eso deshacía el
  multimonitor; ahora con esa opción el control lleva la geometría él solo.
- Nueva opción **Abrir en pantalla completa** (pestaña *Pantalla*): la sesión se conecta ya a
  pantalla completa, como mstsc con el deslizador de tamaño al máximo, en el monitor elegido en
  «Pantalla completa en».

## 2026.9.17.3 — El zoom se recuerda; fuera el botón de monitores

- El **zoom de la pestaña se recuerda** para la siguiente sesión también en RDP: la escala del
  escritorio guardada se pide al servidor nada más conectar (antes se guardaba pero se abría
  siempre al 100 %). El tamaño de letra del editor integrado (Ctrl + / Ctrl −) también se guarda.
- Quitado el botón de monitores de la pestaña: RDP no puede enseñar los monitores físicos del
  equipo remoto (la sesión tiene la pantalla que le da el cliente). El monitor de la pantalla
  completa y «usar todos los monitores» siguen en la pestaña *Pantalla* del editor de conexión.

## 2026.9.17.2 — Elegir el monitor desde la pestaña

- Con más de un monitor, cada pestaña lleva un botón de pantalla con la lista de monitores: al
  elegir uno, la ventana (con sus pestañas) se lleva a ese monitor tal como está, normal o
  maximizada. La pantalla completa sigue siendo el botón de al lado y se hace en el monitor donde
  esté la ventana. El monitor queda guardado en la conexión.

## 2026.9.17.1 — Cambiar de sesión desde un botón

- Botón de **sesiones abiertas** en la barra de estado (y en la barra de pantalla completa): un
  menú con todas las pestañas para pasar a la que quieras, también cuando el escritorio remoto se
  queda con el teclado. Ctrl+Tab / Ctrl+Mayús+Tab pasan a la siguiente / anterior.

## 2026.9.17.0 — Transferencias a medida, editor integrado, zoom y pantalla

- **Opciones de transferencia por conexión** (pestaña *Transferencias* de SFTP/SCP y FTP/FTPS):
  ficheros a la vez (1–8, cada uno con su propia conexión al servidor), qué hacer si el fichero ya
  existe (**avisar y confirmar** —por defecto—, sobrescribir o saltar, con «hacer lo mismo con los
  demás»), conservar la fecha de modificación, ficheros ocultos al abrir, keep-alive, tiempo de
  espera y reintentos; en FTP, pasivo/activo y codificación de nombres (UTF-8 / Latin-1).
- **Botones habituales en los paneles**: abrir, editar (remoto), copiar ruta, ver ocultos; además de
  subir, actualizar, nueva carpeta, renombrar, permisos, borrar y transferir.
- **Editor de texto integrado** para el servidor: doble clic en un fichero de texto lo abre; Ctrl+S
  guarda directamente en el servidor (misma codificación y finales de línea), Ctrl+F busca
  (Intro / Mayús+Intro), Ctrl+± cambia la letra, y al cerrar con cambios pregunta. Los ficheros que
  no son texto se abren con el programa por defecto de Windows a partir de una copia.
- **Doble clic en local** abre el fichero con el programa por defecto de Windows.
- **Pantalla completa en la pantalla que elijas** (General → «Pantalla completa en»): con varios
  monitores, la ventana se lleva a ese antes de ponerse a pantalla completa (RDP y SSH).
- **Zoom en la pestaña** (botones − y +): letra del terminal SSH y de los paneles de ficheros, y
  escala del escritorio remoto en RDP (100–200 %, nítido con resolución dinámica). Se recuerda por
  conexión.
- `--edit-file "Conexión" "/ruta"` abre ese fichero en el editor al arrancar.

## 2026.9.16.5 — Importar .rdm pasa a Ajustes

- El botón de importar desde Remote Desktop Manager sale de la barra del árbol (se usa una vez) y
  queda en Ajustes ⚙, con su explicación.

## 2026.9.16.4 — Ficha para la Microsoft Store

- `store\microsoft\`: descripción (es/en), características, palabras clave, logotipos y capturas con
  datos de demostración; `tools\capturas-store.ps1` las rehace. Parámetros `--edit`, `--edit-tab`
  y `--size` para abrir el editor y fijar el tamaño desde la línea de comandos.

## 2026.9.16.3 — Ver la contraseña

- Todas las casillas de contraseña (conexión, puerta de enlace, la que se pide al conectar y la
  frase de cifrado) llevan el botón del ojo para verla (constitución general 6).

## 2026.9.16.2 — El botón de conectar, arriba

- El botón de conectar pasa a la barra de arriba del árbol, el primero (antes estaba abajo, junto a
  los ajustes, y se perdía).

## 2026.9.16.1 — Corregido: «Avisar» del certificado no dejaba conectar

- El nivel de autenticación del servidor iba al revés en el control de Windows (1 = no conectar,
  2 = avisar): con la opción por defecto «Avisar» salía «no puede continuar porque se requiere
  autenticación» en servidores con certificado propio. Ahora avisa y deja seguir, como mstsc.

## 2026.9.16.0 — Doble clic conecta

- **Doble clic** sobre una conexión la abre; **Ctrl + doble clic** la edita (o renombra la carpeta).
  **Arrastrar** una conexión del árbol al área de pestañas también la abre.
- Paquete **MSIX** para la Microsoft Store (`tools\empaquetar-msix.ps1`), que se entrega junto al exe.

## 2026.9.15.8 — Permisos y propietario en servidores Linux

- En el panel remoto de SFTP y FTP, cuando el servidor es Unix (el listado trae `rwx`), salen las
  columnas *Permisos* y *Propietario* y un botón para cambiarlos: casillas leer/escribir/ejecutar
  por propietario, grupo y otros con el octal a la vista, propietario y grupo por nombre o id, y
  «aplicar a todo lo de dentro» en carpetas. SFTP cambia permisos por el propio protocolo y el
  propietario por id; por nombre lanza `chown` por SSH con las mismas credenciales. FTP usa
  `SITE CHMOD` (casi todos los servidores) y `SITE CHOWN` (solo algunos; si no, se avisa). En un
  servidor Windows no aparece nada de esto.

## 2026.9.15.7 — Ficheros: SFTP/SCP y FTP/FTPS

- **Dos tipos de conexión nuevos**: *SFTP / SCP* (por SSH, con contraseña o clave privada; opción
  de transferir por SCP) y *FTP / FTPS* (en claro, FTPS explícito —AUTH TLS, puerto 21— o
  implícito —puerto 990—; el certificado del servidor se acepta). Carpetas de inicio local y
  remota por conexión.
- **Explorador de dos paneles** en la pestaña, como FileZilla: este equipo a la izquierda (con
  «Este equipo» para cambiar de unidad), el servidor a la derecha. Subir y bajar ficheros y
  carpetas enteras (botón, F5, doble clic en un fichero o arrastrando al otro panel), con cola,
  progreso y cancelar; crear carpeta (F7), renombrar (F2), borrar (Supr), subir un nivel
  (Retroceso) y escribir una ruta directamente.
- `sOCRCManager.exe --open "Nombre"` abre esa conexión al arrancar (para accesos directos).
- Al buscar en el árbol solo salen las carpetas con conexiones que encajan.
- FluentFTP (MIT) para FTP; SSH.NET (MIT) ya estaba para SSH.

## 2026.9.15.6 — Todas las opciones del cliente de Escritorio remoto, y el árbol como se dejó

- **Editor de conexión con las pestañas de mstsc**: *General*, *Pantalla* (ajustar a la pestaña o
  tamaño fijo, colores, todos los monitores, barra de conexión), *Recursos locales* (audio y
  micrófono, teclas de Windows, impresoras, portapapeles, unidades, tarjetas inteligentes, puertos
  serie, dispositivos Plug and Play), *Experiencia* (fondo, suavizado de fuentes, composición,
  arrastre, animaciones, estilos visuales, caché de mapas de bits, reconexión automática) y
  *Avanzado* (certificado del servidor, sesión de administración, puerta de enlace de Escritorio
  remoto con sus credenciales o las mismas de la sesión). Valores por defecto: los de mstsc, salvo
  las unidades (compartidas) y el tamaño (ajustado a la pestaña). Las conexiones importadas de
  `.rdm` reciben esos valores por defecto.
- **El árbol se conserva** al cerrar: carpetas abiertas, conexión seleccionada y ancho del panel
  vuelven igual al abrir.
- **Doble clic** sobre una conexión o carpeta abre su edición (conectar: botón o Intro).

## 2026.9.15.5 — Ficheros entre el PC y el escritorio remoto

- **Unidades de este PC en el remoto** (opción por conexión, activada por defecto): en el escritorio
  remoto aparecen como «C en <tu PC>» en *Este equipo* (y como `\\tsclient\C`), con lo que se copian
  y mueven ficheros con el Explorador en los dos sentidos. Los USB que se enchufen durante la sesión
  también.
- El portapapeles compartido ya llevaba ficheros (Ctrl+C en un Explorador, Ctrl+V en el otro); ahora
  la opción lo dice.

## 2026.9.15.4 — El escritorio remoto sigue al tamaño de la pestaña

- Al cambiar el tamaño de la ventana (y al volver de pantalla completa) se pide al servidor la
  resolución que cabe en la pestaña, en píxeles físicos (resolución dinámica, RDP 8.1+): se ve
  nítido y sin barras. Antes, al volver de pantalla completa, el escritorio se quedaba a la
  resolución de la pantalla y no se escalaba. Si el servidor no admite el cambio en caliente, queda
  el escalado (SmartSizing) de siempre.

## 2026.9.15.3 — La barra de estado ya no se come la ventana

- Un error de la nube con el JSON entero (veinte líneas) hacía crecer la barra de estado hasta
  dejar la ventana inutilizable al arrancar. Ahora la barra es de una línea y los errores de Google
  Drive / OneDrive salen resumidos; un 401/403 se traduce a «vuelve a entrar y marca la casilla».

## 2026.9.15.2 — Aviso si Google entra sin el permiso de Drive

- Google enseña cada permiso como una casilla; si la de Drive se queda sin marcar, la entrada
  terminaba «bien» y la primera sincronización daba un 403. Ahora se comprueba lo concedido al
  volver del navegador y se avisa: «vuelve a entrar y marca la casilla de Google Drive».

## 2026.9.15.1 — Cliente propio de Google

- La entrada con Google (Drive) usa ya un cliente propio en el proyecto «sOC Remote Connections
  Manager»: su pantalla de permisos deja de decir «TaskManager». Quien ya había entrado tiene que
  volver a entrar una vez.

## 2026.9.15.0 — Registro propio en Microsoft

- La entrada con Microsoft (OneDrive) usa ya un registro de Entra propio: la pantalla de permisos
  dice «sOC Remote Connections Manager» en vez de «Task Manager». Quien ya había entrado tiene que
  volver a entrar una vez. (Google sigue con el cliente compartido hasta que haya uno propio.)

## 2026.9.14.2 — Pantalla completa de verdad, arrastrar en el árbol y contraseña al conectar

- **Pantalla completa** desde el botón de la pestaña. RDP usa la del propio control de Windows
  (toda la pantalla, con la barra de conexión de arriba que se esconde sola y trae restaurar y
  cerrar; el servidor cambia la resolución a la de la pantalla). SSH: la ventana entera, con una
  barra superior que se esconde sola y vuelve al llevar el ratón arriba, con el nombre de la sesión,
  salir de pantalla completa y desconectar. F11 entra y sale; Ctrl+Esc sale.
- **Arrastrar y soltar en el árbol**: una conexión o una carpeta entera se lleva a otra carpeta
  soltándola encima (sobre una conexión, a su carpeta). La carpeta de destino se tiñe al pasar.
- **Contraseña al conectar**: la ventana que la pide ofrece **recordarla en este PC** (cifrada con
  DPAPI para el usuario de Windows, igual que desde el editor).
- Corregido: la fila seleccionada del árbol no se veía bien (ahora índigo con texto blanco) y el
  árbol no se desplaza de lado (se recorta), así que las flechas de las carpetas no se pierden.
- Corregido: al editar una conexión, la carpeta salía vacía y no se podía escribir (el desplegable
  editable no tenía caja de texto).

## 2026.9.14.1 — En la nube si quieres, importación de RDM y nombre definitivo

- **Dónde se guardan las conexiones** (Ajustes ⚙): en este PC, en **Google Drive** o en **OneDrive**,
  entrando con la cuenta del usuario (navegador del sistema, PKCE). El fichero va a la carpeta
  privada de la aplicación en cada servicio (sin acceso al resto de ficheros) y **cifrado con una
  frase del usuario** (AES-256-GCM, PBKDF2) que no sale del PC. Al arrancar se baja si es más
  reciente; cada guardado se sube. El último que guarda gana; el `.bak` local queda de red.
- **Importar `.rdm`** de Remote Desktop Manager conservando su árbol de carpetas (RDP y SSH; las
  contraseñas de RDM van cifradas con su clave y no se importan: se piden al conectar).
- Nombre definitivo: sOC Remote Connections Manager (`sOCRCManager.exe`), icono propio.

## 2026.9.14.0 — Primera versión

- Árbol de conexiones con carpetas (anidadas), buscador, alta, edición, duplicado y borrado. Todo en
  `%LOCALAPPDATA%\sOCRCManager\connections.json` (con copia `.bak`), contraseñas cifradas con DPAPI.
- **RDP** en pestañas con el control de Escritorio remoto de Windows: escritorio ajustado a la
  pestaña, portapapeles compartido, dominio, puerto.
- **SSH** en pestañas con SSH.NET y un terminal propio (VT100/xterm: colores de 16 y 256, cursor,
  regiones de scroll, pantalla alternativa, historial con la rueda o Mayús+RePág), contraseña o
  clave privada, redimensionado del shell al cambiar la ventana, copiar/pegar (Ctrl+Mayús+C/V y
  botón derecho).
- Español e inglés, tema claro y oscuro siguiendo a Windows, «Acerca de» canónico.
