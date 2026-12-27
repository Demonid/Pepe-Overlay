# 💸 Money Overlay para Windows (HUD Financiero + Dashboard)

Un Overlay nativo para Windows moderno, ultra-ligero y de alto rendimiento. Muestra cotizaciones financieras y cripto en tiempo real siempre encima de tus ventanas y juegos, **sin interferir con tu ratón** (modo *click-through* 100% transparente a los clics), acompañado de un **Dashboard de Control** moderno y limpio.

---

## 📊 Activos Disponibles en Tiempo Real

Puedes activar o desactivar cualquiera de estos **9 activos** en tiempo real desde el Dashboard:

1. **₿ Bitcoin (`BTC`)**: Precio actual sin decimales y variación 24h.
2. **🐸 Pepe (`PEPE`)**: Soporta 4 formatos (Solo dígitos activos `427`, Subíndice `$0.0₅427`, 4 significativos o 4 decimales).
3. **Ξ Ethereum (`ETH`)**: Precio en USD y variación 24h.
4. **◎ Solana (`SOL`)**: Precio en USD y variación 24h.
5. **📈 Nasdaq 100 (`NDX`)**: Cotización del índice contado tecnológico de EE.UU. y variación diaria.
6. **⚡ Nasdaq 100 Futuros (`NQ`)**: Futuros E-mini del Nasdaq 100 (`NQ=F` en CME), cotizando casi 24 horas al día (24/5 Globex, overnight y pre-market).
7. **📊 S&P 500 (`SPX`)**: Cotización del índice bursátil S&P 500 y variación diaria.
8. **💵 Dólar a Peso (`USD / MXN`)**: Tipo de cambio en tiempo real.
9. **🥇 Oro / Gold (`GOLD`)**: Cotización internacional de la onza de oro en USD (`GC=F` / `PAXG`).

---

## 🖥️ Nuevo Dashboard (Panel de Control)

Para abrir el **Dashboard**:
- Haz **doble clic** sobre el icono verde **`$`** en la bandeja del sistema (junto al reloj de Windows).
- O haz **clic derecho** en el icono **`$`** y selecciona **`⚙️ Abrir Dashboard (Panel de Control)`**.
- También se abrirá automáticamente si vuelves a ejecutar `MoneyOverlay.exe` mientras ya está abierto.

### Secciones del Dashboard:
1. **📊 Activos y Monedas**:
   - Tarjetas interactivas con interruptores (*Toggle Switches*) y previsualización del precio en vivo de cada activo.
   - Selector visual del formato de decimales para **PEPE**.
2. **🔔 Alarmas y Oportunidades de Trading**:
   - **⚡ Radar Automático de Movimientos Bruscos**: Vigila caídas bruscas (oportunidades de entrada/rebote) y subidas explosivas (toma de ganancias) con sensibilidad configurable en ventanas de **15 min**, **1 hora**, **4 horas** y **24 horas** simultáneamente para todas las monedas seleccionadas.
   - **🎯 Monitoreo en Vivo de Precios Gatillo del Radar**: Muestra en tiempo real para cada moneda el rango reciente (`Máx ←→ Mín`), a qué precio exacto sonará la alarma de compra/venta y qué porcentaje le falta para tocar el objetivo (con indicador `🚨 ¡EN ZONA!` en vivo).
   - **🎯 Alarmas de Precio Objetivo (Multi-Moneda y Multi-Dirección)**: Configura precios objetivo individuales o masivos con botones rápidos (`-10%`, `-5%`, `-3%`, `+3%`, `+5%`, `+10%`) y soporte inteligente para dígitos activos de **PEPE** (ej. escribir `410` o `0.00000410`).
   - **🚨 Sirena Despertador + Ventana Emergente con Botón Gigante de Apagado**: Audio sintetizado en memoria en bucle continuo (*Sirena Despertador*, *Pulso Trading* o *Radar Suave*) hasta que apagues la alarma en pantalla o con **`Ctrl + Alt + S`**, acumulando múltiples oportunidades simultáneas.
3. **🎨 Apariencia y Diseño**:
   - **5 Temas Visuales**: *🌑 Obsidiana*, *⬛ OLED Puro*, *💠 Cyber Cian*, *🌿 Esmeralda* y *👻 Fantasma (Sin marco)*.
   - **Sliders en tiempo real**: Control continuo de **Tamaño / Escala (60% - 250%)** y **Opacidad (25% - 100%)**.
   - **Nivel de Detalle y Efectos**:
     - *✨ Modo Ultra Minimalista* (muestra el nombre, el precio y el `%` de cambio compacto arriba a la derecha).
     - *🟢 Mostrar/Ocultar Iconos de Monedas*.
     - *📈 Mostrar/Ocultar Variación 24h (%)*.
     - *🏷️ Mostrar/Ocultar Encabezado "MONEY OVERLAY"*.
     - *⚡ Destello de Color (Flash)* verde/rojo cuando un precio sube o baja en vivo.
4. **📍 Disposición y Posición en Pantalla**:
   - **Disposición del Widget**: *Cuadrícula 2x2*, *Columna Vertical* o *Barra Horizontal* (ubicado directamente arriba del mapa).
   - **Mapa Interactivo 3x3 del Monitor**: Haz clic en cualquiera de las 9 zonas para anclar el overlay al instante.
   - Botón directo para desbloquear y arrastrar libremente con el ratón a cualquier coordenada o monitor secundario.
5. **⚙️ Sistema, Inicio y Atajos**:
   - **🚀 Iniciar automáticamente al arrancar Windows**: Interruptor directo integrado con el Registro de Windows.
   - **⏱️ Frecuencia de Sincronización**: `3s`, `5s`, `10s`, `15s`, `30s` o `60s`.
   - **🛠️ Utilidades**: Abrir carpeta del programa y restaurar valores por defecto.

---

## 🖱️ Menú Rápido en la Bandeja del Sistema (Clic Derecho)

El menú de clic derecho en el icono **`$`** ahora es minimalista y directo:
- **⚙️ Abrir Dashboard (Panel de Control)** *(también con doble clic en el icono)*
- **🔓 Mover Overlay / 🔒 Fijar Overlay (`Ctrl+Alt+M`)**
- **🌙 Modo Dormir (`Ctrl+Alt+D`)**
- **🙈 Ocultar / 👁️ Mostrar Overlay (`Ctrl+Alt+H`)**
- **🔄 Actualizar Cotizaciones**
- **❌ Salir**

---

## ⌨️ Atajos Globales de Teclado

- **`Ctrl + Alt + S`**: **🔕 Apagar inmediatamente la alarma sonora de trading**.
- **`Ctrl + Alt + M`**: Desbloquear para mover con el ratón / Bloquear (*Click-Through*).
- **`Ctrl + Alt + D`**: Activar / Salir del **Modo Dormir** (Pantalla Gigante centrada para ver de lejos).
- **`Ctrl + Alt + H`**: Ocultar / Mostrar el overlay al instante.

---

## 💻 Compilación y Ejecución

Para recompilar desde el código fuente (`MoneyOverlay.cs`), ejecuta en PowerShell:
```powershell
.\build.ps1
```
*(No requiere instalar SDKs externos; compila en menos de 2 segundos con el compilador nativo de .NET Framework).*
