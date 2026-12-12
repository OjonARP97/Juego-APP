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
      BuildingVisuals.cs        Modelos 3D simples hechos con cubos (se reemplazan después)
      IBuildingInterior.cs      Enganche para interiores (restaurante, garage)
    City/
      CityGrid.cs               Terreno y casilleros ocupados
      CityManager.cs            Reglas: construir, mejorar, recolectar
      CityController.cs         Toques/clics: seleccionar, ubicar edificios
    CameraControl/CityCamera.cs Cámara: arrastrar y zoom
    Input/PointerInput.cs       Mouse y pantalla táctil con el mismo código
    UI/                         Interfaz creada por código (HUD, menús, paneles)
```

## Dónde se enchufan las próximas etapas

- **Etapa 2, restaurante:** crear un componente `RestaurantInterior` que implemente `IBuildingInterior`
  y se agregue al edificio `restaurante`. Su `IncomeMultiplier` ya se aplica al ingreso y su estado ya
  se guarda (`BuildingSave.interiorJson`). Después, sacar `ComingSoon = true` del catálogo.
- **Etapa 3, garage y carreras:** `GarageInterior` (también `IBuildingInterior`) para armar autos, y una
  escena aparte para las carreras. Las carreras pagan con `Wallet.Add(CurrencyType.Coins, ...)`.
- **Etapa 4, banco central y armería:** ya están en el catálogo como `CentralBank` y `Armory`.
- **Etapa 5, cofres y skins:** las skins se guardan en `SaveData.ownedSkins` y en `BuildingSave.skinId`.
  La moneda premium es `CurrencyType.Gems`. Las probabilidades de cada cofre se van a definir en datos
  y se muestran siempre en pantalla.
- **Etapa 6, mundos:** `SaveData.worldRegionId` guarda la provincia o país elegido.
- **Etapa 7, online:** `SaveSystem` es el único lugar que lee y escribe la partida; ahí se conecta el servidor.

## Agregar un edificio nuevo

Abrí `BuildingCatalog.cs`, copiá una entrada y cambiá `Id` (único), nombre, precio e ingreso. Listo.
