# SECTOR 51: SEÑAL PERDIDA — FPS (Unity 6 / URP 2D)

Versión nueva e independiente del proyecto. `Assets/Scenes/SampleScene.unity` se conserva sin
modificaciones. `TestChamber.unity` sigue siendo el prototipo/regresión.

## Escenas

| Escena | Build index | Uso |
| --- | --- | --- |
| `Assets/Sector51FPS/Scenes/MainMenu.unity` | 0 | Pantalla principal / menú inicial |
| `Assets/Scenes/SampleScene.unity` | 1 | Implementación anterior, intacta |
| `Assets/Sector51FPS/Scenes/TestChamber.unity` | 2 | Prototipo / regresión |
| `Assets/Sector51FPS/Scenes/Level1_Desert.unity` | 3 | Nivel 1: El Desierto |
| `Assets/Sector51FPS/Scenes/Level2_Laboratory.unity` | 4 | Nivel 2: El Laboratorio |

Jerarquía mínima de escenas FPS: `Main Camera`, `Global Light 2D`, `Sector51_Runtime` (o `Sector51_MainMenu` en menú).
El runtime crea un Canvas *Screen Space Overlay* con un `RawImage` que muestra el framebuffer pixel art.

## Menú principal

`MainMenu.unity` usa `MainMenuBootstrap` para dibujar la pantalla principal en el mismo framebuffer pixel art:

- Fondo animado del desierto nocturno, instalación militar lejana, antenas, estrellas, niebla y luces intermitentes.
- Título destacado: `SECTOR 51: SEÑAL PERDIDA`.
- Botones: **NUEVA PARTIDA** (carga `Level1_Desert`), **CONTINUAR** (carga la escena guardada), **OPCIONES** (volumen y música) y **SALIR**.
- Transiciones de fade entre menú y nivel.

## Guardado / Continuar

- El guardado es mínimo y se almacena en `PlayerPrefs` mediante `Sector51SaveSystem`.
- Se guarda al avanzar de etapa/checkpoint en Nivel 1 y Nivel 2.
- **Continuar** carga la escena guardada (`Level1_Desert` o `Level2_Laboratory`) y restaura progreso, posición, llaves/códigos/flags conocidos, estado de puertas relevantes, salud, batería y linterna.
- **Nueva partida** limpia el guardado pendiente y arranca Nivel 1 desde el inicio.
- Al completar Nivel 1, se crea un handoff a Nivel 2 conservando salud, batería, linterna y llaves relevantes.

## Controles

| Acción | Control |
| --- | --- |
| Mover | W/A/S/D |
| Mirar | Ratón (clic para bloquear) o flechas |
| Correr | Shift |
| Linterna | F |
| Interactuar / confirmar | E |
| Teclado de acceso: introducir dígitos | 0–9 |
| Teclado de acceso: confirmar | Enter |
| Teclado de acceso: borrar dígito | Retroceso |
| Secuencia final: cambiar botón | Flechas izquierda/derecha |
| Secuencia final: pulsar botón | E |
| Puzzle de cableado: seleccionar cable | ↑/↓ |
| Puzzle de cableado: cambiar conector | ←/→ |
| Puzzle de cableado: confirmar | E |
| Cerrar overlay/puzzle | ESC |
| Pista contextual manual | H |
| Pausa / reanudar | ESC |
| Reiniciar tras muerte/final | R |

## Nivel 1: El Desierto — infiltración lineal

El nivel se genera de forma procedural desde `Level1Bootstrap` + `DesertLevelFactory`.
Ruta única: llegada al desierto → perímetro militar → puesto de vigilancia → entrada al complejo subterráneo.

Progresión: radio/antena, tarjeta perimetral, código de verja `1959`, tarjeta principal, código de seguridad `0751`, protocolo `C-A-B`, apertura de entrada subterránea. Cámaras con conos visibles y alerta no letal. Sin enemigos perseguidores, sin combate, sin puzzles de cableado/energía de Nivel 2.

