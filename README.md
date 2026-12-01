# Faro de Hielo

Arcade 2D de supervivencia para un jugador. Una tormenta amenaza con apagar el faro. Recorre el arrecife congelado, recoge baterías y vuelve al círculo de luz antes de que se acabe el tiempo.

## Jugar

1. Añade este proyecto a Unity Hub y ábrelo con **Unity 6.6 (6000.6.9f1)**.
2. Abre `Assets/Scenes/Faro.unity` y pulsa **Play**.
3. Pulsa **Enter** o selecciona **Jugar**.

| Control | Acción |
| --- | --- |
| WASD o flechas | Moverse |
| Espacio | Impulso breve para esquivar remolinos |
| Esc | Pausar o continuar |
| Enter | Iniciar, continuar o reiniciar |

Recoge hasta dos baterías por viaje. Cada batería entregada recupera hasta 9 segundos de luz. Un remolino resta 6 segundos y los remolinos se multiplican conforme avanzan las entregas. Entrega ocho baterías para ganar.

## MCP para Unity

El proyecto incluye **MCP for Unity v10.3.0** en `Packages/manifest.json`. En Unity, abre **Window → MCP for Unity** y arranca el servidor local. Conecta tu cliente MCP a `http://127.0.0.1:8080/mcp`. La documentación del paquete incluye los pasos para instalar Python y `uv`, y configurar clientes compatibles.

[Guía de instalación de MCP for Unity](https://coplaydev.github.io/unity-mcp/getting-started/install)

Durante el desarrollo se usó el cliente de línea de comandos de MCP for Unity para crear la escena `Faro`, inspeccionar su jerarquía y entrar en modo Play. Desde MCP se comprobó la recogida y entrega de baterías, la recarga de la luz, el daño de los remolinos, la victoria, la derrota y el reinicio.

La escena guarda la cámara ortográfica y el controlador `FaroGame`. El controlador genera el escenario y los sprites durante la partida.
