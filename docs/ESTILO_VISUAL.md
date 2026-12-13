# Estilo visual

Dirección elegida con Toto: **más realista**, con un estilo propio para cada parte del juego.
Se avanza por partes, un PR por parte, y se va retocando.

| Parte | Referencia de estilo (solo como idea, con arte propio) | Estado |
| --- | --- | --- |
| Ciudad | Simulador de ciudad visto desde arriba | Parte 1 en curso |
| Restaurante | Interior acogedor visto en diagonal | Pendiente |
| Carreras | Pique de 400 m visto de costado, con tacómetro y nitro | Pendiente |
| Ataques | Estrategia clásica vista desde arriba (el banco va en una zona aparte) | Pendiente |

## Ciudad (parte 1)

- Los edificios se arman por código (`Assets/Scripts/Buildings/BuildingVisuals.cs`) con texturas de fotos:
  ladrillo, revoque, tejas, chapa y hormigón. Tienen ventanas con marco, balcones, toldos, carteles,
  techos a dos aguas o en diente de sierra, y equipos en las terrazas.
- La pintura (skin) cambia el color del revoque, de la chapa o del toldo según el edificio.
- Alrededor de la zona construible hay una avenida con veredas, faroles, autos, un barrio de decoración y árboles.
- Luz de sol baja con sombras suaves, cielo, reflejos en los vidrios y bordes suavizados.
- Todo se junta en pocas mallas por edificio para que ande bien en el celular.
- Para ver cómo queda: la prueba automática abre el juego con `?prueba=ciudad`, arma una ciudad de muestra
  y saca fotos (`smoke-test-ciudad*.png` en el artefacto `captura-prueba` de cada corrida).

## Texturas

Las fotos de `Assets/Resources/Texturas` son de [Poly Haven](https://polyhaven.com) (licencia CC0:
se pueden usar en el juego sin pedir permiso ni pagar). Archivo original de cada una:

| Archivo | Poly Haven |
| --- | --- |
| asfalto.jpg | asphalt_02 |
| pasto.jpg | leafy_grass |
| vereda.jpg | concrete_pavers |
| ladrillo.jpg | red_brick_03 |
| revoque.jpg | white_plaster_02 |
| tejas.jpg | clay_roof_tiles_02 |
| hormigon.jpg | concrete_floor_02 |
| chapa.jpg | corrugated_iron_02 |