Al completar Nivel 1, el juego hace transición a `Level2_Laboratory` conservando estado del jugador.

## Nivel 2: El Laboratorio — implementación actual

El nivel se genera de forma procedural desde `Level2Bootstrap` + `LabLevelFactory` en la escena `Level2_Laboratory.unity`.
Usa el mismo motor pseudo-3D 2D, controles, HUD, linterna, batería, vida, interacción, guardado y checkpoints.

### Diseño implementado

- **Laboratorio subterráneo** con salas de entrada, control auxiliar, generador, oficina de investigación, seguridad, sala de energía principal y extracción.
- **Energía/generadores**: puzzle de cableado auxiliar restaura energía auxiliar; puzzle principal restaura energía principal. Los generadores se activan tras completar su cableado.
- **Puertas de seguridad**: puerta auxiliar depende de energía auxiliar, puerta de seguridad requiere tarjeta del laboratorio, puerta principal/extracción dependen de energía principal.
- **Terminales, documentos y transmisiones**: registros, radios/terminales y señales dan contexto, pistas y progresión.
- **Puzzles eléctricos**: usa `CablePuzzle` (ya existente en el proyecto) para cableado auxiliar y principal.
- **Primer enemigo rápido**: `EnemyBrain` configurable; criatura rápida activada en la fase de energía principal/contención. Ataca y persigue, integrándose con vida/HUD.
- **Checkpoints**: guardado por avance de etapa en `Sector51SaveSystem`.

### Progresión implementada

1. Llegada al laboratorio y transmisión inicial.
2. Leer terminal/documento auxiliar y resolver puzzle de cableado auxiliar.
3. Activar generador auxiliar para restaurar energía auxiliar.
4. Obtener tarjeta del laboratorio en investigación.
5. Abrir puerta de seguridad y acceder a energía principal.
6. Resolver cableado principal y activar generador principal.
7. Abrir extracción y llegar al elevador evitando/sobreviviendo al enemigo rápido.

## Arquitectura

```
Assets/Sector51FPS/
  Runtime/
    Core/         GridMap, TestMapFactory, LightField, PlayerVitals,
                  FirstPersonController, Flashlight, GameContext, FpsTuningSettings,
                  Sector51SaveSystem
    Rendering/    FrameBuffer, PixelTexture, PixelFont, TextureLibrary,
                  DesertPixelArt, RaycastingRenderer, HudRenderer, Billboard,
                  SurveillanceCone
    Gameplay/     InteractionSystem, Interactables, EnemyBrain
    Level1/       Level1Bootstrap, DesertLevelFactory, AccessKeypad,
                  ButtonSequencePuzzle, SecurityCamera, DesertInteractables,
                  Level1Audio, CablePuzzle
    Level2/       Level2Bootstrap, LabLevelFactory
    Menu/         MainMenuBootstrap, Sector51GameBoot
    Bootstrap/    Sector51Bootstrap (TestChamber)
  Resources/      FPS_Tuning.asset
  Scenes/         MainMenu.unity, TestChamber.unity, Level1_Desert.unity, Level2_Laboratory.unity
  Captures/       capturas de validación
  README.md
  VALIDATION.md
```

## Estado

Incluye: menú principal, guardado/continuar, Nivel 1 completo, transición Nivel 1→Nivel 2, Nivel 2 jugable con energía, generadores, cableado, terminales/documentos/transmisiones, puertas de seguridad, enemigo rápido y checkpoint.

Pendiente / limitaciones:
- Nivel 3, finales, jefe y narrativa completa pendientes.
- El enemigo rápido se activa con la restauración de energía principal para mantener pacing; no patrulla antes de esa fase.
- No hay inventario complejo ni combate avanzado; la interacción es E/overlays existentes.
- Validación automatizada se apoya en hooks/debug y smoke tests Play Mode MCP; falta pasada manual completa de QA humano.
- `LightField` no tiene oclusión por paredes.
- No se ha medido rendimiento en build standalone.
