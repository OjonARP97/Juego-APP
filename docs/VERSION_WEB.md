# Jugar desde el navegador (sin instalar Unity)

GitHub arma solo una versión web del juego cada vez que hay cambios nuevos en `main`,
y la publica en esta dirección:

**https://ojonarp97.github.io/Juego-APP/**

Se puede abrir en la notebook o en el celular (Chrome, Edge, Firefox o Safari).

Para que funcione, hay que hacer **una sola vez** los pasos de abajo. Tardan unos 10 minutos.
Ninguna contraseña se comparte con nadie: se guardan como "secretos" en tu GitHub, que
nadie puede leer (ni siquiera vos después de guardarlos).

---

## Paso 1. Preparar tu cuenta de Unity

GitHub usa tu cuenta de Unity (con la licencia Personal gratis) para armar el juego.
No hace falta ningún archivo de licencia: solo el mail y una contraseña.

1. **Si entrás a Unity con Google, Apple o Facebook**, tu cuenta no tiene contraseña propia
   y hay que crearle una: entrá a https://id.unity.com, iniciá sesión con Google como siempre,
   andá a **Security** (Seguridad) y creá una contraseña. Seguís pudiendo entrar con Google igual.
2. En esa misma pantalla, fijate que la **verificación en dos pasos (2FA)** esté **apagada**.
   GitHub no puede escribir el código que te llega al celular o al mail.
3. Tenés que tener la licencia **Personal** activa (si ya usás Unity Hub, ya la tenés).

## Paso 2. Guardar los datos en GitHub como "secretos"

1. Entrá a https://github.com/ojonarp97/juego-app/settings/secrets/actions
   (o en el repo: **Settings > Secrets and variables > Actions**).
2. Tocá el botón verde **New repository secret** y creá estos dos, uno por vez:

| Name (nombre, escribilo igual) | Secret (valor) |
| --- | --- |
| `UNITY_EMAIL` | El mail de tu cuenta de Unity |
| `UNITY_PASSWORD` | La contraseña de tu cuenta de Unity (la del paso 1) |

3. En cada uno tocá **Add secret**.
4. Si ya habías creado un secreto `UNITY_LICENSE`, no hace falta: podés dejarlo o borrarlo.

> Nunca pegues estos datos en un chat ni se los mandes a nadie. Solo van en esta pantalla de GitHub.

## Paso 3. Prender GitHub Pages (la página donde se juega)

1. Entrá a https://github.com/ojonarp97/juego-app/settings/pages
   (o en el repo: **Settings > Pages**).
2. En **Build and deployment**, donde dice **Source**, elegí **GitHub Actions**.
3. Listo, no hace falta tocar nada más en esa pantalla.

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

- **"Faltan los secretos de Unity"**: revisá que los dos nombres estén escritos exactamente igual
  (`UNITY_EMAIL`, `UNITY_PASSWORD`).
- **Error de licencia, "credentials" o "two-factor"**: revisá el mail y la contraseña, que la 2FA esté apagada,
  y mirá tu mail: a veces Unity manda un aviso de "nuevo dispositivo" que hay que confirmar.
  Después, en Actions, abrí el que falló y tocá **Re-run jobs**.
- **"No available seats"**: entrá a https://id.unity.com y liberá las licencias viejas (Seats / Activations).
- **Unity del proyecto**: en GitHub se arma con Unity 6.3 LTS (6000.3.28f1), porque la imagen de Unity 6.7
  todavía no existe para GitHub. Vos podés seguir usando Unity 6.7 en tu compu.
- **La página dice 404**: revisá el Paso 3 y que el último "Versión web" en Actions esté en verde.
