# Elegir qué pantalla del equipo remoto se ve

**Fecha:** 2026-11-20 · **Estado:** propuesta; falta una prueba que decide el camino · **Afecta a:** RDP

> La 2026.11.20.0 traía botones para elegir la pantalla **del PC local**; no era eso y se quitaron
> en la 2026.11.20.1.

## Lo que se quiere

El equipo remoto tiene 3 pantallas. En la pestaña de RC Manager se quiere elegir cuál de las 3 se
ve (botones 1 · 2 · 3), como quien cambia de monitor.

## Cómo reparte Windows las pantallas en RDP

Al conectar, el **cliente** (mstsc, o RC Manager con el control de Windows) manda al servidor la
lista de sus monitores: cuántos, tamaño, posición y cuál es el principal (`TS_UD_CS_MONITOR`, en
los datos del inicio de la conexión). El servidor monta la sesión con **esos** monitores, en un
adaptador de pantalla virtual (*Microsoft Remote Display Adapter*), no con sus monitores físicos:

- Mientras dura la sesión, las 3 pantallas físicas del remoto muestran la pantalla de bloqueo.
- La sesión tiene tantas pantallas como mande el cliente. Hoy RC Manager manda **una**, del tamaño
  de la pestaña, así que Windows mete en ella las ventanas que estaban en la 2 y la 3.
- Durante la sesión el cliente puede cambiar la disposición (canal *Display Control*, RDP 8.1+); es
  lo que hace RC Manager al cambiar el tamaño de la pestaña, pero con un solo monitor.
- Al volver alguien a la consola, las ventanas vuelven a las 3 pantallas físicas.

Por eso «elegir una de las 3 del remoto» en RDP es: **que la sesión tenga 3 pantallas y en la
pestaña enseñar una**.

## Lo que ya hay

«Usar todos los monitores en pantalla completa» (pestaña Pantalla de la conexión): en pantalla
completa la sesión recibe los 3 monitores de este PC (que también tiene 3 de 1920×1080) y cada
pantalla remota sale en un monitor local. **Sirve ya** para ver las 3 a la vez, pero no dentro de
la pestaña ni eligiendo una.

## Propuesta: sesión con 3 pantallas y botones para ver una

1. La sesión se conecta con varios monitores aunque esté en la pestaña.
2. El control de Windows dibuja el escritorio entero (3 × 1920 = 5760×1080). Se mete en un panel que
   recorta y se desplaza al trozo de la pantalla elegida: sin escalar, se ve la pantalla 2 tal cual.
3. En la cabecera de la pestaña, un botón por **pantalla remota** (icono con su número) cambia el
   trozo que se ve, al momento y sin reconectar. Otro botón opcional: «todas», escaladas en la pestaña.
4. En la conexión se guarda la pantalla remota que se ve al abrir.

### El problema que hay que probar primero (≈ 1 h)

- Con `UseMultimon` el control de Windows **se pone solo a pantalla completa** al conectar (por eso
  hoy se pide solo al entrar en pantalla completa: [AxRdpControl.cs:86](../Sessions/AxRdpControl.cs#L86)).
  Hay que probar si con `ContainerHandledFullScreen = 1` (pantalla completa a cargo de RC Manager) se
  queda en la ventana con los 3 monitores. Si no, este camino no va.
- El control solo sabe mandar los monitores **de este PC** (`UseMultimon` y, sin documentar,
  `SelectedMonitors`). Aquí hay 3, así que sirve; en un PC con un monitor la sesión tendría uno solo
  y los botones no saldrían.
- Ver si el ratón y el teclado van bien en la parte desplazada (coordenadas), y si las 3 pantallas
  remotas se quedan a 1920×1080 aunque la pestaña sea más pequeña (entonces la pantalla elegida
  saldría escalada para caber, que es lo normal).

### Si el control no se deja

- **Cambiar el motor RDP a FreeRDP** (Apache 2.0, compatible con la regla de licencias): deja
  inventar la disposición de monitores que se quiera (3 de 1920×1080 aunque el PC local tenga
  uno). Es un trabajo grande (días): todas las opciones de la conexión pasan por él.
- **Ver la consola física («shadow»)**: `mstsc /shadow:<sesión> /v:<equipo> /control` enseña lo que
  hay de verdad en las 3 pantallas físicas, sin echar a quien esté delante. Pide una directiva en el
  remoto («Establecer reglas para el control remoto de sesiones de Servicios de Escritorio remoto»)
  y ser administrador; y habría que ver si el control de Windows lo admite o si solo va con mstsc.

## Orden y tiempo

| Paso | Tiempo |
|---|---|
| Prueba: `UseMultimon` en la pestaña con `ContainerHandledFullScreen = 1` | ≈ 1 h |
| Panel que recorta y se desplaza + botones por pantalla remota | ≈ 3 h |
| Guardar la pantalla de inicio, pruebas, textos | ≈ 1,5 h |
| (Solo si la prueba falla) FreeRDP o shadow | días / por ver |

**Para Josep:** ¿el remoto lo usas tú solo (te vale que sus pantallas físicas se bloqueen mientras
estás conectado) o hay alguien delante cuya sesión quieres ver (entonces es «shadow»)?
