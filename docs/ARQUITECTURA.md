# Cómo está organizado el código

Todo el juego se arma **por código** al tocar Play, así no hay que configurar nada a mano en el editor.
`GameBootstrap` crea el `GameManager` automáticamente en cualquier escena.

```
Assets/
  Editor/ProjectSetup.cs        Crea la escena "Ciudad" y el menú "Juego" del editor
  Scripts/
    Core/
      GameBootstrap.cs          Arranca el juego solo
      GameManager.cs            Crea todo, guarda/carga, hace avanzar el tiempo
      GameEvents.cs             Avisos globales (mensajes, selección, cambios)
      SaveData.cs               Qué se guarda de la partida
      SaveSystem.cs             Guardado en archivo JSON local
    Economy/Wallet.cs           Monedas y gemas (moneda premium)
    Progression/PlayerProgress  Nivel y experiencia del jugador
    Buildings/
      BuildingDefinition.cs     Datos de cada tipo de edificio (precio, ingreso, nivel...)
      BuildingCatalog.cs        La lista de todos los edificios (acá se balancea)
      Building.cs               Un edificio construido: junta monedas, sube de nivel
      BuildingVisuals.cs        Dibujo 2D de Valdoria de cada edificio (nivel 1/4/7/10 y accesorios); cubos de respaldo
      IBuildingInterior.cs      Enganche para interiores (restaurante, garage)
    City/
      CityMap.cs                Plano de Valdoria: 128 x 128, anillos por nivel, zona del banco, paisaje
      IsoView.cs                Vista isométrica 2D: carga los dibujos y los para mirando a la cámara
      Landscape.cs              Paisaje fijo del borde (río, puentes, montañas, tren, ruta, molinos, pinos)
      StreetLayer.cs            Calles y cercos del jugador, con semáforos solos en los cruces
      CityGrid.cs               Terreno y casilleros ocupados (edificios, calles y cercos)
      CityManager.cs            Reglas: construir, mejorar, recolectar
      CityController.cs         Toques/clics: seleccionar, ubicar edificios
    CameraControl/CityCamera.cs Cámara fija ortográfica (isométrica): arrastrar y zoom, no gira
    Input/PointerInput.cs       Mouse y pantalla táctil con el mismo código
    Restaurant/
      RestaurantData.cs         Platos y mejoras del restaurante (acá se balancea) y qué se guarda
      RestaurantInterior.cs     Lógica del interior: hornallas, servir platos, mejoras, multiplicador
      RestaurantScreen.cs       Pantalla del interior (boceto hecho con la interfaz)
    Garage/
      GarageData.cs             Autos, piezas y circuitos (acá se balancea) y qué se guarda
      GarageInterior.cs         Lógica del garage: comprar autos, mejorar piezas, premios y récords
      GarageScreen.cs           Pantalla del garage (boceto hecho con la interfaz)
    Racing/
      RaceTrack.cs              Arma el circuito en 3D a partir de sus puntos y sabe dónde está cada auto
      RaceCar.cs                Un auto: física simple, vueltas, y manejo automático de los bots
      RaceManager.cs            La carrera: largada, cámara, controles en pantalla y resultado
    Army/
      ArmyData.cs               Tropas, bases enemigas y bandidos (acá se balancea) y qué se guarda
      ArmoryInterior.cs         Armería: entrenar tropas (con hora de inicio, sigue con el juego cerrado), mejorarlas y atacar
      ArmoryScreen.cs           Pantalla de la armería (boceto)
      CentralBankInterior.cs    Banco central: ataques de bandidos cada tanto y simulacro de defensa
      CentralBankScreen.cs      Pantalla del banco (boceto)
      BattleSim.cs              La batalla en números (sin dibujar). Sirve para mirarla y para resolverla sola
      BattleView.cs             Dibuja la batalla en 3D lejos de la ciudad, con su cámara y botones
    Cosmetics/
      CosmeticsData.cs          Skins, cofres con sus chances, paquetes de gemas y misiones (acá se balancea) y qué se guarda
      CosmeticsManager.cs       Misiones (cuentan con GameEvents.RaiseMission), cofres, sorteo de premios y skins puestas
      CosmeticsScreen.cs        Pantalla "Misiones y cofres" (boceto)
      SkinScreen.cs             Pantalla "Estilo" de un edificio: pintura y adorno
    World/
      WorldData.cs              Provincias, países, micro y avión (acá se balancea) y qué se guarda
      WorldManager.cs           Dónde estás, construir micro y avión, y viajar (guarda una ciudad y arma la otra)
      WorldScreen.cs            Pantalla "Mapa" (boceto)
    Core/SelfTest.cs            Prueba automática de la carrera y del ejército (la usa GitHub con "?prueba=carrera")
    UI/                         Interfaz creada por código (HUD, menús, paneles, HoldButton,
                                InteriorScreenBase para las pantallas de "por dentro")
```

## Dónde se enchufan las próximas etapas

