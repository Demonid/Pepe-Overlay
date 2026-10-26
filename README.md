# 💸 Money Overlay para Windows (HUD Financiero en Tiempo Real)

Un Overlay nativo para Windows moderno, ultra-ligero y de alto rendimiento. Muestra cotizaciones financieras en tiempo real siempre encima de tus ventanas y juegos, **sin interferir con tu ratón** (modo *click-through* 100% transparente a los clics).

---

## 🚀 Información Mostrada

1. **₿ Bitcoin (BTC en USD)**: Precio actual con formato `$XX,XXX.XX` y porcentaje de cambio 24h.
2. **🐸 Pepe (PEPE en USD limitado a 4 dígitos)**: Precio formateado a **4 dígitos significativos** (ej. `$0.000004261`), con opción en el menú de cambiar a formato compacto con subíndice (`$0.0₅4261`), 4 decimales o micro-dólares.
3. **📈 Nasdaq 100 (NDX)**: Cotización del índice tecnológico líder en puntos y variación diaria.
4. **💵 USD a MXN**: Tipo de cambio actual de 1 Dólar Estadounidense a Pesos Mexicanos (ej. `$18.71 MXN`).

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
- **📍 Posiciones Rápidas**:
  - Arriba a la Derecha
  - Arriba a la Izquierda
  - Arriba al Centro
  - Abajo a la Derecha
  - Abajo a la Izquierda
- **⏱️ Intervalo de Actualización**:
  - 3 segundos
  - 5 segundos
  - 10 segundos *(Recomendado)*
  - 30 segundos
  - 60 segundos
- **🐸 Formato de Pepe (4 dígitos)**:
  - *4 Dígitos Significativos* (ej. `$0.000004261`) — Predeterminado
  - *Notación Compacta Subíndice* (ej. `$0.0₅4261`)
  - *4 Decimales Estrictos* (ej. `$0.0000`)
  - *Micro-Dólares* (ej. `4.2614 µ$`)
- **🎨 Opacidad**: 100%, 95%, 85%, 70%.
- **🔄 Actualizar Ahora**: Fuerza una sincronización inmediata.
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
