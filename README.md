# 💸 Money Overlay para Windows (HUD Financiero en Tiempo Real)

Un Overlay nativo para Windows moderno, ultra-ligero y de alto rendimiento. Muestra cotizaciones financieras en tiempo real siempre encima de tus ventanas y juegos, **sin interferir con tu ratón** (modo *click-through* 100% transparente a los clics).

---

## 🚀 Información Mostrada

1. **₿ Bitcoin (BTC en USD)**: Precio actual **sin decimales** (ej. `$79,622`) y porcentaje de cambio 24h.
2. **🐸 Pepe (PEPE en USD)**: Muestra directamente los **dígitos activos** sin ceros a la izquierda (ej. si está en `0.00000427` muestra `427`, si sube a `0.00001427` muestra `1427`).
3. **📈 Nasdaq 100 (NDX)**: Cotización del índice **sin decimales** (ej. `28,958 pts`) y variación diaria.
4. **💵 USD a MXN**: Tipo de cambio actual de 1 Dólar Estadounidense a Pesos Mexicanos (ej. `$18.71 MXN`).
5. **🟢 Indicador de Estado**: Punto verde sutil que pulsa en cada sincronización (el reloj de texto ha sido removido a petición).

---

## 🔒 Modo Click-Through (No interactivo)

Por defecto, el overlay utiliza las banderas nativas de la API de Windows `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW`:
- **Pasa todos los clics a través**: Puedes hacer clic, arrastrar y jugar en cualquier ventana, juego o navegador que esté debajo del overlay. El overlay nunca robará el foco ni bloqueará tus clics.
- **Siempre visible (*Topmost*)**: Cuenta con un watchdog que garantiza que siempre permanezca sobre otras ventanas.
- **Limpio en la barra de tareas**: No satura la barra de tareas ni el selector `Alt + Tab`.

---

## 🎯 ¿Cómo Moverlo o Cambiar su Posición?

Para posicionar el overlay en tu monitor:

1. **Presiona el atajo global de teclado:**
   ```
   Ctrl + Alt + M
   ```
   *(También puedes hacer doble clic en el icono verde de la bandeja del sistema o seleccionar "Desbloquear").*
2. Aparecerá un banner superior azul: **"🔓 MODO MOVER ACTIVO"** y un borde cian brillante.
3. Haz clic sobre el overlay y **arrástralo libremente** a cualquier parte de tu pantalla o a otro monitor.
4. Vuelve a presionar **`Ctrl + Alt + M`** para **bloquearlo**. El overlay volverá a ser 100% click-through y recordará automáticamente esa posición para la próxima vez.

---

## 🛠️ Menú en la Bandeja del Sistema (System Tray)

En la barra de tareas, junto al reloj de Windows, encontrarás un icono circular verde con el símbolo **`$`**. Haz clic derecho sobre él para acceder a:

- **🔒 Bloquear / 🔓 Desbloquear (Ctrl+Alt+M)**: Alterna entre el modo click-through y el modo movimiento.
- **🌙 Modo Dormir (Pantalla Gigante) [Ctrl+Alt+D]**: 
  - Agranda automáticamente el overlay para cubrir casi toda la pantalla (~80% del monitor) y lo centra vertical y horizontalmente.
  - Diseñado con números gigantes y fondo OLED oscuro de alto contraste para poder ver tus cotizaciones desde la cama o a metros de distancia.
  - Pulsa **`Ctrl + Alt + D`** nuevamente (o haz clic en el banner superior) para restaurar al instante su tamaño y posición normal.
- **✨ Modo Minimalista (Solo nombre y precio)**:
  - Oculta los iconos circulares y los porcentajes de variación 24h.
  - Deja únicamente el nombre del activo y su cotización en números limpios y nítidos.
  - Encoge el tamaño total del widget casi a la mitad para ocupar el mínimo espacio posible en tu pantalla.
- **🔍 Tamaño / Escala**:
  - **Barra deslizante interactiva** tipo volumen (desde 60% hasta 250%).
  - **Presets rápidos**: 75% (Mini), 90% (Compacto), 100% (Normal), 125% (Medio), 150% (Grande), 200% (Extra Grande).
  - *Truco:* Cuando desbloquees el overlay (`Ctrl+Alt+M`), también puedes **girar la rueda del ratón** sobre el overlay para agrandarlo o reducirlo en tiempo real.
- **📐 Disposición del Overlay**:
  - *🔲 Cuadrícula 2 Columnas (2x2)* [Predeterminado]: Estilo widget compacto (~330px de ancho).
  - *📱 Vertical (Columna)*: Ideal para laterales o monitores verticales (~165px de ancho).
  - *📏 Horizontal (Barra)*: Barra tradicional alargada.
- **👁️ Monedas / Activos Visibles**:
  - `[✓] ₿ Bitcoin (BTC)`
  - `[✓] 🐸 Pepe (PEPE)`
  - `[✓] 📈 Nasdaq 100 (NDX)`
  - `[✓] 💵 Dólar a Peso (USD/MXN)`
  *(Puedes ocultar cualquier moneda con un clic. Si solo dejas activas BTC y PEPE, el widget se ajusta automáticamente a su tamaño mínimo).*
- **📍 Posiciones Rápidas (Cuadrícula 3x3)**:
  - Arriba: *Izquierda* | *Centro* | *Derecha*
  - Centro: *Izquierda* | *Centro de Pantalla (Total)* | *Derecha*
  - Abajo: *Izquierda* | *Centro* | *Derecha*
- **⏱️ Intervalo de Actualización**:
  - 3 segundos
  - 5 segundos
  - 10 segundos *(Recomendado)*
  - 30 segundos
  - 60 segundos
- **🐸 Formato de Pepe**:
  - *Solo Dígitos Activos* (ej. `427` / `1427`) — Predeterminado
  - *4 Dígitos Significativos* (ej. `$0.00000427`)
  - *Notación Compacta Subíndice* (ej. `$0.0₅427`)
  - *4 Decimales Estrictos* (ej. `$0.0000`)
- **🎨 Opacidad**: 100%, 95%, 85%, 70%.
- **🔄 Actualizar Ahora**: Fuerza una sincronización inmediata.
- **🚀 Iniciar automáticamente con Windows**: Activa o desactiva con un clic que el programa arranque solo al encender tu PC (se registra en el Inicio de Windows).
- **📁 Abrir Carpeta del Programa**: Abre la carpeta donde reside la aplicación.
- **❌ Salir**: Cierra la aplicación guardando tu configuración.

---

## 💻 Ejecución y Compilación

### Ejecutar
Simplemente haz doble clic en:
```
MoneyOverlay.exe
```
*(O ejecuta `run.bat`).*

### Iniciar automáticamente con Windows (Opcional)
Si deseas que el overlay se abra automáticamente cada vez que enciendas tu PC, abre PowerShell en esta carpeta y ejecuta:
```powershell
.\create_shortcut.ps1 -Startup
```

### Recompilar desde el código fuente
Si deseas modificar el código en `MoneyOverlay.cs` y recompilarlo, ejecuta:
```powershell
.\build.ps1
```
*(No requiere instalar Visual Studio ni SDKs externos; compila en menos de 2 segundos utilizando el compilador nativo de Windows `csc.exe`).*

---

## 📋 Archivo de Configuración (`overlay_config.json`)
La aplicación guarda automáticamente tus preferencias de posición `X`, `Y`, intervalo de refresco, formato de Pepe y opacidad en el archivo `overlay_config.json`.
