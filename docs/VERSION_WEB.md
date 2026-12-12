# Jugar desde el navegador (sin instalar Unity)

GitHub arma solo una versión web del juego cada vez que hay cambios nuevos en `main`,
y la publica en esta dirección:

**https://ojonarp97.github.io/juego-app/**

Se puede abrir en la notebook o en el celular (Chrome, Edge, Firefox o Safari).

Para que funcione, hay que hacer **una sola vez** los pasos de abajo. Tardan unos 15 minutos.
Ninguna contraseña se comparte con nadie: se guardan como "secretos" en tu GitHub, que
nadie puede leer (ni siquiera vos después de guardarlos).

---

## Paso 1. Conseguir la licencia gratis de Unity (archivo `.ulf`)

Unity necesita una licencia para armar el juego, aunque sea la gratis. Se saca así:

1. Entrá a https://unity.com/download y descargá **Unity Hub**. Instalalo.
   *Solo el Hub, no hace falta instalar el editor de Unity (que pesa varios GB).*
2. Abrí Unity Hub e **iniciá sesión** con tu cuenta de Unity (si no tenés, creala gratis).
3. Tocá el **engranaje** (Preferencias / Settings) y entrá a **Licenses** (Licencias).
4. Tocá **Add** (Agregar) y elegí **Get a free personal license** (licencia personal gratis).
   Aceptá. Hacelo aunque ya te aparezca una licencia, así se crea el archivo.
5. Buscá el archivo de la licencia:
   - **Windows:** abrí el Explorador de archivos, hacé clic en la barra de dirección de arriba,
     pegá `C:\ProgramData\Unity` y apretá Enter. Ahí está **`Unity_lic.ulf`**.
   - **Mac:** en Finder, menú **Ir > Ir a la carpeta…**, pegá
     `/Library/Application Support/Unity` y Enter. Ahí está **`Unity_lic.ulf`**.
6. Abrí `Unity_lic.ulf` con el **Bloc de notas** (Windows: clic derecho > Abrir con > Bloc de notas)
   o con **TextEdit** (Mac). Vas a ver mucho texto raro: es normal. Dejalo abierto para el paso 2.

> **Ojo si entrás a Unity con Google o Apple:** la cuenta necesita una contraseña propia.
> Entrá a https://id.unity.com, buscá la parte de contraseña y creá una. Esa es la que va en `UNITY_PASSWORD`.

## Paso 2. Guardar la licencia en GitHub como "secretos"

1. Entrá a https://github.com/ojonarp97/juego-app/settings/secrets/actions
   (o en el repo: **Settings > Secrets and variables > Actions**).
2. Tocá el botón verde **New repository secret** y creá estos tres, uno por vez:

| Name (nombre, escribilo igual) | Secret (valor) |
| --- | --- |
| `UNITY_LICENSE` | Todo el texto del archivo `Unity_lic.ulf` (en el Bloc de notas: Ctrl+A para elegir todo, Ctrl+C para copiar, y lo pegás acá) |
| `UNITY_EMAIL` | El mail de tu cuenta de Unity |
| `UNITY_PASSWORD` | La contraseña de tu cuenta de Unity |

3. En cada uno tocá **Add secret**.

> Nunca pegues estos datos en un chat ni se los mandes a nadie. Solo van en esta pantalla de GitHub.

## Paso 3. Prender GitHub Pages (la página donde se juega)

1. Entrá a https://github.com/ojonarp97/juego-app/settings/pages
   (o en el repo: **Settings > Pages**).
2. En **Build and deployment**, donde dice **Source**, elegí **GitHub Actions**.
3. Listo, no hace falta tocar nada más en esa pantalla.

## Paso 4. Cerrar sesión en Unity Hub

En Unity Hub, tocá tu foto o iniciales arriba y elegí **Sign out** (cerrar sesión).
Así Unity no cuenta tu compu y GitHub como dos lugares usando la licencia a la vez.
Si después querés usar Unity Hub en tu compu, volvés a entrar sin problema.

---

## ¿Y ahora?

- Cada vez que se acepte (merge) un cambio en `main`, GitHub arma y publica el juego solo.
  Tarda entre 15 y 40 minutos la primera vez, y menos las siguientes.
- Para ver cómo va: pestaña **Actions** del repo, ítem **Versión web**.
  Verde = listo, rojo = falló (avisale a Claude y lo revisa).
- Para lanzarlo a mano: **Actions > Versión web > Run workflow**.
- La partida en la web se guarda en ese navegador. Si jugás en el celular y en la notebook,
  son dos partidas distintas (por ahora).

## Si algo falla

- **"Faltan los secretos de Unity"**: revisá que los tres nombres estén escritos exactamente igual
  (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`).
- **Error de licencia o "activation failed"**: repetí el Paso 1 (agregar la licencia gratis de nuevo),
  copiá otra vez el archivo `.ulf` y actualizá el secreto `UNITY_LICENSE`.
- **La página dice 404**: revisá el Paso 3 y que el último "Versión web" en Actions esté en verde.
