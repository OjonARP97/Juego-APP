# Plan del juego por etapas

Todo se va desbloqueando con el nivel del jugador, no aparece todo de una.

1. **Ciudad base** ✅: terreno, construir y mejorar casas, locales y fábricas, monedas, ingresos, niveles y guardado.
2. **Interior de locales** ✅ (boceto): restaurante con mejoras internas (cocina, chef, mesas, mozos, decoración, menú) que multiplican su ingreso, y hornallas para cocinar y servir platos.
3. **Garage y carreras** ✅ (boceto): comprar autos y mejorar sus piezas (motor, turbo, neumáticos, suspensión) dentro del garage. Carreras **offline contra 3 bots** en 3 circuitos y **contrarreloj** que guarda tus récords. Comparar los tiempos con amigos necesita el modo online (etapa 7).
4. **Banco central, ejército y armería** ✅ (boceto): el banco central guarda tu tesoro y lo defienden tu ejército y su torreta cuando llegan bandidos. En la armería entrenás y mejorás tropas (soldado, tirador, blindado) y atacás 5 bases enemigas en batallas 3D. Atacar a otros jugadores llega con el online (etapa 7).
5. **Misiones, cofres y skins** ✅ (boceto): misiones que dan cofres. Los cofres traen **solo cosas cosméticas** (skins de autos, edificios y decoración), nunca ventajas de rendimiento. Se pueden comprar con dinero real y **siempre se muestran las probabilidades** de cada premio antes de abrir. En el boceto la compra con dinero real es de prueba (da las gemas gratis); cobrar de verdad necesita conectar Google Play / App Store.
6. **Mundos de provincias y países** ✅ (boceto): cada provincia y cada país es un mundo ficticio con su propia ciudad y un bonus de ingreso. Para ir a otra provincia hay que construir un **micro** en el garage, y para otro país un **avión**. Hay **4 países con 3 provincias cada uno** (ver `estilo-visual/listado-construcciones.md`): Valdoria (tu país, nieve), Nova Verde (bosque), Ferrania (ciudad) y Solmara (playa). Cada país usa sus propios dibujos (`Assets/Resources/Paises/<País>`, con la misma forma que `Resources/Gemini`); lo que todavía no está dibujado se toma de Valdoria. **Valdoria ya tiene sus dibujos; Nova Verde es el siguiente** (pedidos para Gemini en `estilo-visual/nova-verde/prompts-gemini-nova-verde.md`).
7. **Online** (se hace al final de todo, cuando las etapas 1 a 6 estén definidas, con su parte visual corregida): amigos, clanes, comercio, eventos, pase de temporada, escudo, y ataques interactivos (cada jugador arma sus defensas y el atacante elige cómo entrar).

## Ideas para más adelante (anotadas, todavía no se hacen)

- **Cada cosa con su estilo**: cada edificio, mejora y objeto va a tener su propio estilo visual
  (por ahora todo es un boceto con cubos y botones).
- **Elegir entre modelos al comprar**: cuando comprás algo, por ejemplo una cocina para el restaurante,
  vas a poder elegir entre varios modelos, cada uno con atributos distintos (más rápida, más hornallas,
  más barata, más linda, etc.). Lo mismo para el resto de las mejoras.
  Los autos del garage ya funcionan así (cada modelo tiene velocidad, aceleración, giro y agarre distintos),
  así que se puede usar como base para las cocinas, mesas, decoración, etc.
- **Espiar otras provincias y países (camuflaje)**: construir en otra provincia o país no es solo para ganar plata,
  sino para **estudiar esas civilizaciones**: copiar sus mejoras, sus camuflajes y conocer las defensas de su banco.
  - Para no ser descubierto, tus edificios tienen que **imitar la fachada** del lugar (su estilo propio).
  - Un edificio nuevo, la **Investigación**, sirve para generar (aprender) los estilos de las otras ciudades.
  - Si te detectan como intruso, **prenden fuego el edificio**, te **echan de esa ciudad** y no podés volver
    por un tiempo.
  - Falta definir: cómo se calcula que te detecten, cuánto tiempo no podés volver, qué se puede robar
    y cómo se usa lo robado en tu ciudad.