- **Etapa 2, restaurante (hecha):** `RestaurantInterior` implementa `IBuildingInterior` y `CityManager.Spawn`
  lo agrega a los edificios de categoría `Restaurant`. Su estado se guarda en `BuildingSave.interiorJson`.
  Las hornallas guardan la hora de inicio, así los platos se cocinan con el juego cerrado.
- **Etapa 3, garage y carreras (hecha, boceto):** `GarageInterior` (también `IBuildingInterior`) guarda autos,
  piezas y récords en `BuildingSave.interiorJson`. Las carreras se arman en la misma escena, lejos de la ciudad
  (`RaceManager`), y se borran al terminar; se pueden pasar a una escena aparte más adelante.
  Los autos no chocan entre sí todavía (a propósito, para el boceto).
  El micro y el avión (etapa 6) no son autos de carrera: están en `WorldCatalog.Vehicles` y se construyen desde el garage.
- **Etapa 4, banco central, ejército y armería (hecha, boceto):** `ArmoryInterior` guarda el ejército, la cola
  de entrenamiento, el nivel de cada tropa y las bases ganadas. `CentralBankInterior` guarda cuándo llegan los
  próximos bandidos y el historial. Las batallas usan `BattleSim` (lógica pura): el banco la corre "sin mirar"
  para los bandidos (también lo que pasó con el juego cerrado, hasta 2 ataques) y `BattleView` la dibuja.
  Para el online (etapa 7), el ataque a otro jugador es la misma `BattleSim` con su ejército como defensor.
- **Etapa 5, misiones, cofres y skins (hecha, boceto):** `CosmeticsManager` (lo crea `GameManager`) guarda todo en
  `SaveData.cosmetics` y las skins que tenés en `SaveData.ownedSkins`. Cada edificio guarda su pintura en
  `BuildingSave.skinId` y su adorno en `BuildingSave.decorId` (`Building.RefreshLook` lo vuelve a dibujar).
  Las misiones escuchan `GameEvents.MissionProgress`: para que algo nuevo cuente, llamá
  `GameEvents.RaiseMission(clave, cantidad)`. Las chances de cada cofre están en `CosmeticsCatalog.Chests`
  y se muestran siempre en pantalla. La compra de gemas con dinero real es de prueba: se conecta con
  Unity IAP (Google Play / App Store) en `CosmeticsManager.BuyGemPackTest`.
- **Etapa 6, mundos (hecha, boceto):** `WorldManager` (lo crea `GameManager`) sabe dónde estás (`SaveData.worldRegionId`).
  La ciudad donde estás va en `SaveData.buildings` como siempre; las demás, en `SaveData.world.cities`, con la hora en
  que te fuiste para pagarte al volver (hasta 8 horas). Viajar (`WorldManager.TryTravel`) guarda la ciudad actual,
  la saca de la escena (`CityManager.ClearAll`) y arma la del destino (`CityManager.LoadBuildings`), sin recargar la escena.
  `CityGrid.ApplyTheme` pinta el terreno, los árboles y el cielo de cada lugar. El bonus de ingreso de cada lugar se aplica
  en `Building.IncomeAtLevel`. Cada ciudad tiene sus propios edificios (garage, banco, armería y su ejército incluidos);
  monedas, gemas, nivel, skins y el micro y el avión son los mismos en todos lados.
- **Etapa 7, online:** `SaveSystem` es el único lugar que lee y escribe la partida; ahí se conecta el servidor.

## Valdoria (2D isométrico)

- Los dibujos están en `Assets/Resources/Valdoria/Edificios` (`{dibujo}-n{1,4,7,10}[-{modelo}].png`) y
  `Assets/Resources/Valdoria/Decoracion` (`{dibujo}-n{nivel del modelo}.png`). `Editor/ValdoriaSpriteImporter.cs`
  los importa solos como sprites con el punto de apoyo abajo al centro (la punta de abajo del rombo).
- La cámara es ortográfica con un ángulo fijo de 30° (`IsoView.Rotation`): el rombo de cada casilla queda 2:1.
  Cada dibujo es un sprite parado mirando a la cámara, apoyado en la punta del terreno más cercana a la cámara
  y con el ancho del rombo (`IsoView.AnchorOffset` y `FootprintWidth`). Así el orden de dibujo sale solo por la distancia.
- `BuildingDefinition.Art`, `Models` (modelos para elegir, con nivel de desbloqueo), `Depth` (terrenos no cuadrados),
  `Happiness` y `HappinessRadius` (decoración). `CityManager.RecomputeHappiness` calcula la felicidad de cada edificio.
- Calles y cercos se guardan en `SaveData.roads` / `fences` (casilla = y * 128 + x), y por ciudad en `RegionCitySave`.
- `SaveData.version` 2 = mapa grande: las partidas de antes se pasan con `CityManager.MigrateOldCity`.

## Agregar un edificio nuevo

Abrí `BuildingCatalog.cs`, copiá una entrada y cambiá `Id` (único), nombre, precio e ingreso. Listo.
